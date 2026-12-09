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
        public bool boxedDelivery;
        bool boxedTrip;
        public bool IsBusy { get; private set; }
        public int DeliveredItems { get; private set; }
        public int CompletedDeliveries { get; private set; }
        public string Status { get; private set; } = "Xe sẵn sàng · Hàng sẽ tới sân sau";
        private readonly List<int> manifest = new List<int>();
        private StockSlot[] reservedFood;
        private Transform[] reservedEquipment;
        private float elapsed;
        private bool unloaded;
        // Arrives from the north-west corner of the street grid along the west and rear roads; leaves east, then north-east.
        private RoadPath arrival, departure;
        private const float DepartureSpeed = 9, TurnOutSeconds = 1.5f;
        private void Start()
        {
            float y = dock.y;
            arrival = RoadPath.Build(new[] { new Vector3(TownGrid.RoadX[0], y, TownGrid.RoadZ[3]), new Vector3(TownGrid.RoadX[0], y, dock.z), dock }, 0, 6);
            departure = RoadPath.Build(new[] { dock, new Vector3(TownGrid.RoadX[3], y, dock.z), new Vector3(TownGrid.RoadX[3], y, TownGrid.RoadZ[3]) }, 0, 6);
            if(!IsBusy)truck.gameObject.SetActive(false);
        }
        public DeliveryState Capture() => new DeliveryState { busy=IsBusy,boxed=boxedTrip,unloaded=unloaded,elapsed=elapsed,delivered=DeliveredItems,completed=CompletedDeliveries,manifest=manifest.ToArray(),food=reservedFood?.Select(s=>PersistIdentity.Id(s)).ToArray(),equipment=reservedEquipment?.Select(t=>System.Array.IndexOf(equipmentBays,t)).ToArray() };
        public void Restore(DeliveryState state, Dictionary<string,PersistIdentity> map)
        {
            if(state==null)return; IsBusy=state.busy;boxedTrip=state.boxed;unloaded=state.unloaded;elapsed=state.elapsed;DeliveredItems=state.delivered;CompletedDeliveries=state.completed;manifest.Clear();if(state.manifest!=null)manifest.AddRange(state.manifest);
            reservedFood=state.food?.Where(id=>map.ContainsKey(id)).Select(id=>map[id].GetComponent<StockSlot>()).ToArray()??new StockSlot[0];
            reservedEquipment=state.equipment?.Where(i=>i>=0&&i<equipmentBays.Length).Select(i=>equipmentBays[i]).ToArray()??new Transform[0];
            foreach(var slot in reservedFood)slot.reserved=IsBusy&&!unloaded;truck.gameObject.SetActive(IsBusy);Status=IsBusy?"Đã khôi phục chuyến giao đang tới":"Xe sẵn sàng";
        }
        public bool TryOrder(int[] cart, out string message)
        {
            message = "";
            if (IsBusy) { message = "Xe đang giao đơn trước. Chờ xe rời sân rồi đặt tiếp."; return false; }
            if (cart == null || cart.Length != catalogue.products.Length || cart.Any(n => n < 0 || n > 3)) { message = "Số lượng không hợp lệ."; return false; }
            int count = cart.Sum(); if (count == 0 || count > 8) { message = "Mỗi chuyến nhận từ 1 tới 8 món, tối đa 3 mỗi loại."; return false; }
            long total = 0; int foods = 0, equipment = 0;
            for (int i = 0; i < cart.Length; i++) { total += (long)cart[i] * catalogue.products[i].price; if (catalogue.products[i].IsEquipment) equipment += cart[i]; else foods += cart[i]; }
            if(boxedDelivery){foods=count;equipment=0;}
            if (total <= 0 || total > shop.Money) { message = "Không đủ tiền. Giỏ hàng được giữ nguyên."; return false; }
            var freeFood = receivingSlots.Where(s => !s.item && !s.reserved).Take(foods).ToArray();
            var freeEquipment = equipmentBays.Where(b => !Physics.OverlapBox(b.position + Vector3.up, new Vector3(.85f, 1, .65f), Quaternion.identity, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore).Any(c => c.GetComponentInParent<MovableEquipment>())).Take(equipment).ToArray();
            if (freeFood.Length < foods || freeEquipment.Length < equipment) { message = "Sân nhận hàng chưa đủ chỗ. Dọn đồ của chuyến trước rồi đặt tiếp."; return false; }
            if (!shop.Spend((int)total)) { message = "Không đủ tiền."; return false; }
            if(ShopDay.Current){int a=0,b=0;for(int i=0;i<cart.Length;i++){if(catalogue.products[i].IsEquipment)b+=cart[i]*catalogue.products[i].price;else a+=cart[i]*catalogue.products[i].price;}ShopDay.Current.RecordPurchase(a,b);}
            manifest.Clear(); for (int i = 0; i < cart.Length; i++) for (int n = 0; n < cart[i]; n++) manifest.Add(i);
            reservedFood = freeFood; foreach (var s in reservedFood) s.reserved = true; reservedEquipment = freeEquipment;
            IsBusy = true;boxedTrip=boxedDelivery; elapsed = 0; unloaded = false; truck.gameObject.SetActive(true); arrival.Sample(0, out var first, out var heading); truck.SetPositionAndRotation(first, Quaternion.LookRotation(heading));
            message = $"Đã thanh toán ${total:N0}. Xe đang tới giao {count} món tại sân sau."; Status = message; shop.hud.Notify(message); return true;
        }
        private void Update()
        {
            if (!IsBusy) return;
            elapsed += Time.deltaTime;
            if (elapsed < driveSeconds)
            {
                arrival.Sample(arrival.Length * Mathf.Sin(Mathf.Clamp01(elapsed / driveSeconds) * Mathf.PI / 2), out var at, out var heading); truck.position = at; truck.rotation = Quaternion.LookRotation(heading); Status = $"Xe đang tới · {Mathf.CeilToInt(driveSeconds + turnSeconds + unloadSeconds - elapsed)} giây";
            }
            else if (elapsed < driveSeconds + turnSeconds)
            {
                truck.position = dock; truck.rotation = Quaternion.Slerp(Quaternion.Euler(0,90,0), Quaternion.identity, (elapsed-driveSeconds)/turnSeconds); Status = "Xe đang vào vị trí nhận hàng";
            }
            else if (elapsed < driveSeconds + turnSeconds + unloadSeconds) Status = "Đang dỡ hàng xuống khay và sân bên trái";
            else
            {
                if (!unloaded) Deliver();
                float leaving = elapsed - driveSeconds - turnSeconds - unloadSeconds;
                if (leaving < TurnOutSeconds) { truck.position = dock; truck.rotation = Quaternion.Slerp(Quaternion.identity, Quaternion.Euler(0, 90, 0), Mathf.SmoothStep(0, 1, leaving / TurnOutSeconds)); }
                else
                {
                    float travelled = (leaving - TurnOutSeconds) * DepartureSpeed;
                    departure.Sample(travelled, out var at, out var heading); truck.position = at; truck.rotation = Quaternion.LookRotation(heading);
                    if (travelled >= departure.Length) { IsBusy = false; truck.gameObject.SetActive(false); Status = "Đã giao hàng · Lấy đồ ở sân sau"; }
                }
            }
        }
        private void Deliver()
        {
            unloaded = true; int food = 0, equipment = 0;
            foreach (int index in manifest)
            {
                var product = catalogue.products[index];
                if(boxedTrip)
                {var package=CargoDelivery.Current.Create(index);ShopDay.Current.saves.Register(package.gameObject,index);reservedFood[food++].Put(package.stock);DeliveredItems++;continue;}
                if (product.IsEquipment)
                {
                    var bay = reservedEquipment[equipment++]; var item = Instantiate(product.equipment, bay.position, Quaternion.identity); item.name = product.title;
                    foreach (var f in item.GetComponentsInChildren<StockSlot>(true)) f.carry = carry;
                    foreach (var a in item.GetComponentsInChildren<KitchenAppliance>(true)) a.carry = carry;
                    if(ShopDay.Current)ShopDay.Current.saves.Register(item.gameObject,index);
                }
                else { var item = Instantiate(product.ingredient); item.name = product.title; if(ShopDay.Current)ShopDay.Current.saves.Register(item.gameObject,index); reservedFood[food++].Put(item); }
                DeliveredItems++;
            }
            CompletedDeliveries++; Status = $"Đã giao {manifest.Count} món tại sân sau"; shop.hud.Notify(Status + (boxedTrip?". E lấy thùng rồi đặt vào ô kho để mở.":". E lấy nguyên liệu; giữ "+GameBindings.Label(GameAction.ContextAction)+" để mang thiết bị vào quán.")); manifest.Clear();
        }
    }
}
