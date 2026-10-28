using UnityEngine;

namespace FastFoodPrototype
{
    public enum SlotStorage { Worktop, DryShelf, Refrigerator, Freezer, Utensils }
    public sealed class StockSlot : KitchenStation
    {
        public KitchenCarry carry;
        public StockItem item;
        public Transform anchor;
        public SlotStorage storage;
        public KitchenFridge fridge;
        [System.NonSerialized] public bool reserved;
        public bool IsAccessible => !fridge || fridge.IsOpen;
        public override string Prompt => !IsAccessible ? "Mở cửa tủ trước" : item ? "[E] Lấy " + item.Status
            : carry.Held ? "[E] Đặt " + carry.Held.displayName + " vào ô này" : "Ô trống · Mang đồ tới và nhấn E";
        public bool CanAccept(StockItem candidate)
        {
            if(reserved){carry.Tell("Nhân viên đang dùng ô này.");return false;}
            if (!IsAccessible) { carry.Tell("Mở tủ trước khi cất đồ."); return false; }
            if (item) { carry.Tell("Ô này đã có đồ. Hãy chọn ô trống."); return false; }
            bool valid = storage == SlotStorage.Worktop
                || storage == SlotStorage.DryShelf && candidate.storage == FoodStorage.Dry
                || storage == SlotStorage.Refrigerator && candidate.storage == FoodStorage.Chilled
                || storage == SlotStorage.Freezer && candidate.storage == FoodStorage.Frozen
                || storage == SlotStorage.Utensils && candidate.storage == FoodStorage.Utensil;
            if (!valid) carry.Tell("Không đúng khu bảo quản. Dùng ngăn lạnh, ngăn đông hoặc kệ khô phù hợp.");
            return valid;
        }
        public void Put(StockItem value)
        {
            item = value; reserved = false; value.transform.SetParent(anchor ? anchor : transform, false);
            value.transform.localPosition = Vector3.zero; value.transform.localRotation = Quaternion.identity;
            var package=value.GetComponent<DeliveryPackage>();if(package&&package.sealedBox&&StockArea.IsWarehouse(this))package.Unpack();
        }
        public override void Interact()
        {
            if (!IsAccessible) { carry.Tell("Mở cửa tủ trước."); return; }
            if (carry.Held) carry.Place(this); else carry.Take(this);
        }
    }
}
