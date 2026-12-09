using UnityEngine;
namespace FastFoodPrototype
{
    public sealed class IUHPickaxe : KitchenStation
    {
        IUHThirdPerson owner;
        public override string Prompt => "[E] · Cầm cuốc";
        public override void Interact()
        {
            var actor = FindFirstObjectByType<IUHThirdPerson>();
            if (!actor || actor.HasHandTool) return;
            var carry = actor.GetComponent<KitchenCarry>();
            if (carry && !carry.HandsFree) { carry.Tell("Đặt đồ đang cầm xuống trước khi lấy cuốc."); return; }
            owner = actor; actor.Equip(this);
        }
        public void Strike(IUHThirdPerson actor)
        {
            CancelInvoke(nameof(Hit)); owner = actor;
            Invoke(nameof(Hit), .45f);
        }
        void Hit()
        {
            if (!owner || !owner.equippedPickaxe || !owner.player.CanControl) return;
            var eye = owner.player.cameraTransform;
            if (Physics.Raycast(eye.position, eye.forward, out var hit, 2.5f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                hit.collider.GetComponentInParent<IUHMineable>()?.Strike();
        }
    }
}
