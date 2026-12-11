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
        int[] pending;
        float nextDispatchCheck;
        public long PendingItems => pending == null ? 0 : pending.Sum(quantity => (long)quantity);
        private StockSlot[] reservedFood;
        private Transform[] reservedEquipment;
        private float elapsed;
        private bool unloaded;
        // Arrives from the north-west corner of the street grid along the west and rear roads; leaves east, then north-east.
        private RoadPath arrival, departure;
        private const float DepartureSpeed = 9, TurnOutSeconds = 1.5f;
        public bool IsReceivingSlot(StockSlot slot) => slot && receivingSlots != null && System.Array.IndexOf(receivingSlots, slot) >= 0;
        private void Awake()
        {
            pending = new int[catalogue.products.Length];
            float y = dock.y;
            arrival = RoadPath.Build(new[] { new Vector3(TownGrid.RoadX[0], y, TownGrid.RoadZ[3]), new Vector3(TownGrid.RoadX[0], y, dock.z), dock }, 0, 6);
            departure = RoadPath.Build(new[] { dock, new Vector3(TownGrid.RoadX[3], y, dock.z), new Vector3(TownGrid.RoadX[3], y, TownGrid.RoadZ[3]) }, 0, 6);
            if(!IsBusy)truck.gameObject.SetActive(false);
        }
        public DeliveryState Capture() => new DeliveryState { busy=IsBusy,boxed=boxedTrip,unloaded=unloaded,elapsed=elapsed,delivered=DeliveredItems,completed=CompletedDeliveries,pending=(int[])pending.Clone(),manifest=manifest.ToArray(),food=reservedFood?.Select(s=>PersistIdentity.Id(s)).ToArray(),equipment=reservedEquipment?.Select(t=>System.Array.IndexOf(equipmentBays,t)).ToArray() };
        public void Restore(DeliveryState state, Dictionary<string,PersistIdentity> map)
        {
            System.Array.Clear(pending, 0, pending.Length);
            state ??= new DeliveryState();
            if (state.pending != null)
                for (int i = 0; i < Mathf.Min(state.pending.Length, pending.Length); i++)
                    pending[i] = Mathf.Max(0, state.pending[i]);
            IsBusy=state.busy;boxedTrip=state.boxed;unloaded=state.unloaded;elapsed=state.elapsed;DeliveredItems=state.delivered;CompletedDeliveries=state.completed;manifest.Clear();
            if(state.manifest!=null)manifest.AddRange(state.manifest.Where(i=>i>=0&&i<pending.Length));
            reservedFood=state.food?.Where(id=>map.ContainsKey(id)).Select(id=>map[id].GetComponent<StockSlot>()).ToArray()??new StockSlot[0];
            reservedEquipment=state.equipment?.Where(i=>i>=0&&i<equipmentBays.Length).Select(i=>equipmentBays[i]).ToArray()??new Transform[0];
            if (IsBusy && !unloaded)
            {
                int foodCount = boxedTrip ? manifest.Count : manifest.Count(i => !catalogue.products[i].IsEquipment);
                if (foodCount != reservedFood.Length || manifest.Count - foodCount != reservedEquipment.Length)
                {
                    // A receiving rack may be missing in an older layout. Keep the already paid order.
                    foreach (int index in manifest) pending[index]++;
                    manifest.Clear();
                    IsBusy = false;
                }
            }
            foreach(var slot in reservedFood)if(slot)slot.reserved=IsBusy&&!unloaded;
            nextDispatchCheck = 0;
            truck.gameObject.SetActive(IsBusy);
            Status=IsBusy?"Đã khôi phục chuyến giao đang tới":PendingItems>0?"Còn hàng đã thanh toán chờ giao":"Xe sẵn sàng";
        }
        public bool TryOrder(int[] cart, out string message)
        {
            message = "";
            if (cart == null || cart.Length != catalogue.products.Length) { message = "Giỏ hàng không hợp lệ."; return false; }
            long count = 0, total = 0;
            int equipmentCost = 0;
            for (int i = 0; i < cart.Length; i++)
            {
                int quantity = cart[i];
                var product = catalogue.products[i];
                if (quantity < 0 || quantity > int.MaxValue - pending[i] || quantity > 0 && product.price <= 0)
                { message = "Số lượng hoặc giá hàng không hợp lệ."; return false; }
                long price = (long)quantity * product.price;
                total += price;
                if (total > shop.Money) { message = "Không đủ tiền. Giỏ hàng được giữ nguyên."; return false; }
                if (product.IsEquipment) equipmentCost += (int)price;
                count += quantity;
            }
            if (count == 0) { message = "Giỏ hàng đang trống."; return false; }
            if (!shop.Spend((int)total)) { message = "Không đủ tiền. Giỏ hàng được giữ nguyên."; return false; }
            if (ShopDay.Current) ShopDay.Current.RecordPurchase((int)total - equipmentCost, equipmentCost);
            for (int i = 0; i < cart.Length; i++) pending[i] += cart[i];
            if (!IsBusy) TryDispatch();
            message = $"Đã thanh toán ${total:N0} cho {count:N0} món. Hàng sẽ giao theo số ô trống ở sân sau.";
            shop.hud.Notify(message);
            return true;
        }

        void TryDispatch()
        {
            if (PendingItems == 0) return;
            bool useBoxes = boxedDelivery || gameObject.scene.name == "Restaurant_District1";
            var freeFood = receivingSlots.Where(s => s && !s.item && !s.reserved).ToArray();
            var freeEquipment = useBoxes ? System.Array.Empty<Transform>() : equipmentBays.Where(b => b &&
                !Physics.OverlapBox(b.position + Vector3.up, new Vector3(.85f, 1, .65f), Quaternion.identity,
                    Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore).Any(c => c.GetComponentInParent<MovableEquipment>())).ToArray();
            int foods = 0, equipment = 0;
            manifest.Clear();
            for (int i = 0; i < pending.Length; i++)
            {
                bool needsBay = !useBoxes && catalogue.products[i].IsEquipment;
                int quantity = Mathf.Min(pending[i], needsBay ? freeEquipment.Length - equipment : freeFood.Length - foods);
                for (int n = 0; n < quantity; n++) manifest.Add(i);
                pending[i] -= quantity;
                if (needsBay) equipment += quantity;
                else foods += quantity;
            }
            if (manifest.Count == 0)
            {
                Status = $"Còn {PendingItems:N0} món đã thanh toán · Dọn ô sân sau để nhận tiếp";
                return;
            }
            reservedFood = freeFood.Take(foods).ToArray();
            foreach (var slot in reservedFood) slot.reserved = true;
            reservedEquipment = freeEquipment.Take(equipment).ToArray();
            IsBusy = true;
            boxedTrip = useBoxes;
            elapsed = 0;
            unloaded = false;
            truck.gameObject.SetActive(true);
            arrival.Sample(0, out var first, out var heading);
            truck.SetPositionAndRotation(first, Quaternion.LookRotation(heading));
            Status = $"Xe đang tới · {manifest.Count} món trong chuyến này";
        }
        private void Update()
        {
            if (!IsBusy)
            {
                if (PendingItems > 0 && Time.time >= nextDispatchCheck)
                {
                    nextDispatchCheck = Time.time + .5f;
                    TryDispatch();
                }
                return;
            }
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
                    if (travelled >= departure.Length) { IsBusy = false; truck.gameObject.SetActive(false); Status = PendingItems > 0 ? $"Còn {PendingItems:N0} món chờ chuyến sau" : "Đã giao hàng · Lấy đồ ở sân sau"; }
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
                {
                    var slot = reservedFood[food++];
                    if (!slot || slot.item) { if (slot) slot.reserved = false; pending[index]++; continue; }
                    var package = CargoDelivery.Current.Create(index);
                    ShopDay.Current.saves.Register(package.gameObject,index);
                    slot.Put(package.stock,false);
                    DeliveredItems++;
                    continue;
                }
                if (product.IsEquipment)
                {
                    var bay = reservedEquipment[equipment++]; var item = Instantiate(product.equipment, bay.position, Quaternion.identity); item.name = product.title;
                    foreach (var f in item.GetComponentsInChildren<StockSlot>(true)) f.carry = carry;
                    foreach (var a in item.GetComponentsInChildren<KitchenAppliance>(true)) a.carry = carry;
                    if(ShopDay.Current)ShopDay.Current.saves.Register(item.gameObject,index);
                }
                else
                {
                    var slot = reservedFood[food++];
                    if (!slot || slot.item) { if (slot) slot.reserved = false; pending[index]++; continue; }
                    var item = Instantiate(product.ingredient);
                    item.name = product.title;
                    if (ShopDay.Current) ShopDay.Current.saves.Register(item.gameObject,index);
                    slot.Put(item);
                }
                DeliveredItems++;
            }
            CompletedDeliveries++; Status = $"Đã giao {manifest.Count} món tại sân sau"+(PendingItems>0?$" · Còn {PendingItems:N0} món chờ giao":""); shop.hud.Notify(Status + (boxedTrip?". E lấy thùng rồi đặt vào bếp hoặc kho để mở.":". E lấy nguyên liệu; giữ "+GameBindings.Label(GameAction.ContextAction)+" để mang thiết bị vào quán.")); manifest.Clear();
        }
    }
}
