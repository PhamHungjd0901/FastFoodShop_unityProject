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
            if (ControlsMenu.BlocksGameplay) return;
            if(StaffTaskUI.IsModal){Target=null;return;}
            RefreshTarget();
            if (placement && placement.IsPlacing || computer && computer.IsVisible) return;
            var third = GetComponent<IUHThirdPerson>();
            if (third && (third.IsClimbing || third.HasHandTool || third.IsPushing || third.IsInNarrowPassage)) return;
            if (third && (Target is IUHFlashlight || Target is IUHPickaxe)) return;
            bool click = third && third.CanMouseInteract && GameBindings.Pressed(GameAction.Primary);
            if (Target && (Keyboard.current != null && GameBindings.Pressed(GameAction.Interact) || click))
            {
                var target = Target;
                target.Interact();
                if (third) third.AnimateInteraction(target);
            }
        }
    }
}
