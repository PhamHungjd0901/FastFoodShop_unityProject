using UnityEngine;
using UnityEngine.InputSystem;

namespace FastFoodPrototype
{
    [RequireComponent(typeof(CharacterController))]
    public sealed class FPSController : MonoBehaviour
    {
        public Transform cameraTransform;
        public float moveSpeed = 4.5f;
        public float mouseSensitivity = 0.12f;
        public float gravity = -20f;
        public IUHThirdPerson thirdPerson;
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
            if (ControlsMenu.BlocksGameplay || PlayerInventory.IsOpen)
            { if (RestaurantAudio.Current) RestaurantAudio.Current.UpdateFootsteps(false, transform.position); return; }
            if (!CanControl || thirdPerson && thirdPerson.MenuOpen)
            { if (RestaurantAudio.Current) RestaurantAudio.Current.UpdateFootsteps(false, transform.position); return; }
            var keyboard = Keyboard.current;
            var mouse = Mouse.current;
            if (GameBindings.Pressed(GameAction.ToggleCursor))
            {
                if (Cursor.lockState == CursorLockMode.Locked) UnlockCursor(); else LockCursor();
                return;
            }
            if (keyboard != null && GameBindings.Pressed(GameAction.Cancel))
            {
                if (RestaurantAudio.Current) RestaurantAudio.Current.UpdateFootsteps(false, transform.position);
                UnlockCursor();
                return;
            }
            bool cursorLocked = MobileControls.Current || Cursor.lockState == CursorLockMode.Locked;
            if (!cursorLocked && GameBindings.Pressed(GameAction.Primary))
            {
                LockCursor();
                cursorLocked = true;
            }
            if (cursorLocked && ignoreLookFrames > 0) ignoreLookFrames--;
            else if (cursorLocked && (mouse != null || MobileControls.Current))
            {
                Vector2 delta = (MobileControls.Current ? MobileControls.Current.Look : mouse.delta.ReadValue()) * mouseSensitivity;
                transform.Rotate(Vector3.up, delta.x);
                pitch = Mathf.Clamp(pitch - delta.y, -80f, 80f);
                cameraTransform.localRotation = Quaternion.Euler(pitch, 0f, 0f);
            }
            Vector2 input = GameBindings.Movement;
            Vector3 direction = transform.right * input.x + transform.forward * input.y;
            float speed = moveSpeed;
            if (thirdPerson) thirdPerson.TickMovement(input, keyboard, ref direction, ref speed);
            if (controller.isGrounded && verticalVelocity < 0f) verticalVelocity = -2f;
            verticalVelocity += gravity * Time.deltaTime;
            if (thirdPerson && thirdPerson.IsClimbing) verticalVelocity = 0;
            controller.Move((Vector3.ClampMagnitude(direction, 1f) * speed + Vector3.up * verticalVelocity) * Time.deltaTime);
            Vector3 actualVelocity = controller.velocity;
            actualVelocity.y = 0f;
            bool walking = controller.isGrounded && input.sqrMagnitude > .08f && speed > .1f && actualVelocity.sqrMagnitude > .04f;
            if (RestaurantAudio.Current) RestaurantAudio.Current.UpdateFootsteps(walking, transform.position);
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

        private void OnDisable()
        {
            if (RestaurantAudio.Current) RestaurantAudio.Current.UpdateFootsteps(false, transform.position);
            UnlockCursor();
        }
    }
}
