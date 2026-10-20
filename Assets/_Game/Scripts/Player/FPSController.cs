using UnityEngine;
using UnityEngine.InputSystem;

namespace FastFoodPrototype
{
    [RequireComponent(typeof(CharacterController))]
    public sealed class FPSController : MonoBehaviour
    {
        public Transform cameraTransform;
        public float moveSpeed = 4f;
        public float mouseSensitivity = 0.12f;
        public float gravity = -20f;
        public bool CanControl { get; set; } = true;
        private CharacterController controller;
        private float verticalVelocity;
        private float pitch;
        private int ignoreLookFrames;

        private void Awake()
        {
            controller = GetComponent<CharacterController>();
            pitch = Mathf.DeltaAngle(0f, cameraTransform.localEulerAngles.x);
        }

        private void Update()
        {
            if (!CanControl) return;
            var keyboard = Keyboard.current;
            var mouse = Mouse.current;
            if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame)
            {
                UnlockCursor();
                return;
            }
            if (Cursor.lockState != CursorLockMode.Locked)
            {
                if (mouse != null && mouse.leftButton.wasPressedThisFrame) LockCursor();
                return;
            }
            if (ignoreLookFrames > 0) ignoreLookFrames--;
            else if (mouse != null)
            {
                Vector2 delta = mouse.delta.ReadValue() * mouseSensitivity;
                transform.Rotate(Vector3.up, delta.x);
                pitch = Mathf.Clamp(pitch - delta.y, -80f, 80f);
                cameraTransform.localRotation = Quaternion.Euler(pitch, 0f, 0f);
            }
            Vector2 input = Vector2.zero;
            if (keyboard != null)
            {
                input.x = (keyboard.dKey.isPressed ? 1 : 0) - (keyboard.aKey.isPressed ? 1 : 0);
                input.y = (keyboard.wKey.isPressed ? 1 : 0) - (keyboard.sKey.isPressed ? 1 : 0);
            }
            Vector3 direction = transform.right * input.x + transform.forward * input.y;
            if (controller.isGrounded && verticalVelocity < 0f) verticalVelocity = -2f;
            verticalVelocity += gravity * Time.deltaTime;
            controller.Move((Vector3.ClampMagnitude(direction, 1f) * moveSpeed + Vector3.up * verticalVelocity) * Time.deltaTime);
        }

        public void LockCursor()
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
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
