using UnityEngine;
namespace FastFoodPrototype
{
    [DefaultExecutionOrder(-200)]
    public sealed class PunkDamageControls:MonoBehaviour
    {
        public PunkDamage Target {get;private set;}
        PlayerInteraction interaction;FPSController player;
        void Awake(){interaction=GetComponent<PlayerInteraction>();player=GetComponent<FPSController>();}
        public void RefreshTarget()
        {
            Target=null;var day=ShopDay.Current;
            if(!interaction||!player||!player.CanControl||!interaction.fpsCamera||Cursor.lockState!=CursorLockMode.Locked||ControlsMenu.BlocksGameplay||StaffTaskUI.IsModal||PlayerInventory.IsOpen||BuildMenuUI.IsOpenNow||day&&(day.computer.IsVisible||day.placement.IsPlacing))return;
            var camera=interaction.fpsCamera.transform;
            var hits=Physics.RaycastAll(camera.position,camera.forward,interaction.interactionDistance,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);System.Array.Sort(hits,(a,b)=>a.distance.CompareTo(b.distance));
            foreach(var hit in hits)
            {if(hit.collider.GetComponent<CleaningSpot>())continue; // vùng lau bàn nằm đè lên mặt bàn: nhìn xuyên qua để vẫn sửa / bỏ được bàn hỏng
             var damage=hit.collider.GetComponentInParent<PunkDamage>();if(damage&&damage.Broken&&!damage.Discarded)Target=damage;break;}
        }
        void Update()
        {
            RefreshTarget();if(!Target)return;
            if(GameBindings.Pressed(GameAction.Demolish)){GameBindings.Consume(GameAction.Demolish);Target.Discard();}
            else if(GameBindings.Pressed(GameAction.ContextAction)){GameBindings.Consume(GameAction.ContextAction);Target.Repair();}
        }
    }
}
