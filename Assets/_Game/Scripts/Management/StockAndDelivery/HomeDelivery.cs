using System.Linq;
using TMPro;
using UnityEngine;

namespace FastFoodPrototype
{
    public enum HomeDeliveryState { None, ReadyForPickup, Carrying }

    // Đơn giao tận nơi ở Quận 1: khi quán mở, thỉnh thoảng có khách gọi món tới một địa điểm trong khu phố.
    // Người chơi lấy túi ở bàn giao hàng trước quán, chạy tới điểm giao rồi bấm E để giao và nhận tiền.
    // Bản đồ (M), minimap và mũi tên chỉ hướng đọc Target của đơn này (xem CityMapUI).
    // Đơn đang giao không được lưu vào save; tải lại game thì đơn mất, quán nhận đơn mới sau ít phút.
    // Giao cho nhân viên: phân một người vị trí "Giao hàng tận nơi" (bảng phân công) -> người đó tự lấy túi,
    // đi bộ theo vỉa hè tới tận điểm giao, nhận tiền rồi quay về quán (xem StaffMember.DeliverHome).
    [DefaultExecutionOrder(-150)]
    public sealed class HomeDelivery : MonoBehaviour
    {
        public static HomeDelivery Current { get; private set; }

        // Điểm giao nằm trên vỉa hè, cách tim đường 7 m (đường rộng 10 m).
        // eastWest: đường chạy đông - tây (TownGrid.RoadZ[road]), ngược lại là đường bắc - nam (TownGrid.RoadX[road]).
        // along: toạ độ dọc theo đường; side: +1 phía bắc / đông của đường, -1 phía nam / tây.
        [System.Serializable]
        public struct Place { public string name; public bool eastWest; public int road; public float along; public int side; }

        public Place[] places =
        {
            new Place { name = "Chợ Bến Thành", eastWest = true, road = 2, along = -41, side = 1 },
            new Place { name = "Casino - sân tennis", eastWest = true, road = 2, along = 45, side = 1 },
            new Place { name = "Tháp Bitexco", eastWest = true, road = 2, along = -43, side = -1 },
            new Place { name = "Dinh Độc Lập", eastWest = true, road = 2, along = 42, side = -1 },
            new Place { name = "Nhà thờ Đức Bà", eastWest = true, road = 1, along = -43, side = 1 },
            new Place { name = "Công viên (cổng nam)", eastWest = true, road = 1, along = -1, side = 1 },
            new Place { name = "Chung cư", eastWest = true, road = 1, along = 39, side = -1 },
            new Place { name = "Dãy cửa hàng quần áo - đồ ăn", eastWest = true, road = 1, along = -30, side = -1 },
        };
        public Vector3 pickupPoint = new Vector3(6.5f, 0, -1.6f);
        public float firstOrderSeconds = 20, minGapSeconds = 45, maxGapSeconds = 100, onTimeSeconds = 180;
        public int shippingFee = 10, onTimeTip = 10;

        public HomeDeliveryState State { get; private set; }
        public string PlaceName { get; private set; } = "";
        public string MealName { get; private set; } = "";
        public int MealPrice { get; private set; }
        public int Completed { get; private set; }
        public Vector3 Destination { get; private set; }
        public Vector3 PickupPoint => pickup ? pickup.transform.position : pickupPoint;
        public bool HasOrder => State != HomeDeliveryState.None;
        // Nơi người chơi cần tới lúc này: bàn lấy túi, hoặc điểm giao khi đã cầm túi.
        public Vector3 Target => State == HomeDeliveryState.Carrying ? Destination : PickupPoint;
        public float SecondsLeft => onTimeSeconds - (Time.time - orderedAt);
        // Nhân viên đang nhận đơn này (null = người chơi tự giao)
        public StaffMember Courier { get; private set; }
        public float sidewalkOffset = 3.6f;
        // Chỗ nhân viên giao hàng đứng chờ đơn và chỗ đứng lấy túi: ngay trước bàn giao hàng, phía quán
        public Vector3 CourierStandby => Walkable(PickupPoint + new Vector3(-1.3f, 0, 1.2f));
        public Vector3 CourierPickupStand => Walkable(PickupPoint + new Vector3(0, 0, 1.1f));

