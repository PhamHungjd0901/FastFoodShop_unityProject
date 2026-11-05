using UnityEngine;
using UnityEngine.InputSystem;

namespace FastFoodPrototype
{
    /// <summary>
    /// Điều khiển người chơi. Mặc định góc nhìn thứ 3: chuột xoay hướng nhìn (cameraTransform là
    /// điểm ngắm cạnh vai, camera thật nằm phía sau), nhân vật quay theo hướng di chuyển.
    /// Tắt <see cref="thirdPerson"/> để quay về góc nhìn thứ nhất như cũ.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public sealed class FPSController : MonoBehaviour
    {
        public Transform cameraTransform;
        public float moveSpeed = 4f;
        public float mouseSensitivity = 0.12f;
        public float gravity = -20f;

        [Header("Góc nhìn thứ 3")]
        public bool thirdPerson;
        public Transform characterModel;
        public Animator animator;
        [Tooltip("Giữ Shift để chạy.")] public float runSpeed = 4f;
        public float turnSpeed = 720f;
        public float minPitch = -50f, maxPitch = 65f;
        [Tooltip("Vận tốc bật lên khi nhảy (m/s). 5 m/s với trọng lực -20 ≈ cao 0,6 m.")] public float jumpSpeed = 5f;
        [Tooltip("Vẫn coi là đang chạm đất trong khoảng này sau khi rời mép (dễ nhảy, không nhấp nháy Fall).")] public float coyoteTime = 0.15f;

        public bool CanControl { get; set; } = true;
        /// <summary>Tốc độ ngang hiện tại (m/s), dùng cho Animator.</summary>
        public float Speed { get; private set; }
        /// <summary>Khung hình vừa khoá chuột (click đó không được tính là đấm).</summary>
        public int LockFrame { get; private set; } = -1;
        public bool MovementLocked => Time.time < lockedUntil;
        /// <summary>Đang chạm đất (có coyote time).</summary>
        public bool IsGrounded => Traversing || Time.time - lastGroundedTime <= coyoteTime && verticalVelocity <= 0.01f;
        /// <summary>Đang vượt chướng ngại: PlayerActions dẫn vị trí theo root motion, không có trọng lực.</summary>
        public bool Traversing { get; private set; }
        /// <summary>Hướng di chuyển theo phím (thế giới, độ dài 0..1) ở frame gần nhất.</summary>
        public Vector3 InputDirection { get; private set; }

        private static readonly int SpeedId = Animator.StringToHash("Speed");
        private static readonly int GroundedId = Animator.StringToHash("Grounded");
        private static readonly int JumpId = Animator.StringToHash("Jump");
        private CharacterController controller;
        private float verticalVelocity;
        private float pitch;
        private int ignoreLookFrames;
        private float lockedUntil;
        private float lastGroundedTime = float.NegativeInfinity;
        private Quaternion? faceTarget;

        private void Awake()
        {
            controller = GetComponent<CharacterController>();
            pitch = Mathf.DeltaAngle(0f, cameraTransform.localEulerAngles.x);
        }

        private void Update()
        {
            if (!CanControl) { SetSpeed(0f); SetGrounded(); return; }
            var keyboard = Keyboard.current;
            var mouse = Mouse.current;
            if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame)
            {
                UnlockCursor();
                SetSpeed(0f);
                SetGrounded();
                return;
            }
            if (Cursor.lockState != CursorLockMode.Locked)
            {
                if (mouse != null && mouse.leftButton.wasPressedThisFrame) LockCursor();
                SetSpeed(0f);
                if (!Traversing) ApplyGravityOnly();
                SetGrounded();
                return;
            }
            if (ignoreLookFrames > 0) ignoreLookFrames--;
            else if (mouse != null)
            {
                Vector2 delta = mouse.delta.ReadValue() * mouseSensitivity;
                transform.Rotate(Vector3.up, delta.x);
                pitch = thirdPerson ? Mathf.Clamp(pitch - delta.y, minPitch, maxPitch) : Mathf.Clamp(pitch - delta.y, -80f, 80f);
                cameraTransform.localRotation = Quaternion.Euler(pitch, 0f, 0f);
                // Nhân vật là con của Player nên tự quay theo; giữ nguyên hướng thế giới của nó.
                if (thirdPerson && characterModel && Mathf.Abs(delta.x) > 0f)
                    characterModel.Rotate(Vector3.up, -delta.x, Space.World);
            }
            Vector2 input = Vector2.zero;
            if (keyboard != null && !MovementLocked && !Traversing)
            {
                input.x = (keyboard.dKey.isPressed ? 1 : 0) - (keyboard.aKey.isPressed ? 1 : 0);
                input.y = (keyboard.wKey.isPressed ? 1 : 0) - (keyboard.sKey.isPressed ? 1 : 0);
            }
            Vector3 direction = Vector3.ClampMagnitude(transform.right * input.x + transform.forward * input.y, 1f);
            InputDirection = direction;
            if (Traversing)
            {
                // Vị trí do PlayerActions dẫn; vẫn cho xoay camera, giữ animator ở trạng thái chạm đất.
                SetSpeed(0f);
                SetGrounded();
                return;
            }
            float speed = moveSpeed;
            if (thirdPerson && keyboard != null && keyboard.shiftKey.isPressed) speed = runSpeed;
            if (controller.isGrounded && verticalVelocity < 0f) verticalVelocity = -2f;
            verticalVelocity += gravity * Time.deltaTime;
            controller.Move((direction * speed + Vector3.up * verticalVelocity) * Time.deltaTime);
            if (controller.isGrounded) lastGroundedTime = Time.time;
            SetGrounded();

            if (thirdPerson)
            {
                Vector3 horizontal = controller.velocity; horizontal.y = 0f;
                SetSpeed(direction.sqrMagnitude > 0.01f ? Mathf.Min(horizontal.magnitude, speed) : 0f);
                TurnModel(direction);
            }
        }

