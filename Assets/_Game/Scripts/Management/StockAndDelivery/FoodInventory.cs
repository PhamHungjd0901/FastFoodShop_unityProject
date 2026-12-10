using System.Collections.Generic;
using System.Linq;
using UnityEngine;
namespace FastFoodPrototype
{
    public enum IngredientKind { None, Beef, Bun, Lettuce, Sauce, Cheese, Tomato, Potato, DrinkBase, Cup }
    public sealed class IngredientStockStatus
    {
        public IngredientKind kind;
        public int kitchen,available,warehouse,receiving,other;
        public int Total=>kitchen+warehouse+receiving+other;
    }
    public sealed class WarehouseStockStatus
    {
        public int capacity, occupied, reserved;
        public int Free => Mathf.Max(0, capacity - occupied - reserved);
        public readonly Dictionary<string, int> goods = new Dictionary<string, int>();
    }
    public sealed class FoodInventory : MonoBehaviour
    {
        public static readonly IngredientKind[] Ingredients={IngredientKind.Beef,IngredientKind.Bun,IngredientKind.Lettuce,IngredientKind.Sauce,IngredientKind.Cheese,IngredientKind.Tomato,IngredientKind.Potato,IngredientKind.DrinkBase,IngredientKind.Cup};
        public TruckDelivery delivery;
        public ShopDay day;
        void Awake(){if(!GetComponent<IngredientStockUI>())gameObject.AddComponent<IngredientStockUI>();}
        public System.Collections.Generic.IEnumerable<StockSlot> StoredSlots => FindObjectsByType<StockSlot>(FindObjectsSortMode.None)
            .Where(s => s.item && s.item.gameObject.activeInHierarchy && s.item.units > 0 && (!delivery||!delivery.receivingSlots.Contains(s))&&!StockArea.IsWarehouse(s));
        public int Count(IngredientKind kind) => StoredSlots.Where(s => s.item.ingredient == kind).Sum(s => s.item.units);
        public bool Available(IngredientKind kind)=>StoredSlots.Any(s=>!s.reserved&&s.item.ingredient==kind);
        public IngredientStockStatus[] StockSnapshot()
        {
            var rows=Ingredients.Select(kind=>new IngredientStockStatus{kind=kind}).ToDictionary(row=>row.kind);
            var seen=new HashSet<StockItem>();
            foreach(var slot in FindObjectsByType<StockSlot>(FindObjectsSortMode.None))
            {
                var item=slot.item;if(!item||!item.gameObject.activeInHierarchy||!seen.Add(item))continue;
                if(!ReadStock(item,out var kind,out var units))continue;
                var row=rows[kind];
                if(delivery&&delivery.receivingSlots.Contains(slot))row.receiving+=units;
                else if(StockArea.IsWarehouse(slot))row.warehouse+=units;
                else {row.kitchen+=units;if(!slot.reserved&&item.ingredient==kind)row.available+=units;}
            }
            foreach(var item in FindObjectsByType<StockItem>(FindObjectsSortMode.None))
                if(seen.Add(item)&&ReadStock(item,out var kind,out var units))rows[kind].other+=units;
            // Items in the player's bag are inactive, but still belong to the restaurant.
            foreach(var bag in FindObjectsByType<PlayerInventory>(FindObjectsSortMode.None))
                foreach(var item in bag.items)
                    if(item&&seen.Add(item)&&ReadStock(item,out var kind,out var units))rows[kind].other+=units;
            return Ingredients.Select(kind=>rows[kind]).ToArray();
        }
        static bool ReadStock(StockItem item,out IngredientKind kind,out int units)
        {
            kind=item.ingredient;units=Mathf.Max(0,item.units);
            var package=item.GetComponent<DeliveryPackage>();
            if(package&&package.sealedBox)
            {
                var catalogue=CargoDelivery.Current?CargoDelivery.Current.catalogue:null;
                var product=catalogue&&package.productIndex>=0&&package.productIndex<catalogue.products.Length?catalogue.products[package.productIndex]:null;
                if(product!=null&&!product.IsEquipment&&product.ingredient){kind=product.ingredient.ingredient;units=Mathf.Max(0,product.ingredient.units);}
                else {kind=IngredientKind.None;units=0;}
            }
            return kind!=IngredientKind.None&&System.Enum.IsDefined(typeof(IngredientKind),kind)&&units>0;
        }
        public WarehouseStockStatus WarehouseSnapshot()
        {
            var result = new WarehouseStockStatus();
            var seen = new HashSet<StockItem>();
            foreach (var slot in FindObjectsByType<StockSlot>(FindObjectsSortMode.None))
            {
                if (!slot.isActiveAndEnabled || !StockArea.IsWarehouse(slot)) continue;
                result.capacity++;
                var item = slot.item;
                if (!item || !item.gameObject.activeInHierarchy) { if (slot.reserved) result.reserved++; continue; }
                result.occupied++;
                if (!seen.Add(item)) continue;
                var name = item.displayName;
                int quantity = Mathf.Max(0, item.units);
                var package = item.GetComponent<DeliveryPackage>();
                var catalogue = CargoDelivery.Current ? CargoDelivery.Current.catalogue : null;
                if (package && package.sealedBox && catalogue && package.productIndex >= 0 && package.productIndex < catalogue.products.Length)
                {
                    var product = catalogue.products[package.productIndex];
                    name = product.title + " (thùng)";
                    quantity = product.IsEquipment ? 1 : product.ingredient ? Mathf.Max(0, product.ingredient.units) : 0;
                }
                if (string.IsNullOrEmpty(name)) name = "Vật phẩm";
                if (!result.goods.ContainsKey(name)) result.goods[name] = 0;
                result.goods[name] += quantity;
            }
            return result;
        }
        public string StockAdvice(IngredientStockStatus row)
        {
            if(row.available>0)return row.available<=(day&&day.tasks?day.tasks.lowStockPortions:2)?"Sắp hết trong bếp":"Sẵn sàng";
            if(row.kitchen>0)return "Hàng bếp đang được giữ / chuyển";
            if(row.warehouse>0)return "Tiếp hàng từ kho sau vào bếp";
            if(row.receiving>0)return "Cất / mở thùng rồi tiếp vào bếp";
            if(row.other>0)return "Đặt hàng từ tay / túi vào tủ, kệ bếp";
            return "Hết hàng · Mua thêm trên PC";
        }
        public StockSlot BurgerSource(IngredientKind kind,StockSlot preferred=null)
            => StoredSlots.FirstOrDefault(s=>(!preferred||s==preferred)&&s.item.ingredient==kind&&!s.reserved&&s.item.ReadyForBurger);
        public bool Consume(IngredientKind kind,StockSlot preferred=null,bool forBurger=false)
        {
            var slot = forBurger?BurgerSource(kind,preferred):preferred?StoredSlots.FirstOrDefault(s=>s==preferred&&s.item.ingredient==kind&&!s.reserved):StoredSlots.FirstOrDefault(s => s.item.ingredient == kind&&!s.reserved);
            if(!slot&&forBurger&&kind==IngredientKind.Lettuce&&Available(kind))
            {day.hud.Notify("Rau làm burger phải được rửa rồi thái. Đặt rau đã sơ chế trở lại tủ / kệ bếp.");return false;}
            if (!slot) { day.hud.Notify("Hết " + Name(kind) + ". Mua hàng trên PC rồi cất nguyên liệu vào kho."); return false; }
            var item = slot.item; item.units--; day.ingredientCost += item.portionCost;
            if (item.units == 0) { slot.item = null; item.gameObject.SetActive(false); }
            return true;
        }
        public string Summary => $"KHO  Thịt {Count(IngredientKind.Beef)} · Bánh {Count(IngredientKind.Bun)} · Rau {Count(IngredientKind.Lettuce)} · Sốt {Count(IngredientKind.Sauce)}\nKhoai {Count(IngredientKind.Potato)} · Nước nền {Count(IngredientKind.DrinkBase)} · Ly {Count(IngredientKind.Cup)}";
        public static string Name(IngredientKind kind) => kind == IngredientKind.Beef ? "thịt bò" : kind == IngredientKind.Bun ? "bánh burger" : kind == IngredientKind.Lettuce ? "rau xà lách" : kind==IngredientKind.Cheese?"phô mai":kind==IngredientKind.Tomato?"cà chua":kind==IngredientKind.Potato?"khoai tây":kind==IngredientKind.DrinkBase?"nước nền":kind==IngredientKind.Cup?"ly":kind==IngredientKind.Sauce?"sốt":"không có nguyên liệu";
        public static IngredientKind KindForProduct(int index) => index == 0 ? IngredientKind.Beef : index == 1 ? IngredientKind.Lettuce : index == 2 ? IngredientKind.Bun : index == 3 ? IngredientKind.Cheese : index == 4 ? IngredientKind.Tomato : index == 5 ? IngredientKind.Sauce : index==9?IngredientKind.Potato:index==10?IngredientKind.DrinkBase:index==11?IngredientKind.Cup:IngredientKind.None;
        public static int PackSize(int index) => index == 1||index==9 ? 12 : index == 5||index==10||index==11 ? 16 : 8;
    }
}
