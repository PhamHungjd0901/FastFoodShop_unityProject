using UnityEngine;
using UnityEngine.InputSystem;

namespace FastFoodPrototype
{
    public sealed class PlayerInteraction : MonoBehaviour
    {
        public Camera fpsCamera;
        public float interactionDistance = 3f;
        public GridPlacement placement;
        public PurchasingComputer computer;
        public PlayerActions actions;
        public KitchenStation Target { get; private set; }

        public void RefreshTarget()
        {
            Target = null;
            if (!fpsCamera.gameObject.activeInHierarchy || Cursor.lockState != CursorLockMode.Locked) return;
            var ray = new Ray(fpsCamera.transform.position, fpsCamera.transform.forward);
            if (Physics.Raycast(ray, out var hit, interactionDistance, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                Target = hit.collider.GetComponentInParent<KitchenStation>();
        }

        private void Update()
        {
            if(StaffTaskUI.IsModal){Target=null;return;}
            RefreshTarget();
            if (placement && placement.IsPlacing || computer && computer.IsVisible) return;
            if (Keyboard.current == null || !Keyboard.current.eKey.wasPressedThisFrame) return;
            // Góc nhìn thứ 3: mở/đóng cửa bằng động tác hai tay đẩy (PlayerActions), cửa bật ra khi tay chạm.
            if (Target is InteractiveDoor door && actions && actions.isActiveAndEnabled) actions.PushDoor(door);
            else if (Target) Target.Interact();
            else if (actions && actions.isActiveAndEnabled && Cursor.lockState == CursorLockMode.Locked) actions.PushNearestDoor();
        }
    }
}
