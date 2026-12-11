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
        public IngredientKind[] allowedIngredients=new IngredientKind[0];
        public int maxUnits;
        public bool dispenseOne;
        [System.NonSerialized] public bool reserved;
        public bool IsAccessible => !fridge || fridge.IsOpen;
        bool ReservedForPlayer=>reserved&&carry&&carry.Held&&carry.Origin==this;
        bool IsReceiving => ShopDay.Current && ShopDay.Current.delivery && ShopDay.Current.delivery.IsReceivingSlot(this);
        public bool Fits(StockItem candidate)
        {
            if (!candidate) return false;
            var package = candidate.GetComponent<DeliveryPackage>();
            var kind = candidate.ingredient;
            var foodStorage = candidate.storage;
            if (package && package.sealedBox)
            {
                if (IsReceiving) return true;
                if (package.IsEquipment) return StockArea.IsWarehouse(this) && storage == SlotStorage.Worktop;
                if (package.storeItem != null) foodStorage = FoodStorage.Utensil;
                else if (package.Product?.ingredient)
                {
                    kind = package.Product.ingredient.ingredient;
                    foodStorage = package.Product.ingredient.storage;
                }
            }
            if (allowedIngredients.Length > 0) return System.Array.IndexOf(allowedIngredients, kind) >= 0;
            return storage == SlotStorage.Worktop ||
                storage == SlotStorage.DryShelf && (foodStorage == FoodStorage.Dry || foodStorage == FoodStorage.Utensil) ||
                storage == SlotStorage.Refrigerator && foodStorage == FoodStorage.Chilled ||
                storage == SlotStorage.Freezer && foodStorage == FoodStorage.Frozen ||
                storage == SlotStorage.Utensils && foodStorage == FoodStorage.Utensil;
        }
        public bool CanStack(StockItem candidate)
        {
            if (maxUnits <= 0 || !item || !candidate || item == candidate || !Fits(candidate) || item.ingredient == IngredientKind.None) return false;
            var package = candidate.GetComponent<DeliveryPackage>();
            var source = package && package.sealedBox ? package.Product?.ingredient : candidate;
            return source && item.ingredient == source.ingredient && item.washed == source.washed &&
                item.processed == source.processed && item.visualState == source.visualState &&
                Mathf.Approximately(item.portionCost, source.portionCost) && item.units + source.units <= maxUnits;
        }
        public bool HasRoomFor(StockItem candidate)
        {
            if (!Fits(candidate)) return false;
            if (item) return CanStack(candidate);
            var package = candidate.GetComponent<DeliveryPackage>();
            int quantity = package && package.sealedBox && !IsReceiving && package.Product?.ingredient ?
                package.Product.ingredient.units : candidate.units;
            return maxUnits <= 0 || quantity <= maxUnits;
        }
        public override string Prompt
        {
            get
            {
                if(reserved&&!ReservedForPlayer)return "Ô đang được nhân viên sử dụng · Chọn ô khác";
                if(!IsAccessible)return "Mở cửa tủ trước để lấy / đặt đồ";
                if (carry.Held)
                {
                    if (CanStack(carry.Held)) return "[E] Xếp thêm " + carry.Held.displayName + " · " + item.units + "/" + maxUnits;
                    if (item) return "Ô đã có đồ hoặc đầy · Chọn ô phù hợp";
                    if (!HasRoomFor(carry.Held)) return "Không đúng loại hàng hoặc quá sức chứa của ngăn";
                    var heldPackage = carry.Held.GetComponent<DeliveryPackage>();
                    return "[E] Đặt " + carry.Held.displayName + (heldPackage && heldPackage.sealedBox && !IsReceiving ? " · Mở thùng" : "");
                }
                if(!carry.HandsFree)return "Tay đang bận · Đặt món xuống trước";
                var package=item?item.GetComponent<DeliveryPackage>():null;
                if(package&&package.sealedBox)return "[E] Lấy thùng "+package.ContentName+" · Mang vào kho / bếp rồi đặt để mở";
                return item?"[E] Lấy "+(dispenseOne?"1 phần · ":"")+item.Status:"Ô trống · Cầm nguyên liệu rồi đặt vào đây";
            }
        }
        public bool CanAccept(StockItem candidate)
        {
            if(reserved&&!ReservedForPlayer){carry.Tell("Nhân viên đang dùng ô này.");return false;}
            if (!IsAccessible) { carry.Tell("Mở tủ trước khi cất đồ."); return false; }
            bool valid = HasRoomFor(candidate);
            if (!valid) carry.Tell("Ngăn này không nhận loại hàng đó, khác mức sơ chế / giá vốn hoặc đã đầy.");
            return valid;
        }
        public void Put(StockItem value, bool revealContents = true)
        {
            var package=value.GetComponent<DeliveryPackage>();
            bool open = package && package.sealedBox && revealContents && !IsReceiving;
            if(CanStack(value))
            {
                if (open) package.Unpack();
                item.units+=value.units;value.gameObject.SetActive(false);Destroy(value.gameObject);reserved=false;return;
            }
            item = value; reserved = false;
            var body=value.GetComponent<Rigidbody>();if(body){body.linearVelocity=Vector3.zero;body.angularVelocity=Vector3.zero;body.isKinematic=true;body.useGravity=false;}
            var dropped=value.GetComponent<DroppedItem>();if(dropped){dropped.enabled=false;Destroy(dropped);}
            value.transform.SetParent(anchor ? anchor : transform, false);
            value.transform.localPosition = Vector3.zero; value.transform.localRotation = Quaternion.identity;
            if (open) package.Unpack();
            else if (package && package.sealedBox && value.TryGetComponent<BoxCollider>(out var box)) box.enabled = true;
        }
        public StockItem TakeOne()
        {
            if(reserved||!IsAccessible||!item||item.units<=0)return null;
            var portion=item.SplitOne();
            if(portion==item)item=null;
            return portion;
        }
        public override void Interact()
        {
            if(reserved&&!ReservedForPlayer){carry.Tell(Prompt);return;}
            if(!item&&!carry.Held){carry.Tell(Prompt);return;}
            if (!IsAccessible) { carry.Tell("Mở cửa tủ trước."); return; }
            if (carry.Held) carry.Place(this); else carry.Take(this);
        }
    }
}
