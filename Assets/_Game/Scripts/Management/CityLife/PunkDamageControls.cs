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
            if(Physics.Raycast(camera.position,camera.forward,out var hit,interaction.interactionDistance,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))
            {var damage=hit.collider.GetComponentInParent<PunkDamage>();if(damage&&damage.Broken&&!damage.Discarded)Target=damage;}
        }
        void Update()
        {
            RefreshTarget();if(!Target)return;
            if(GameBindings.Pressed(GameAction.Demolish)){GameBindings.Consume(GameAction.Demolish);Target.Discard();}
            else if(GameBindings.Pressed(GameAction.ContextAction)){GameBindings.Consume(GameAction.ContextAction);Target.Repair();}
        }
    }
}
