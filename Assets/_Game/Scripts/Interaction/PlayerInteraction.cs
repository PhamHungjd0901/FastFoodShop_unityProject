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
        void Awake()
        {
            if(!GetComponent<ContextInteractionHint>())gameObject.AddComponent<ContextInteractionHint>();
            if(!GetComponent<CookingPlayerAction>())gameObject.AddComponent<CookingPlayerAction>();
        }
        private void OnDisable() => Target = null;

        public void RefreshTarget()
        {
            Target = null;
            if (!fpsCamera.gameObject.activeInHierarchy || Cursor.lockState != CursorLockMode.Locked) return;
            var ray = new Ray(fpsCamera.transform.position, fpsCamera.transform.forward);
            if (Physics.Raycast(ray, out var hit, interactionDistance, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                Target = hit.collider.GetComponentInParent<KitchenStation>();
            if(Target&&!Target.CanInteractFrom(transform.position))Target=null;
            if(Target)return;
            // Show and use the same nearby target, so a proximity hint never promises an inactive key.
            float best=float.PositiveInfinity;
            var origin=transform.position+Vector3.up*1.2f;
            foreach(var collider in Physics.OverlapSphere(origin,Mathf.Min(2.2f,interactionDistance),Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))
            {
                var station=collider.GetComponentInParent<KitchenStation>();
                if(!station||!station.isActiveAndEnabled||!station.CanInteractFrom(transform.position))continue;
                var point=collider.bounds.center;var direction=point-fpsCamera.transform.position;
                var flat=Vector3.ProjectOnPlane(direction,Vector3.up);
                if(flat.sqrMagnitude>.01f&&Vector3.Dot(flat.normalized,Vector3.ProjectOnPlane(fpsCamera.transform.forward,Vector3.up).normalized)<.25f)continue;
                if(Physics.Raycast(fpsCamera.transform.position,direction.normalized,out var block,direction.magnitude,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))
                {
                    var equipment=station.GetComponentInParent<MovableEquipment>();
                    if(block.collider.GetComponentInParent<KitchenStation>()!=station&&
                        (!equipment||block.collider.GetComponentInParent<MovableEquipment>()!=equipment))continue;
                }
                float score=(collider.ClosestPoint(origin)-origin).sqrMagnitude;
                if(score<best){best=score;Target=station;}
            }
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