        ShopDay day;
        float waited, gap, orderedAt;
        int lastPlace = -1;
        DeliveryPickupStation pickup;
        DeliveryDropStation drop;

        void Awake() { Current = this; day = GetComponent<ShopDay>(); gap = firstOrderSeconds; }
        void OnDestroy() { if (Current == this) Current = null; }

        void Start()
        {
            if (!day) day = ShopDay.Current;
            var font = day && day.tasks ? day.tasks.font : TMP_Settings.defaultFontAsset;
            pickup = DeliveryPickupStation.Create(this, Ground(pickupPoint), font);
            drop = DeliveryDropStation.Create(this, font);
        }

        void Update()
        {
            if (!day || State != HomeDeliveryState.None) return;
            // Chỉ nhận đơn khi quán đang mở; thời gian chờ tính theo giây thật trong lúc mở quán.
            if (!day.shop.IsOpen || day.sleeping) return;
            waited += Time.deltaTime;
            if (waited >= gap) CreateOrder();
        }

        // Tạo đơn mới (place = -1: chọn ngẫu nhiên, khác lần trước). Trả về false nếu đang có đơn.
        public bool CreateOrder(int place = -1)
        {
            if (State != HomeDeliveryState.None || places.Length == 0) return false;
            if (place < 0 || place >= places.Length)
            {
                place = Random.Range(0, places.Length);
                if (place == lastPlace && places.Length > 1) place = (place + 1 + Random.Range(0, places.Length - 1)) % places.Length;
            }
            lastPlace = place; PlaceName = places[place].name; Destination = Spot(places[place]);
            bool fries = Random.value < .6f, drink = Random.value < .6f;
            var meal = new MenuOrder { burger = true, fries = fries, drink = drink };
            MealPrice = meal.Price; MealName = meal.Summary;
            State = HomeDeliveryState.ReadyForPickup; orderedAt = Time.time; waited = 0;
            pickup.Refresh(); drop.Hide();
            Notify($"Đơn giao tận nơi: {MealName} tới {PlaceName}. Lấy túi ở bàn GIAO HÀNG trước quán. {GameBindings.Label(GameAction.Map)} xem bản đồ.");
            return true;
        }

        public void PickUp()
        {
            if (State != HomeDeliveryState.ReadyForPickup) return;
            if (Courier) Notify($"Bạn tự giao đơn này, {Courier.displayName} quay lại chờ đơn khác.");
            Courier = null;
            State = HomeDeliveryState.Carrying; pickup.Refresh(); drop.Show(Destination);
            Notify($"Đã lấy túi. Mang tới {PlaceName} theo mũi tên chỉ đường.");
        }

        public void Deliver() => Finish(null);

        void Finish(string by)
        {
            if (State != HomeDeliveryState.Carrying) return;
            bool onTime = SecondsLeft >= 0;
            int paid = MealPrice + shippingFee + (onTime ? onTimeTip : 0);
            int bonus = day.RecordSale(paid) - paid;
            Completed++;
            State = HomeDeliveryState.None; Courier = null; drop.Hide(); pickup.Refresh();
            waited = 0; gap = Random.Range(minGapSeconds, maxGapSeconds);
            string who = by == null ? "" : by + " ";
            string payout = onTime ? $"{who}Giao đúng giờ tới {PlaceName}! Nhận ${paid} (gồm phí ship ${shippingFee} và tiền boa ${onTimeTip})."
                : $"{who}Đã giao tới {PlaceName} nhưng trễ giờ. Nhận ${paid}, khách không boa.";
            Notify(payout + (bonus > 0 ? $" Thưởng doanh thu màn này +${bonus:N0}." : ""));
        }

