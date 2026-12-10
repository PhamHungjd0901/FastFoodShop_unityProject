using System;
using System.Linq;
using UnityEngine;
namespace FastFoodPrototype
{
    [Serializable] public sealed class PunkDamageSave {public string id;public bool broken,discarded;}
    public enum PunkDamageKind {Table,Chair,Door}
    public sealed class PunkDamage:MonoBehaviour
    {
        public PunkDamageKind kind;public bool Broken {get;private set;}public bool Discarded {get;private set;}
        public int RepairCost=>kind==PunkDamageKind.Table?300:kind==PunkDamageKind.Chair?200:1000;
        public string Title=>kind==PunkDamageKind.Table?"Bàn":kind==PunkDamageKind.Chair?"Ghế":"Cửa quán";
        public string Hint=>Title+" bị hỏng · "+GameBindings.Label(GameAction.Demolish)+" bỏ · "+GameBindings.Label(GameAction.ContextAction)+" sửa $"+RepairCost;
        Renderer[] meshes;MaterialPropertyBlock[] blocks;Vector3[] positions;Quaternion[] rotations;
        public static bool Unusable(Component component)
        {
            var damage=component?component.GetComponentInParent<PunkDamage>():null;return damage&&(damage.Broken||damage.Discarded);
        }
        public static PunkDamage Ensure(GameObject go,PunkDamageKind kind)
        {
            var d=go.GetComponent<PunkDamage>();if(!d)d=go.AddComponent<PunkDamage>();d.kind=kind;return d;
        }
        public static void Install()
        {
            foreach(var seat in FindObjectsByType<CustomerSeat>(FindObjectsInactive.Include,FindObjectsSortMode.None))
            {
                var chair=seat.GetComponentInParent<MovableEquipment>();if(chair)Ensure(chair.gameObject,PunkDamageKind.Chair);
                if(seat.table){var table=seat.table.GetComponentInParent<MovableEquipment>();if(table)Ensure(table.gameObject,PunkDamageKind.Table);}
            }
            var city=CityLifeController.Current;
            if(city)
            {
                var door=FindObjectsByType<InteractiveDoor>(FindObjectsInactive.Include,FindObjectsSortMode.None).OrderBy(d=>Vector3.Distance(d.transform.position,city.day.customers.entrance)).FirstOrDefault();
                if(door)Ensure(door.gameObject,PunkDamageKind.Door);
            }
        }
        public static bool HasDiscardedDoor=>FindObjectsByType<PunkDamage>(FindObjectsInactive.Include,FindObjectsSortMode.None).Any(d=>d.kind==PunkDamageKind.Door&&d.Discarded);
        public static string BuyDoor(int price)
        {
            var door=FindObjectsByType<PunkDamage>(FindObjectsInactive.Include,FindObjectsSortMode.None).FirstOrDefault(d=>d.kind==PunkDamageKind.Door&&d.Discarded);
            var day=ShopDay.Current;if(!door||!day)return "Chưa có cửa cần thay.";
            if(!day.shop.Spend(price))return "Không đủ tiền mua cửa mới.";
            day.RecordPurchase(0,price);door.ResetDamage();door.gameObject.SetActive(true);door.GetComponent<InteractiveDoor>().SnapOpen(false);day.customers.InvalidateNavigation();Physics.SyncTransforms();return "Đã lắp cửa mới tại ô cửa cũ · -$"+price;
        }
        public static void Purchased(GameObject root,string id)
        {
            if(id!="chair"&&id!="table")return;
            Ensure(root,id=="chair"?PunkDamageKind.Chair:PunkDamageKind.Table);
            if(id=="chair"){var anchor=new GameObject("Chỗ ngồi");anchor.transform.SetParent(root.transform,false);anchor.AddComponent<CustomerSeat>();}
            RefreshSeats();
        }
        public static void RefreshSeats()
        {
            var tables=FindObjectsByType<PunkDamage>(FindObjectsSortMode.None).Where(d=>d.kind==PunkDamageKind.Table&&!d.Broken&&!d.Discarded).ToArray();
            var seats=FindObjectsByType<CustomerSeat>(FindObjectsSortMode.None);
            foreach(var seat in seats)if(!seat.table||!seat.table.gameObject.activeInHierarchy)
            {var table=tables.OrderBy(t=>Vector3.Distance(t.transform.position,seat.transform.position)).FirstOrDefault();if(table&&Vector3.Distance(table.transform.position,seat.transform.position)<3)seat.table=table.transform;}
            if(ShopDay.Current)ShopDay.Current.customers.seats=seats;
        }
        void Remember()
        {
            if(meshes!=null)return;
            meshes=GetComponentsInChildren<Renderer>(true).Where(r=>r is MeshRenderer&&!r.GetComponent<TMPro.TMP_Text>()).ToArray();
            positions=meshes.Select(r=>r.transform.localPosition).ToArray();rotations=meshes.Select(r=>r.transform.localRotation).ToArray();blocks=new MaterialPropertyBlock[meshes.Length];
            for(int i=0;i<meshes.Length;i++){blocks[i]=new MaterialPropertyBlock();meshes[i].GetPropertyBlock(blocks[i]);}
        }
        public void Break()
        {
            if(Broken||Discarded)return;Remember();Broken=true;
            var door=GetComponent<InteractiveDoor>();if(door){door.SnapOpen(false);door.enabled=false;}
            for(int i=0;i<meshes.Length;i++)if(meshes[i])
            {
                var block=new MaterialPropertyBlock();block.SetColor("_BaseColor",new Color(.25f,.17f,.12f));meshes[i].SetPropertyBlock(block);
                if(meshes[i].transform!=transform){meshes[i].transform.localPosition=positions[i]+Vector3.down*.1f;meshes[i].transform.localRotation=rotations[i]*Quaternion.Euler(9,0,i%2==0?12:-12);}
            }
            foreach(var seat in FindObjectsByType<CustomerSeat>(FindObjectsSortMode.None))
                if(seat.Occupant&&(seat.transform.IsChildOf(transform)||seat.table&&seat.table.IsChildOf(transform)))seat.Occupant.ScaredAway("Đồ đạc bị phá rồi, tôi phải rời quán!");
            Physics.SyncTransforms();if(ShopDay.Current)ShopDay.Current.customers.InvalidateNavigation();
        }
        void ResetDamage()
        {
            if(meshes!=null)for(int i=0;i<meshes.Length;i++)if(meshes[i]){meshes[i].SetPropertyBlock(blocks[i]);if(meshes[i].transform!=transform){meshes[i].transform.localPosition=positions[i];meshes[i].transform.localRotation=rotations[i];}}
            Broken=false;Discarded=false;var door=GetComponent<InteractiveDoor>();if(door)door.enabled=true;
        }
        public bool Repair()
        {
            if(!Broken||Discarded||!ShopDay.Current)return false;var day=ShopDay.Current;
            if(!day.shop.Spend(RepairCost)){day.hud.Notify("Không đủ tiền sửa "+Title.ToLowerInvariant()+": cần $"+RepairCost+".");return false;}
            day.fixedExpenses+=RepairCost;ResetDamage();day.customers.InvalidateNavigation();Physics.SyncTransforms();day.hud.Notify("Đã sửa "+Title.ToLowerInvariant()+" · -$"+RepairCost);return true;
        }
        public bool Discard()
        {
            if(!Broken||Discarded)return false;Discarded=true;gameObject.SetActive(false);
            if(ShopDay.Current){ShopDay.Current.customers.InvalidateNavigation();ShopDay.Current.hud.Notify("Đã bỏ "+Title.ToLowerInvariant()+". Mua đồ thay thế trên máy tính.");}return true;
        }
        public PunkDamageSave Capture()=>new PunkDamageSave{id=PersistIdentity.Id(this),broken=Broken,discarded=Discarded};
        public void Restore(PunkDamageSave save)
        {
            ResetDamage();if(save!=null&&save.broken)Break();Discarded=save!=null&&save.discarded;if(Discarded)gameObject.SetActive(false);
        }
        public static PunkDamageSave[] CaptureAll()=>FindObjectsByType<PunkDamage>(FindObjectsInactive.Include,FindObjectsSortMode.None).Where(d=>!string.IsNullOrEmpty(PersistIdentity.Id(d))).Select(d=>d.Capture()).ToArray();
        public static void RestoreAll(PunkDamageSave[] records)
        {
            Install();foreach(var d in FindObjectsByType<PunkDamage>(FindObjectsInactive.Include,FindObjectsSortMode.None))d.Restore(records?.FirstOrDefault(r=>r.id==PersistIdentity.Id(d)));
        }
    }
}
