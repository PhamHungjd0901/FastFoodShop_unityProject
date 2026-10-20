using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace FastFoodPrototype
{
    public sealed class TruckDelivery : MonoBehaviour
    {
        public ShopManagement shop;
        public ShopCatalog catalogue;
        public Transform truck;
        public Vector3 start, dock;
        public StockSlot[] receivingSlots;
        public Transform[] equipmentBays;
        public KitchenCarry carry;
        public float driveSeconds = 8, turnSeconds = 2, unloadSeconds = 2, departureSeconds = 5;
        public bool IsBusy { get; private set; }
        public int DeliveredItems { get; private set; }
        public int CompletedDeliveries { get; private set; }
        public string Status { get; private set; } = "Xe sẵn sàng · Hàng sẽ tới sân sau";
        private readonly List<int> manifest = new List<int>();
        private StockSlot[] reservedFood;
        private Transform[] reservedEquipment;
        private float elapsed;
        private bool unloaded;
        private void Start() { truck.gameObject.SetActive(false); }
        public bool TryOrder(int[] cart, out string message)
        {
            message = "";
            if (IsBusy) { message = "Xe đang giao đơn trước. Chờ xe rời sân rồi đặt tiếp."; return false; }
            if (cart == null || cart.Length != catalogue.products.Length || cart.Any(n => n < 0 || n > 3)) { message = "Số lượng không hợp lệ."; return false; }
            int count = cart.Sum(); if (count == 0 || count > 8) { message = "Mỗi chuyến nhận từ 1 tới 8 món, tối đa 3 mỗi loại."; return false; }
            long total = 0; int foods = 0, equipment = 0;
            for (int i = 0; i < cart.Length; i++) { total += (long)cart[i] * catalogue.products[i].price; if (catalogue.products[i].IsEquipment) equipment += cart[i]; else foods += cart[i]; }
            if (total <= 0 || total > shop.Money) { message = "Không đủ tiền. Giỏ hàng được giữ nguyên."; return false; }
            var freeFood = receivingSlots.Where(s => !s.item && !s.reserved).Take(foods).ToArray();
            var freeEquipment = equipmentBays.Where(b => !Physics.OverlapBox(b.position + Vector3.up, new Vector3(.85f, 1, .65f), Quaternion.identity, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore).Any(c => c.GetComponentInParent<MovableEquipment>())).Take(equipment).ToArray();
            if (freeFood.Length < foods || freeEquipment.Length < equipment) { message = "Sân nhận hàng chưa đủ chỗ. Dọn đồ của chuyến trước rồi đặt tiếp."; return false; }
            if (!shop.Spend((int)total)) { message = "Không đủ tiền."; return false; }
            manifest.Clear(); for (int i = 0; i < cart.Length; i++) for (int n = 0; n < cart[i]; n++) manifest.Add(i);
            reservedFood = freeFood; foreach (var s in reservedFood) s.reserved = true; reservedEquipment = freeEquipment;
            IsBusy = true; elapsed = 0; unloaded = false; truck.gameObject.SetActive(true); truck.SetPositionAndRotation(start, Quaternion.Euler(0, 90, 0));
            message = $"Đã thanh toán ${total:N0}. Xe đang tới giao {count} món tại sân sau."; Status = message; shop.hud.Notify(message); return true;
        }
        private void Update()
        {
            if (!IsBusy) return;
            elapsed += Time.deltaTime;
            if (elapsed < driveSeconds)
            {
                truck.position = Vector3.Lerp(start, dock, Mathf.Clamp01(elapsed / driveSeconds)); truck.rotation = Quaternion.Euler(0, 90, 0); Status = $"Xe đang tới · {Mathf.CeilToInt(driveSeconds + turnSeconds + unloadSeconds - elapsed)} giây";
            }
            else if (elapsed < driveSeconds + turnSeconds)
            {
                truck.position = dock; truck.rotation = Quaternion.Slerp(Quaternion.Euler(0,90,0), Quaternion.identity, (elapsed-driveSeconds)/turnSeconds); Status = "Xe đang vào vị trí nhận hàng";
            }
            else if (elapsed < driveSeconds + turnSeconds + unloadSeconds) Status = "Đang dỡ hàng xuống khay và sân bên trái";
            else
            {
                if (!unloaded) Deliver();
                float leaving = (elapsed - driveSeconds - turnSeconds - unloadSeconds) / departureSeconds;
                truck.position = Vector3.Lerp(dock, start, Mathf.Clamp01(leaving));
                truck.rotation = Quaternion.Slerp(Quaternion.identity, Quaternion.Euler(0,-90,0), Mathf.Clamp01(leaving*3));
                if (leaving >= 1) { IsBusy = false; truck.gameObject.SetActive(false); Status = "Đã giao hàng · Lấy đồ ở sân sau"; }
            }
        }
        private void Deliver()
        {
            unloaded = true; int food = 0, equipment = 0;
            foreach (int index in manifest)
            {
                var product = catalogue.products[index];
                if (product.IsEquipment)
                {
                    var bay = reservedEquipment[equipment++]; var item = Instantiate(product.equipment, bay.position, Quaternion.identity); item.name = product.title;
                    foreach (var f in item.GetComponentsInChildren<StockSlot>(true)) f.carry = carry;
                    foreach (var a in item.GetComponentsInChildren<KitchenAppliance>(true)) a.carry = carry;
                }
                else { var item = Instantiate(product.ingredient); item.name = product.title; reservedFood[food++].Put(item); }
                DeliveredItems++;
            }
            CompletedDeliveries++; Status = $"Đã giao {manifest.Count} món tại sân sau"; shop.hud.Notify(Status + ". E lấy nguyên liệu; giữ F để mang thiết bị vào quán."); manifest.Clear();
        }
    }
}