        // ---------- Nhân viên giao hàng ----------
        public bool IsCourier(StaffMember member) => member && Courier == member;
        // Nhận đơn đang chờ lấy túi (mỗi đơn một người)
        public bool ClaimCourier(StaffMember member)
        {
            if (!member || State != HomeDeliveryState.ReadyForPickup || Courier && Courier != member) return false;
            Courier = member; return true;
        }
        public bool CourierPickUp(StaffMember member)
        {
            if (!IsCourier(member) || State != HomeDeliveryState.ReadyForPickup) return false;
            State = HomeDeliveryState.Carrying; pickup.Refresh(); drop.Show(Destination);
            Notify($"{member.displayName} đã lấy túi, đang giao {MealName} tới {PlaceName}.");
            return true;
        }
        public void CourierDeliver(StaffMember member) { if (IsCourier(member)) Finish(member.displayName); }
        // Nhân viên bỏ dở (đổi vị trí, hết ca...): túi chưa giao thì để lại bàn giao hàng
        public void ReleaseCourier(StaffMember member)
        {
            if (!IsCourier(member)) return;
            Courier = null;
            if (State == HomeDeliveryState.Carrying) { State = HomeDeliveryState.ReadyForPickup; drop.Hide(); pickup.Refresh(); Notify($"{member.displayName} chưa giao xong, túi để lại bàn GIAO HÀNG."); }
        }
        // Đường đi bộ theo vỉa hè: tuyến bám tim đường (TownRoute) rồi dịch sang mép phải đường
        public System.Collections.Generic.List<Vector3> CourierRoute(Vector3 from, Vector3 to)
        {
            var route = TownRoute.Find(from, to);
            var result = new System.Collections.Generic.List<Vector3>(route.Count);
            for (int i = 0; i < route.Count; i++)
            {
                if (i == 0 || i == route.Count - 1) { result.Add(route[i]); continue; }
                var a = route[i] - route[i - 1]; var b = route[i + 1] - route[i]; a.y = b.y = 0;
                if (a.sqrMagnitude < .01f || b.sqrMagnitude < .01f) { result.Add(route[i]); continue; }
                var ra = Vector3.Cross(Vector3.up, a.normalized); var rb = Vector3.Cross(Vector3.up, b.normalized);
                var n = ra + rb; if (n.sqrMagnitude < .01f) { result.Add(route[i] + ra * sidewalkOffset); continue; }
                n.Normalize(); result.Add(route[i] + n * (sidewalkOffset / Mathf.Max(.5f, Vector3.Dot(n, ra))));
            }
            result[0] = from; result[result.Count - 1] = to;
            return result;
        }
        static Vector3 Walkable(Vector3 p)
        {
            p.y = .15f;
            return UnityEngine.AI.NavMesh.SamplePosition(p, out var hit, 1.5f, UnityEngine.AI.NavMesh.AllAreas) ? hit.position : p;
        }

        // Huỷ đơn đang có (không tính tiền), ví dụ khi thử nghiệm.
        public void Cancel()
        {
            if (State == HomeDeliveryState.None) return;
            State = HomeDeliveryState.None; Courier = null; drop.Hide(); pickup.Refresh(); waited = 0;
        }

        // Vị trí điểm giao của địa điểm thứ index (đã dịch tránh vật cản trên vỉa hè).
        public Vector3 PlacePosition(int index) => Spot(places[index]);

        void Notify(string message) { if (day && day.hud) day.hud.Notify(message); }

        Vector3 Spot(Place p)
        {
            float line = p.eastWest ? TownGrid.RoadZ[p.road] : TownGrid.RoadX[p.road], across = line + p.side * 7;
            var point = p.eastWest ? new Vector3(p.along, 0, across) : new Vector3(across, 0, p.along);
            var along = p.eastWest ? Vector3.right : Vector3.forward;
            // Dịch dọc vỉa hè nếu chỗ đó có xe đậu, cột đèn, ghế...
            foreach (float d in new[] { 0, 1.5f, -1.5f, 3, -3, 4.5f, -4.5f, 6, -6 })
                if (!Blocked(point + along * d)) return Ground(point + along * d);
            return Ground(point);
        }

