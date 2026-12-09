using System.Collections;
using UnityEngine;
namespace FastFoodPrototype
{
    public enum CleaningKind { Table, Sweep, Mop, Glass }
    public sealed class CleaningSpot : KitchenStation
    {
        public string id;
        public CleaningKind kind;
        public Vector3 approach;
        public GameObject stain;
        public CleaningSpot next;
        [Range(0,1)] public float dirt;
        public StaffMember assigned;
        public bool playerCleaning;
        public bool IsDirty => dirt>.05f&&gameObject.activeInHierarchy;
        public override string Prompt => assigned||playerCleaning?"Đang có người dọn":IsDirty?"[E] "+Title+" · 5 giây":"Đã sạch";
        public string Title=>kind==CleaningKind.Table?"Lau bàn":kind==CleaningKind.Sweep?"Quét nhà":kind==CleaningKind.Mop?"Lau sàn":"Lau kính";
        void LateUpdate(){if(stain)stain.SetActive(IsDirty);}
        public void Mark(float amount=1){dirt=Mathf.Clamp01(dirt+amount);}
        public void Clean(){dirt=0;assigned=null;playerCleaning=false;if(kind==CleaningKind.Sweep&&next)next.Mark(.8f);}
        public override void Interact(){if(!IsDirty||assigned||playerCleaning)return;if(!RestaurantTasks.Current.day.burger.carry.HandsFree){RestaurantTasks.Current.day.hud.Notify("Tay đang bận. Cất đồ trước khi dọn.");return;}StartCoroutine(PlayerClean());}
        IEnumerator PlayerClean()
        {
            playerCleaning=true;var tasks=RestaurantTasks.Current;var player=tasks.day.burger.carry.GetComponent<FPSController>();
            var motion=player.GetComponent<CleaningMotion>();if(!motion)motion=player.gameObject.AddComponent<CleaningMotion>();
            var point=transform.position;if(kind==CleaningKind.Table)point.y=1.05f;else if(kind==CleaningKind.Glass)point.y=1.4f;
            bool previous=player.CanControl;player.CanControl=false;motion.Begin(kind,point);tasks.day.hud.Notify(Title+"... Esc để dừng");float elapsed=0;
            try{while(elapsed<5)
            {if(GameBindings.Pressed(GameAction.Cancel)||Vector3.Distance(player.transform.position,approach)>3.5f)yield break;elapsed+=Time.deltaTime;yield return null;}
            Clean();tasks.day.hud.Notify("Đã "+Title.ToLowerInvariant()+" xong.");}
            finally{playerCleaning=false;motion.Stop();player.CanControl=previous;}
        }
    }
}
