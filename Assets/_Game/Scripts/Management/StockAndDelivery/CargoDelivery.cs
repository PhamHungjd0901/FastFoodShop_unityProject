using System.Linq;
using UnityEngine;
namespace FastFoodPrototype
{
    [DefaultExecutionOrder(-180)]
    public sealed class CargoDelivery : MonoBehaviour
    {
        public static CargoDelivery Current {get;private set;}
        public ShopCatalog catalogue;
        public GameObject cardboardPrefab;
        public Transform[] equipmentUnpackBays;
        void Awake(){Current=this;}
        void OnDestroy(){if(Current==this)Current=null;}
        public bool UnpackEquipment(DeliveryPackage package)
        {
            var product=catalogue.products[package.productIndex];
            foreach(var bay in equipmentUnpackBays)
            {
                var unit=product.equipment;var position=bay.position;var half=Vector3.Max(unit.size/2-Vector3.one*.035f,Vector3.one*.025f);
                if(Physics.OverlapBox(position+unit.localCenter,half,Quaternion.identity,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore).Any(c=>!c.transform.IsChildOf(package.transform)&&c.bounds.max.y>.2f))continue;
                var equipment=Instantiate(unit,position,Quaternion.identity);equipment.name=product.title;ShopDay.Current.saves.Register(equipment.gameObject,package.productIndex);
                var slot=FindObjectsByType<StockSlot>(FindObjectsSortMode.None).FirstOrDefault(s=>s.item==package.stock);if(slot){slot.item=null;slot.reserved=false;}
                package.gameObject.SetActive(false);Destroy(package.gameObject);ShopDay.Current.customers.InvalidateNavigation();Physics.SyncTransforms();
                ShopDay.Current.hud.Notify("Đã mở "+product.title+" tại ô thiết bị trong kho. Giữ "+GameBindings.Label(GameAction.ContextAction)+" 2 giây để dời.");return true;
            }
            ShopDay.Current.hud.Notify("Ô thiết bị trong kho đang đầy. Dời đồ ra rồi đặt lại thùng vào kho để mở.");return false;
        }
        public DeliveryPackage Create(int product,bool sealedBox=true)
        {
            var package = CreatePackage(catalogue.products[product].title, sealedBox);
            package.productIndex = product;
            if (!sealedBox) SetContents(package);
            return package;
        }
        internal DeliveryPackage CreateStorePackage(StoreCatalog.Item item, bool sealedBox)
        {
            var package = CreatePackage(item.title, sealedBox);
            package.productIndex = -1;
            package.storeItem = item;
            PersistIdentity.Ensure(package.gameObject);
            var identity = package.GetComponent<PersistIdentity>();
            identity.spawned = true;
            identity.productId = "store/" + item.id;
            if (!sealedBox) SetContents(package);
            return package;
        }
        DeliveryPackage CreatePackage(string title, bool sealedBox)
        {
            var go = new GameObject("Hàng / " + title);
            var stock = go.AddComponent<StockItem>();
            var package = go.AddComponent<DeliveryPackage>();
            package.stock = stock;
            package.sealedBox = sealedBox;
            var box=go.AddComponent<BoxCollider>();box.center=new Vector3(0,.2f,0);box.size=new Vector3(.4f,.4f,.4f);
            if(sealedBox)
            {
                stock.displayName="Thùng "+title;stock.ingredient=IngredientKind.None;stock.units=1;stock.storage=FoodStorage.Dry;
                stock.visual=Instantiate(cardboardPrefab,go.transform);Strip(stock.visual);Fit(stock.visual,.42f);ComputerStore.RepairMaterials(stock.visual);
            }
            return package;
        }
        static void Strip(GameObject go)
        {
            foreach(var m in go.GetComponentsInChildren<MonoBehaviour>(true)){m.enabled=false;Destroy(m);}
            foreach(var c in go.GetComponentsInChildren<Collider>(true)){c.enabled=false;Destroy(c);}
            foreach(var r in go.GetComponentsInChildren<Rigidbody>(true)){r.isKinematic=true;Destroy(r);}
        }
        public static void Fit(GameObject go,float longest)
        {
            var rs=go.GetComponentsInChildren<Renderer>(true);if(rs.Length==0)return;var b=rs[0].bounds;foreach(var r in rs.Skip(1))b.Encapsulate(r.bounds);
            go.transform.localScale*=longest/Mathf.Max(b.size.x,b.size.y,b.size.z);b=rs[0].bounds;foreach(var r in rs.Skip(1))b.Encapsulate(r.bounds);
            var parent=go.transform.parent;go.transform.position+=parent.position-new Vector3(b.center.x,b.min.y,b.center.z);
        }
        public void SetContents(DeliveryPackage package)
        {
            var item=package.stock;
            if(item.visual){item.visual.SetActive(false);Destroy(item.visual);}
            if (package.storeItem != null)
            {
                var storeItem = package.storeItem;
                item.displayName = storeItem.title;
                item.storage = FoodStorage.Utensil;
                item.units = Mathf.Max(1, storeItem.count);
                item.visual = ComputerStore.BuildUtensilStack(storeItem);
                Strip(item.visual);
                item.visual.transform.SetParent(item.transform, false);
                ComputerStore.RepairMaterials(item.visual);
                return;
            }
            var p=catalogue.products[package.productIndex];
            item.displayName=p.title;item.visualState=0;
            if(p.IsEquipment)
            {
                item.ingredient=IngredientKind.None;item.storage=FoodStorage.Utensil;item.units=1;item.portionCost=0;
                item.visual=Instantiate(p.equipment.gameObject,item.transform);Strip(item.visual);Fit(item.visual,.42f);ComputerStore.RepairMaterials(item.visual);
            }
            else
            {
                var source=p.ingredient;item.ingredient=source.ingredient;item.storage=source.storage;item.units=source.units;item.portionCost=source.portionCost;
                item.carryType=source.carryType;item.canHeat=source.canHeat;item.canFry=source.canFry;item.canCut=source.canCut;item.canWash=source.canWash;item.rawVisual=source.rawVisual;item.cookedVisual=source.cookedVisual;item.cutVisual=source.cutVisual;
                item.visual=Instantiate(source.visual,item.transform);item.visual.transform.localPosition=Vector3.zero;item.visual.transform.localRotation=Quaternion.identity;item.visual.transform.localScale=source.visual.transform.localScale;
                foreach(var c in item.visual.GetComponentsInChildren<Collider>())Destroy(c);
                ComputerStore.RepairMaterials(item.visual);
            }
        }
    }
}