        static bool Blocked(Vector3 p) =>
            Physics.OverlapCapsule(p + Vector3.up * .7f, p + Vector3.up * 1.6f, .6f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
                .Any(c => c.bounds.max.y > .35f && !c.GetComponentInParent<DeliveryDropStation>() && !c.GetComponentInParent<CharacterController>()
                          && !c.GetComponentInParent<TownPedestrians>() && !c.GetComponentInParent<TownTraffic>() && !c.GetComponentInParent<TownMotorbikes>());

        static Vector3 Ground(Vector3 p)
        {
            var from = new Vector3(p.x, 6, p.z);
            foreach (var hit in Physics.RaycastAll(from, Vector3.down, 12, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore).OrderBy(h => h.distance))
                if (!hit.collider.GetComponentInParent<DeliveryDropStation>() && !hit.collider.GetComponentInParent<CharacterController>()) return hit.point;
            return new Vector3(p.x, 0, p.z);
        }

        // Dựng hình đơn giản từ khối có sẵn (không cần model): dùng chung cho bàn lấy túi và điểm giao.
        internal static GameObject Block(PrimitiveType type, Transform parent, Vector3 position, Vector3 size, Color color, bool keepCollider = false)
        {
            var go = GameObject.CreatePrimitive(type); go.transform.SetParent(parent, false);
            go.transform.localPosition = position; go.transform.localScale = size;
            if (!keepCollider) Destroy(go.GetComponent<Collider>());
            var block = new MaterialPropertyBlock(); block.SetColor("_BaseColor", color); block.SetColor("_Color", color);
            go.GetComponent<Renderer>().SetPropertyBlock(block);
            return go;
        }

        internal static TMP_Text Label(Transform parent, Vector3 position, string text, TMP_FontAsset font, float size, Color color)
        {
            var go = new GameObject("Chữ", typeof(RectTransform)); go.transform.SetParent(parent, false); go.transform.localPosition = position;
            var label = go.AddComponent<TextMeshPro>(); if (font) label.font = font;
            label.text = text; label.fontSize = size; label.color = color; label.alignment = TextAlignmentOptions.Center;
            label.rectTransform.sizeDelta = new Vector2(4, 1);
            return label;
        }

        // Cột sáng đứng thẳng để thấy điểm giao từ xa. Nằm ở layer Ignore Raycast:
        // không chặn tia tương tác, và camera bản đồ không chụp nó vào ảnh nền.
        internal static GameObject Beam(Transform parent, Color color, float height)
        {
            var beam = Block(PrimitiveType.Cylinder, parent, new Vector3(0, height / 2, 0), new Vector3(.18f, height / 2, .18f), color);
            beam.name = "Cột sáng chỉ đường"; beam.layer = 2;
            beam.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return beam;
        }
    }

    // Bàn GIAO HÀNG trước cửa quán: có túi đồ ăn khi có đơn mới.
    public sealed class DeliveryPickupStation : KitchenStation
    {
        HomeDelivery orders; GameObject bag, beam;

        public static DeliveryPickupStation Create(HomeDelivery orders, Vector3 position, TMP_FontAsset font)
        {
            var go = new GameObject("Bàn giao hàng tận nơi"); go.transform.position = position;
            go.transform.rotation = Quaternion.Euler(0, 180, 0);
            var station = go.AddComponent<DeliveryPickupStation>(); station.orders = orders; station.stationName = "BÀN GIAO HÀNG TẬN NƠI";
            var box = go.AddComponent<BoxCollider>(); box.center = new Vector3(0, .45f, 0); box.size = new Vector3(1, .9f, .6f);
            var wood = new Color(.45f, .3f, .18f);
            HomeDelivery.Block(PrimitiveType.Cube, go.transform, new Vector3(0, .85f, 0), new Vector3(1, .08f, .6f), wood);
            foreach (var x in new[] { -.42f, .42f }) foreach (var z in new[] { -.22f, .22f })
                HomeDelivery.Block(PrimitiveType.Cube, go.transform, new Vector3(x, .42f, z), new Vector3(.06f, .84f, .06f), wood);
            HomeDelivery.Block(PrimitiveType.Cube, go.transform, new Vector3(0, 1.55f, .26f), new Vector3(1, .4f, .04f), new Color(.95f, .55f, .1f));
            HomeDelivery.Block(PrimitiveType.Cube, go.transform, new Vector3(0, 1.2f, .26f), new Vector3(.05f, .7f, .05f), wood);
            HomeDelivery.Label(go.transform, new Vector3(0, 1.55f, .3f), "GIAO HÀNG", font, 2.4f, Color.white).transform.localRotation = Quaternion.Euler(0, 180, 0);
            station.bag = HomeDelivery.Block(PrimitiveType.Cube, go.transform, new Vector3(0, 1.06f, -.05f), new Vector3(.32f, .34f, .2f), new Color(.72f, .52f, .3f));
            station.beam = HomeDelivery.Beam(go.transform, new Color(1, .6f, .1f), 6);
            station.Refresh();
            return station;
        }

