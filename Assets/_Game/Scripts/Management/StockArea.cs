using UnityEngine;
namespace FastFoodPrototype
{
    public enum StockAreaKind { Service, Warehouse }
    public sealed class StockArea : MonoBehaviour
    {
        public StockAreaKind kind;
        public static bool IsWarehouse(StockSlot slot){var area=slot.GetComponentInParent<StockArea>();return area&&area.kind==StockAreaKind.Warehouse;}
    }
}
