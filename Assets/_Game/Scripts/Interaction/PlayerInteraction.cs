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
        public string TrayPlacementHint { get; private set; }
        RaycastHit trayHit;
        Transform trayTable;
        bool trayFits, counterFits;
        KitchenAppliance trayWash;
        void Awake()
        {
            if(!GetComponent<ContextInteractionHint>())gameObject.AddComponent<ContextInteractionHint>();
            if(!GetComponent<CookingPlayerAction>())gameObject.AddComponent<CookingPlayerAction>();
            if(!GetComponent<PlayerInventory>())gameObject.AddComponent<PlayerInventory>();
            if(!GetComponent<PlayerCarryPose>())gameObject.AddComponent<PlayerCarryPose>();
            if(!GetComponent<DroppedItemProximityUI>())gameObject.AddComponent<DroppedItemProximityUI>();
        }
        private void OnDisable() => Target = null;

        public void RefreshTarget()
        {
            Target = null;
            TrayPlacementHint = null;
            if (!fpsCamera || !fpsCamera.gameObject.activeInHierarchy) return;
            var ray = new Ray(fpsCamera.transform.position, fpsCamera.transform.forward);
            var carry = GetComponent<KitchenCarry>();
            if (carry && carry.HeldTray)
            {
                trayFits = counterFits = false;
                trayWash = null;
                if (Physics.Raycast(ray, out trayHit, interactionDistance, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                {
                    trayTable = ServingSurface.TableOf(trayHit.collider.transform);
                    trayWash = trayHit.collider.GetComponentInParent<KitchenAppliance>();
                    counterFits = OrderTrayService.Current && OrderTrayService.Current.CanSetBackAtCounter(carry.HeldTray, trayHit);
                    trayFits = trayTable && trayHit.normal.y > .75f &&
                        ServingSurface.HasSpace(trayTable, trayHit.point + Vector3.up * .005f, TrayRotation, ServingTray.HalfSize);
                }
                var vegetableSink = OrderTrayService.Current ? OrderTrayService.Current.WashStation : null;
                if (!trayWash && vegetableSink)
                {
                    var contact = vegetableSink.workPoint.position;
                    float along = Vector3.Dot(contact - ray.origin, ray.direction);
                    if (along > 0 && along <= interactionDistance && Vector3.Distance(ray.GetPoint(along), contact) < .4f &&
                        (!trayHit.collider || trayHit.distance >= along - .4f))
                        trayWash = vegetableSink;
                }
                if (trayWash && trayWash.process == KitchenProcess.Wash && carry.HeldTray.Dirty)
                    TrayPlacementHint = OrderTrayService.Current.CanWashTray(carry.HeldTray, trayWash)
                        ? "[E] Đặt mâm vào bồn · Sạch ngay và xếp lên kệ" : "Kệ dụng cụ chưa có chỗ trống";
                else TrayPlacementHint = trayFits || counterFits ? "[E] Đặt mâm xuống" : "Nhắm vào chỗ còn trống trên mặt bàn";
                return;
            }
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

        Quaternion TrayRotation => Quaternion.Euler(0, Mathf.Round(transform.eulerAngles.y / 90) * 90, 0);

        void PlaceServingTray()
        {
            var carry = GetComponent<KitchenCarry>();
            var tray = carry.HeldTray;
            if (!tray) return;
            if (trayWash && trayWash.process == KitchenProcess.Wash && tray.Dirty)
            {
                if (OrderTrayService.Current.TryWashTray(tray, trayWash))
                    carry.Tell("Mâm đã sạch và được xếp lên kệ dụng cụ.");
                else carry.Tell("Cần chỗ trống trên kệ dụng cụ.");
                return;
            }
            if (counterFits && OrderTrayService.Current.TrySetBackAtCounter(tray, trayHit))
            {
                carry.HeldTray = null;
                return;
            }
            if (!trayFits) { carry.Tell("Chỗ này không đủ chỗ đặt mâm."); return; }
            tray.SetDown(trayTable, trayHit.point + Vector3.up * .005f, TrayRotation);
            carry.HeldTray = null;
        }

        private void Update()
        {
            if (ControlsMenu.BlocksGameplay || PlayerInventory.IsOpen) return;
            var cookingAction=GetComponent<CookingPlayerAction>();if(cookingAction&&cookingAction.IsWorking){Target=null;return;}
            if(StaffTaskUI.IsModal){Target=null;return;}
            RefreshTarget();
            if (placement && placement.IsPlacing || computer && computer.IsVisible) return;
            var third = GetComponent<IUHThirdPerson>();
            bool dialogue=Target is PunkActor||Target is PoliceCaseInteraction;
            if (third && (third.IsClimbing || third.HasHandTool&&!dialogue || third.IsPushing || third.IsInNarrowPassage)) return;
            if (TrayPlacementHint != null && Keyboard.current != null && GameBindings.Pressed(GameAction.Interact))
            {
                PlaceServingTray();
                return;
            }
            if (Target && Keyboard.current != null && GameBindings.Pressed(GameAction.Interact))
            {
                var target = Target;
                bool actionable=target.Prompt.Contains("[E]");
                if(ShopDay.Current&&ShopDay.Current.hud)ShopDay.Current.hud.DismissFeedback();
                target.Interact();
                if (third&&actionable && !GetComponent<CookingPlayerAction>().IsWorking) third.AnimateInteraction(target);
            }
        }
    }
}