        private void ApplyGravityOnly()
        {
            if (!controller.enabled) return;
            if (controller.isGrounded && verticalVelocity < 0f) verticalVelocity = -2f;
            verticalVelocity += gravity * Time.deltaTime;
            controller.Move(Vector3.up * verticalVelocity * Time.deltaTime);
            if (controller.isGrounded) lastGroundedTime = Time.time;
        }

        private void TurnModel(Vector3 direction)
        {
            if (!characterModel) return;
            if (direction.sqrMagnitude > 0.01f) faceTarget = Quaternion.LookRotation(direction, Vector3.up);
            if (faceTarget.HasValue)
            {
                characterModel.rotation = Quaternion.RotateTowards(characterModel.rotation, faceTarget.Value, turnSpeed * Time.deltaTime);
                if (Quaternion.Angle(characterModel.rotation, faceTarget.Value) < 0.5f) faceTarget = null;
            }
        }

        private void SetSpeed(float value)
        {
            Speed = value;
            if (animator && animator.isActiveAndEnabled) animator.SetFloat(SpeedId, value, 0.1f, Time.deltaTime);
        }

        private void SetGrounded()
        {
            if (animator && animator.isActiveAndEnabled) animator.SetBool(GroundedId, IsGrounded);
        }

        /// <summary>Nhảy thường (Space khi không có vật cản để vượt).</summary>
        public bool TryJump()
        {
            if (Traversing || MovementLocked || !IsGrounded) return false;
            verticalVelocity = jumpSpeed;
            lastGroundedTime = float.NegativeInfinity;
            if (animator && animator.isActiveAndEnabled) { animator.SetTrigger(JumpId); animator.SetBool(GroundedId, false); }
            return true;
        }

        /// <summary>Bắt đầu vượt chướng ngại: tắt CharacterController để di chuyển theo animation.</summary>
        public void BeginTraversal()
        {
            Traversing = true;
            controller.enabled = false;
            verticalVelocity = 0f;
            faceTarget = null;
            SetSpeed(0f);
        }

        public void EndTraversal()
        {
            controller.enabled = true;
            verticalVelocity = -2f;
            lastGroundedTime = Time.time;
            Traversing = false;
        }

        /// <summary>Quay nhân vật về một hướng (ví dụ hướng ngắm khi đấm, hướng cửa khi đẩy).</summary>
        public void FaceDirection(Vector3 worldDirection, bool instant = false)
        {
            worldDirection.y = 0f;
            if (!characterModel || worldDirection.sqrMagnitude < 0.0001f) return;
            var rotation = Quaternion.LookRotation(worldDirection.normalized, Vector3.up);
            if (instant) { characterModel.rotation = rotation; faceTarget = null; }
            else faceTarget = rotation;
        }

        /// <summary>Đứng yên trong một khoảng (đẩy cửa).</summary>
        public void LockMovement(float seconds) => lockedUntil = Mathf.Max(lockedUntil, Time.time + seconds);

        public void LockCursor()
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
            LockFrame = Time.frameCount;
            // Cursor warping/focus changes can produce a large delta on relock.
            ignoreLookFrames = 2;
        }

        public void UnlockCursor()
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        private void OnDisable() => UnlockCursor();
    }
}
