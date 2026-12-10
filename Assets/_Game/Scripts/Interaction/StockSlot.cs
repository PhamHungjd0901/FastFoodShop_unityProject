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
        public bool Fits(StockItem candidate)=>candidate&&(allowedIngredients.Length>0?System.Array.IndexOf(allowedIngredients,candidate.ingredient)>=0:storage==SlotStorage.Worktop||storage==SlotStorage.DryShelf&&candidate.storage==FoodStorage.Dry||storage==SlotStorage.Refrigerator&&candidate.storage==FoodStorage.Chilled||storage==SlotStorage.Freezer&&candidate.storage==FoodStorage.Frozen||storage==SlotStorage.Utensils&&candidate.storage==FoodStorage.Utensil);
        public bool CanStack(StockItem candidate)=>maxUnits>0&&item&&candidate&&item!=candidate&&Fits(candidate)&&item.ingredient==candidate.ingredient&&item.washed==candidate.washed&&item.processed==candidate.processed&&item.visualState==candidate.visualState&&Mathf.Approximately(item.portionCost,candidate.portionCost)&&item.units+candidate.units<=maxUnits;
        public bool HasRoomFor(StockItem candidate)=>Fits(candidate)&&(!item?(maxUnits<=0||candidate.units<=maxUnits):CanStack(candidate));
        public override string Prompt
        {
            get
            {
                if(reserved&&!ReservedForPlayer)return "Ô đang được nhân viên sử dụng · Chọn ô khác";
                if(!IsAccessible)return "Mở cửa tủ trước để lấy / đặt đồ";
                if(carry.Held)return CanStack(carry.Held)?"[E] Xếp thêm "+carry.Held.displayName+" · "+item.units+"/"+maxUnits:item?"Ô đã có đồ hoặc đầy · Chọn ô phù hợp":!HasRoomFor(carry.Held)?"Không đúng loại hàng hoặc quá sức chứa của ngăn":"[E] Đặt "+carry.Held.displayName+" vào ô này";
                if(!carry.HandsFree)return "Tay đang bận · Đặt món xuống trước";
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
        public void Put(StockItem value)
        {
            if(CanStack(value))
            {
                item.units+=value.units;value.gameObject.SetActive(false);Destroy(value.gameObject);reserved=false;return;
            }
            item = value; reserved = false;
            var body=value.GetComponent<Rigidbody>();if(body){body.linearVelocity=Vector3.zero;body.angularVelocity=Vector3.zero;body.isKinematic=true;body.useGravity=false;}
            var dropped=value.GetComponent<DroppedItem>();if(dropped){dropped.enabled=false;Destroy(dropped);}
            value.transform.SetParent(anchor ? anchor : transform, false);
            value.transform.localPosition = Vector3.zero; value.transform.localRotation = Quaternion.identity;
            var package=value.GetComponent<DeliveryPackage>();if(package&&package.sealedBox&&StockArea.IsWarehouse(this))package.Unpack();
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
