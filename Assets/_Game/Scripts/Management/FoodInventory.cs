using System.Linq;
using UnityEngine;
namespace FastFoodPrototype
{
    public enum IngredientKind { None, Beef, Bun, Lettuce, Sauce, Cheese, Tomato, Potato, DrinkBase, Cup }
    public sealed class FoodInventory : MonoBehaviour
    {
        public TruckDelivery delivery;
        public ShopDay day;
        public System.Collections.Generic.IEnumerable<StockSlot> StoredSlots => FindObjectsByType<StockSlot>(FindObjectsSortMode.None)
            .Where(s => s.item && s.item.gameObject.activeInHierarchy && s.item.units > 0 && !delivery.receivingSlots.Contains(s)&&!StockArea.IsWarehouse(s));
        public int Count(IngredientKind kind) => StoredSlots.Where(s => s.item.ingredient == kind).Sum(s => s.item.units);
        public bool Consume(IngredientKind kind,StockSlot preferred=null)
        {
            var slot = preferred?StoredSlots.FirstOrDefault(s=>s==preferred&&s.item.ingredient==kind):StoredSlots.FirstOrDefault(s => s.item.ingredient == kind&&!s.reserved);
            if (!slot) { day.hud.Notify("Hết " + Name(kind) + ". Mua hàng trên PC rồi cất nguyên liệu vào kho."); return false; }
            var item = slot.item; item.units--; day.ingredientCost += item.portionCost;
            if (item.units == 0) { slot.item = null; item.gameObject.SetActive(false); }
            return true;
        }
        public string Summary => $"KHO  Thịt {Count(IngredientKind.Beef)} · Bánh {Count(IngredientKind.Bun)} · Rau {Count(IngredientKind.Lettuce)} · Sốt {Count(IngredientKind.Sauce)}\nKhoai {Count(IngredientKind.Potato)} · Nước nền {Count(IngredientKind.DrinkBase)} · Ly {Count(IngredientKind.Cup)}";
        public static string Name(IngredientKind kind) => kind == IngredientKind.Beef ? "thịt bò" : kind == IngredientKind.Bun ? "bánh burger" : kind == IngredientKind.Lettuce ? "rau" : kind==IngredientKind.Potato?"khoai tây":kind==IngredientKind.DrinkBase?"nước nền":kind==IngredientKind.Cup?"ly":"sốt";
        public static IngredientKind KindForProduct(int index) => index == 0 ? IngredientKind.Beef : index == 1 ? IngredientKind.Lettuce : index == 2 ? IngredientKind.Bun : index == 3 ? IngredientKind.Cheese : index == 4 ? IngredientKind.Tomato : index == 5 ? IngredientKind.Sauce : index==9?IngredientKind.Potato:index==10?IngredientKind.DrinkBase:index==11?IngredientKind.Cup:IngredientKind.None;
        public static int PackSize(int index) => index == 1||index==9 ? 12 : index == 5||index==10||index==11 ? 16 : 8;
    }
}
