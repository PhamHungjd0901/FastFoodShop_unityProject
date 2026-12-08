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
        bool ReservedForPlayer=>reserved&&carry&&carry.Held&&carry.Origin==this;
        bool Fits(StockItem candidate)=>storage==SlotStorage.Worktop||storage==SlotStorage.DryShelf&&candidate.storage==FoodStorage.Dry||storage==SlotStorage.Refrigerator&&candidate.storage==FoodStorage.Chilled||storage==SlotStorage.Freezer&&candidate.storage==FoodStorage.Frozen||storage==SlotStorage.Utensils&&candidate.storage==FoodStorage.Utensil;
        public override string Prompt
        {
            get
            {
                if(reserved&&!ReservedForPlayer)return "Ô đang được nhân viên sử dụng · Chọn ô khác";
                if(!IsAccessible)return "Mở cửa tủ trước để lấy / đặt đồ";
                if(carry.Held)return item?"Ô đã có đồ · Chọn ô trống để đặt":!Fits(carry.Held)?"Không đúng khu bảo quản · Chọn tủ / kệ phù hợp":"[E] Đặt "+carry.Held.displayName+" vào ô này";
                if(!carry.HandsFree)return "Tay đang bận · Đặt món xuống trước";
                return item?"[E] Lấy "+item.Status:"Ô trống · Cầm nguyên liệu rồi đặt vào đây";
            }
        }
        public bool CanAccept(StockItem candidate)
        {
            if(reserved&&!ReservedForPlayer){carry.Tell("Nhân viên đang dùng ô này.");return false;}
            if (!IsAccessible) { carry.Tell("Mở tủ trước khi cất đồ."); return false; }
            if (item) { carry.Tell("Ô này đã có đồ. Hãy chọn ô trống."); return false; }
            bool valid = Fits(candidate);
            if (!valid) carry.Tell("Không đúng khu bảo quản. Dùng ngăn lạnh, ngăn đông hoặc kệ khô phù hợp.");
            return valid;
        }
        public void Put(StockItem value)
        {
            item = value; reserved = false;
            var body=value.GetComponent<Rigidbody>();if(body){body.linearVelocity=Vector3.zero;body.angularVelocity=Vector3.zero;body.isKinematic=true;body.useGravity=false;}
            var dropped=value.GetComponent<DroppedItem>();if(dropped){dropped.enabled=false;Destroy(dropped);}
            value.transform.SetParent(anchor ? anchor : transform, false);
            value.transform.localPosition = Vector3.zero; value.transform.localRotation = Quaternion.identity;
            var package=value.GetComponent<DeliveryPackage>();if(package&&package.sealedBox&&StockArea.IsWarehouse(this))package.Unpack();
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