        public void Refresh()
        {
            bool ready = orders && orders.State == HomeDeliveryState.ReadyForPickup;
            if (bag) bag.SetActive(ready);
            if (beam) beam.SetActive(ready);
        }

        public override bool CanInteractFrom(Vector3 position) => Vector3.Distance(position, transform.position) < 3;
        public override string Prompt => !orders ? "" :
            orders.State == HomeDeliveryState.ReadyForPickup ? $"[E] Lấy túi {orders.MealName} giao tới {orders.PlaceName}" + (orders.Courier ? $" · {orders.Courier.displayName} đang tới lấy" : " · hoặc phân nhân viên Giao hàng tận nơi") :
            orders.State == HomeDeliveryState.Carrying ? (orders.Courier ? $"{orders.Courier.displayName} đang giao tới {orders.PlaceName}" : $"Đang mang túi tới {orders.PlaceName}") :
            "Chưa có đơn giao tận nơi. Đơn tới khi quán đang mở.";
        public override void Interact() { if (orders) orders.PickUp(); }
    }

    // Điểm giao trên vỉa hè: cột biển, túi nổi xoay và cột sáng cao.
    public sealed class DeliveryDropStation : KitchenStation
    {
        HomeDelivery orders; Transform spinner;

        public static DeliveryDropStation Create(HomeDelivery orders, TMP_FontAsset font)
        {
            var go = new GameObject("Điểm giao hàng tận nơi");
            var station = go.AddComponent<DeliveryDropStation>(); station.orders = orders; station.stationName = "ĐIỂM GIAO HÀNG";
            var capsule = go.AddComponent<CapsuleCollider>(); capsule.center = new Vector3(0, 1, 0); capsule.height = 2; capsule.radius = .35f;
            var orange = new Color(1, .55f, .1f);
            HomeDelivery.Block(PrimitiveType.Cylinder, go.transform, new Vector3(0, .7f, 0), new Vector3(.1f, .7f, .1f), new Color(.2f, .2f, .22f));
            HomeDelivery.Block(PrimitiveType.Cylinder, go.transform, new Vector3(0, .03f, 0), new Vector3(1.6f, .03f, 1.6f), orange);
            station.spinner = new GameObject("Túi nổi").transform; station.spinner.SetParent(go.transform, false); station.spinner.localPosition = new Vector3(0, 1.9f, 0);
            HomeDelivery.Block(PrimitiveType.Cube, station.spinner, Vector3.zero, new Vector3(.45f, .5f, .3f), new Color(.72f, .52f, .3f));
            HomeDelivery.Label(station.spinner, new Vector3(0, .55f, 0), "GIAO", font, 3, orange);
            HomeDelivery.Beam(go.transform, orange, 14);
            go.SetActive(false);
            return station;
        }

        public void Show(Vector3 position) { transform.position = position; gameObject.SetActive(true); }
        public void Hide() { gameObject.SetActive(false); }

        void Update()
        {
            spinner.localRotation = Quaternion.Euler(0, Time.time * 90, 0);
            spinner.localPosition = new Vector3(0, 1.9f + Mathf.Sin(Time.time * 2) * .12f, 0);
            // Chữ luôn quay về phía camera đang dùng.
            var cam = Camera.main; if (cam) spinner.GetChild(1).rotation = Quaternion.LookRotation(spinner.position - cam.transform.position);
        }

        public override bool CanInteractFrom(Vector3 position) => Vector3.Distance(position, transform.position) < 3.2f;
        public override string Prompt => !orders || orders.State != HomeDeliveryState.Carrying ? "" :
            orders.Courier ? $"{orders.Courier.displayName} đang mang túi tới đây" : $"[E] Giao {orders.MealName} cho khách tại {orders.PlaceName}";
        public override void Interact() { if (orders && !orders.Courier) orders.Deliver(); }
    }
}
