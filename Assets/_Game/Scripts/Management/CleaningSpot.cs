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
        public override string Prompt => IsDirty?"[E] "+Title+" · 3 giây":"Đã sạch";
        public string Title=>kind==CleaningKind.Table?"Lau bàn":kind==CleaningKind.Sweep?"Quét nhà":kind==CleaningKind.Mop?"Lau sàn":"Lau kính";
        void LateUpdate(){if(stain)stain.SetActive(IsDirty);}
        public void Mark(float amount=1){dirt=Mathf.Clamp01(dirt+amount);}
        public void Clean(){dirt=0;assigned=null;playerCleaning=false;if(kind==CleaningKind.Sweep&&next)next.Mark(.8f);}
        public override void Interact(){if(!IsDirty||assigned||playerCleaning)return;StartCoroutine(PlayerClean());}
        IEnumerator PlayerClean()
        {
            playerCleaning=true;var tasks=RestaurantTasks.Current;tasks.day.hud.Notify(Title+"...");float elapsed=0;
            while(elapsed<3)
            {if(StaffTaskUI.IsModal||Vector3.Distance(tasks.day.burger.carry.transform.position,approach)>3.5f){playerCleaning=false;yield break;}elapsed+=Time.deltaTime;yield return null;}
            Clean();tasks.day.hud.Notify("Đã "+Title.ToLowerInvariant()+" xong.");
        }
    }
}
