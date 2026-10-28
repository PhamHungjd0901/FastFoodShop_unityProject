using UnityEngine;

namespace FastFoodPrototype
{
    public enum KitchenProcess { Heat, Fry, Cut, Wash }
    public sealed class KitchenAppliance : KitchenStation
    {
        public KitchenProcess process;
        public KitchenCarry carry;
        public Transform workPoint;
        public float duration = 3;
        public StockItem Item { get; private set; }
        public bool Ready { get; private set; }
        private float elapsed;
        public float Elapsed => elapsed;
        public void Restore(StockItem value, bool ready, float time) { Item = value; Ready = ready; elapsed = time; if (Item) { Item.transform.SetParent(workPoint, false); Item.transform.localPosition = Vector3.zero; } }
        public override string Prompt => Item ? Ready ? "[E] Lấy " + Item.Status : "Đang xử lý · " + Mathf.CeilToInt(duration - elapsed) + " giây"
            : "[E] Đặt món phù hợp để " + (process == KitchenProcess.Heat ? "nướng / hâm nóng" : process == KitchenProcess.Fry ? "chiên" : process == KitchenProcess.Cut ? "sơ chế" : "rửa dụng cụ");
        public override void Interact()
        {
            if (Item)
            {
                if (!Ready) { carry.Tell(Prompt); return; }
                if (carry.TakeFromAppliance(Item)) { Item = null; Ready = false; } else carry.Tell("Cần tay trống để lấy món.");
                return;
            }
            var candidate = carry.Held;
            if (!candidate) { carry.Tell("Cầm một món từ tủ hoặc kệ trước."); return; }
            bool valid = process == KitchenProcess.Heat ? candidate.canHeat : process == KitchenProcess.Fry ? candidate.canFry : process == KitchenProcess.Cut ? candidate.canCut : candidate.canWash;
            if (!valid || candidate.processed && process != KitchenProcess.Wash) { carry.Tell("Món này không phù hợp hoặc đã sơ chế xong."); return; }
            Item = carry.Release(); Item.transform.SetParent(workPoint, false); Item.transform.localPosition = Vector3.zero; Item.transform.localRotation = Quaternion.identity;
            Ready = false; elapsed = 0;
        }
        private void Update()
        {
            if (!Item || Ready) return;
            elapsed += Time.deltaTime;
            if (elapsed < duration) return;
            Ready = true;
            if (process == KitchenProcess.Wash) Item.washed = true;
            else
            {
                Item.processed = true;
                Item.visualState = process == KitchenProcess.Cut ? 2 : 1;
                Item.ReplaceVisual(process == KitchenProcess.Cut ? Item.cutVisual : Item.cookedVisual);
                if (Item.storage == FoodStorage.Frozen) Item.storage = FoodStorage.Chilled;
            }
            carry.Tell(stationName + " đã xong. Nhấn E để lấy.");
        }
    }
}
