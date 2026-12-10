using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;

namespace FastFoodPrototype
{
    // Bản đồ khu phố Quận 1.
    //  - Phím M (GameAction.Map) bật / tắt bản đồ lớn nhìn từ trên xuống: người chơi (mũi tên theo hướng nhìn), quán, điểm giao.
    //  - Minimap góc dưới bên trái luôn hiện khi chơi, kèm thông tin đơn giao.
    //  - Khi có đơn giao tận nơi (HomeDelivery): mũi tên trên màn hình chỉ tới nơi cần tới kèm khoảng cách,
    //    đường đi theo lưới đường phố (TownRoute) vẽ trên bản đồ, minimap và trên mặt đường.
    // Ảnh nền bản đồ được chụp bằng một camera trực giao đặt trên khu phố, chụp lại mỗi lần mở bản đồ.
    [DefaultExecutionOrder(1100)]
    public sealed class CityMapUI : MonoBehaviour
    {
        public static CityMapUI Current { get; private set; }
        public float minimapMeters = 90, routeRefreshSeconds = .2f;
        public bool IsOpen => mapPanel && mapPanel.activeSelf;

        static readonly Color Orange = new Color(1, .58f, .12f), ShopBlue = new Color(.25f, .6f, 1), PlayerColor = new Color(.25f, 1, .5f);
        static readonly Color RouteColor = new Color(1, .72f, .15f, .95f), PanelColor = new Color(.05f, .07f, .1f, .88f);
        static readonly (string group, string label)[] Landmarks =
        {
            ("Chợ Bến Thành", "Chợ Bến Thành"), ("Hàng rong - Casino - Sân tennis", "Casino · Tennis"),
            ("Bitexco - Nhà thờ Đức Bà", "Bitexco\n\n\n\nNhà thờ Đức Bà"), ("Công viên cây xanh", "Công viên"),
            ("Dinh Độc Lập", "Dinh Độc Lập"), ("Khu phố cửa hàng quần áo - đồ ăn", "Dãy cửa hàng"), ("Chung cư", "Chung cư"),
        };
        // Lòng quán (để chỉ đường ra cửa trước khi ra phố).
        static readonly Rect ShopInside = new Rect(-16, 1, 30, 35);

        ShopDay day; Transform player; IUHThirdPerson third;
        Rect world; Vector3 shopPoint, shopDoor;
        Camera mapCamera; RenderTexture mapTexture;
        TMP_FontAsset font; Sprite disc, triangle;
        RectTransform canvasRect, mapArea, mapRoute, mapPlayer, mapShop, mapTarget, mapWaypoint, miniArea, miniRoute, miniPlayer, miniShop, miniTarget, waypoint, waypointArrow;
        RawImage mapImage, miniImage;
        GameObject mapPanel, miniPanel;
        TMP_Text mapInfo, miniInfo, waypointText, mapTargetLabel;
        readonly List<Image> mapSegments = new List<Image>(), miniSegments = new List<Image>();
        List<Vector3> route = new List<Vector3>();
        float routeLength, nextRouteAt;
        bool hasUserWaypoint;
        Vector3 userWaypoint;
        FPSController fps;
        bool previousControl;
        CursorLockMode previousLock;
        bool previousCursorVisible;
        LineRenderer groundLine;

        void Awake() { Current = this; day = GetComponent<ShopDay>(); }
        void OnDestroy()
        {
            if (Current == this) Current = null;
            if (mapTexture) { mapTexture.Release(); Destroy(mapTexture); }
        }

        void Start()
        {
            if (!day) day = ShopDay.Current;
            var controller = FindFirstObjectByType<FPSController>(); fps = controller; player = controller ? controller.transform : null;
            third = player ? player.GetComponent<IUHThirdPerson>() : null;
            float[] X = TownGrid.RoadX, Z = TownGrid.RoadZ;
            world = Rect.MinMaxRect(X.Min() - 14, Z.Min() - 14, X.Max() + 14, Z.Max() + 14);
            var counter = FindFirstObjectByType<OrderCounterStation>();
            shopPoint = counter ? counter.transform.position : Vector3.zero;
            shopDoor = day && day.customers ? day.customers.entrance + Vector3.back * 2.5f : new Vector3(-2.7f, 0, -2.8f);
            font = day && day.tasks ? day.tasks.font : TMP_Settings.defaultFontAsset;
            disc = MakeSprite(true); triangle = MakeSprite(false);
            BuildUI(); BuildGroundLine();
            RenderMap();
        }

        bool Blocked =>
            ControlsMenu.BlocksGameplay || StaffTaskUI.IsModal || NpcChatUI.IsOpen || IngredientStockUI.IsOpen || PlayerInventory.IsOpen || BuildMenuUI.IsOpenNow ||
            day && (day.computer && day.computer.IsVisible || day.hud && day.hud.modes && day.hud.modes.IsBuildMode);

        void Update()
        {
            if (!player || !mapPanel) return;
            bool blocked = Blocked;
            if (!blocked && GameBindings.Pressed(GameAction.Map)) SetOpen(!IsOpen);
            else if (IsOpen && (blocked || GameBindings.Pressed(GameAction.Cancel))) SetOpen(false);

            if (IsOpen && Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame &&
                RectTransformUtility.RectangleContainsScreenPoint(mapArea, Mouse.current.position.ReadValue(), null) &&
                RectTransformUtility.ScreenPointToLocalPointInRectangle(mapArea, Mouse.current.position.ReadValue(), null, out var local))
            {
                var rect = mapArea.rect;
                userWaypoint = new Vector3(world.xMin + (local.x - rect.xMin) / rect.width * world.width, 0,
                    world.yMin + (local.y - rect.yMin) / rect.height * world.height);
                hasUserWaypoint = true;
            }

            var orders = HomeDelivery.Current;
            bool active = orders && orders.HasOrder;
            bool guided = hasUserWaypoint || active;
            Vector3 destination = hasUserWaypoint ? userWaypoint : active ? orders.Target : Vector3.zero;
            if (guided && Time.time >= nextRouteAt)
            {
                nextRouteAt = Time.time + routeRefreshSeconds;
                route = FindRoute(player.position, destination); routeLength = TownRoute.Length(route);
            }
            if (!guided) { route.Clear(); routeLength = 0; }

            miniPanel.SetActive(!blocked && !IsOpen);
            UpdateGroundLine(guided && !blocked && !hasUserWaypoint);
            UpdateWaypoint(guided && !blocked && !IsOpen);
            if (miniPanel.activeSelf) UpdateMinimap();
            if (IsOpen) UpdateBigMap();
        }

        public void SetOpen(bool open)
        {
            if (open == IsOpen) return;
            if (open)
            {
                RenderMap();
                previousLock = Cursor.lockState; previousCursorVisible = Cursor.visible;
                if (fps) { previousControl = fps.CanControl; fps.CanControl = false; }
                Cursor.lockState = CursorLockMode.None; Cursor.visible = true;
            }
            else
            {
                if (fps) fps.CanControl = previousControl;
                Cursor.lockState = previousLock; Cursor.visible = previousCursorVisible;
            }
            mapPanel.SetActive(open);
        }

        // ---------- Đường đi ----------

        List<Vector3> FindRoute(Vector3 from, Vector3 to)
        {
            // Đang ở trong quán: đi ra cửa trước, rồi mới theo đường phố.
            bool inside = ShopInside.Contains(new Vector2(from.x, from.z)), targetInside = ShopInside.Contains(new Vector2(to.x, to.z));
            if (!inside || targetInside) return TownRoute.Find(from, to);
            var rest = TownRoute.Find(shopDoor, to);
            rest.Insert(0, new Vector3(from.x, 0, from.z));
            return rest;
        }

        void BuildGroundLine()
        {
            var go = new GameObject("Đường chỉ dẫn giao hàng"); go.layer = 2;
            go.transform.SetParent(transform, false); go.transform.rotation = Quaternion.Euler(90, 0, 0);
            groundLine = go.AddComponent<LineRenderer>();
            groundLine.useWorldSpace = true; groundLine.alignment = LineAlignment.TransformZ;
            groundLine.widthMultiplier = .45f; groundLine.numCornerVertices = 3; groundLine.numCapVertices = 2;
            groundLine.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; groundLine.receiveShadows = false;
            var shader = Shader.Find("Sprites/Default");
            if (shader) groundLine.sharedMaterial = new Material(shader);
            groundLine.startColor = groundLine.endColor = RouteColor;
            groundLine.enabled = false;
        }

        void UpdateGroundLine(bool show)
        {
            groundLine.enabled = show && route.Count > 1;
            if (!groundLine.enabled) return;
            // Bắt đầu cách chân người chơi 1,5 m để đường không che tầm nhìn ngay dưới chân.
            var points = new List<Vector3>(route);
            var first = points[0]; var toNext = points[1] - first;
            if (toNext.magnitude > 2) points[0] = first + toNext.normalized * 1.5f; else if (points.Count > 2) points.RemoveAt(0);
            groundLine.positionCount = points.Count;
            for (int i = 0; i < points.Count; i++) groundLine.SetPosition(i, new Vector3(points[i].x, .22f, points[i].z));
        }

        // ---------- Chụp ảnh nền bản đồ ----------

        public void RenderMap()
        {
            if (world.width <= 0) return;
            if (!mapCamera)
            {
                var go = new GameObject("Camera bản đồ"); go.transform.SetParent(transform, false);
                mapCamera = go.AddComponent<Camera>(); mapCamera.enabled = false;
                mapCamera.orthographic = true; mapCamera.clearFlags = CameraClearFlags.SolidColor; mapCamera.backgroundColor = new Color(.35f, .37f, .34f);
                // Bỏ layer Ignore Raycast (cột sáng, đường chỉ dẫn, khách trong quán) và UI.
                mapCamera.cullingMask = ~((1 << 2) | (1 << 5));
                go.transform.rotation = Quaternion.Euler(90, 0, 0);
            }
            if (!mapTexture)
            {
                int width = 1024, height = Mathf.RoundToInt(width * world.height / world.width);
                mapTexture = new RenderTexture(width, height, 24) { name = "Bản đồ Quận 1", wrapMode = TextureWrapMode.Clamp };
                mapImage.texture = miniImage.texture = mapTexture;
            }
            // Camera đặt thấp hơn lớp mây (y ~ 70) nhưng cao hơn toà nhà cao nhất (Bitexco 55 m).
            mapCamera.transform.position = new Vector3(world.center.x, 66, world.center.y);
            mapCamera.orthographicSize = world.height / 2; mapCamera.aspect = world.width / world.height;
            mapCamera.nearClipPlane = .5f; mapCamera.farClipPlane = 80; mapCamera.targetTexture = mapTexture;

            // Ban đêm vẫn chụp như ban ngày để bản đồ dễ nhìn.
            var sun = day ? day.sun : null; Quaternion sunRotation = default; float sunIntensity = 0, ambient = RenderSettings.ambientIntensity; Color sunColor = default;
            if (sun) { sunRotation = sun.transform.rotation; sunIntensity = sun.intensity; sunColor = sun.color; sun.transform.rotation = Quaternion.Euler(70, -30, 0); sun.intensity = 1.2f; sun.color = Color.white; }
            RenderSettings.ambientIntensity = 1;
            mapCamera.Render();
            if (sun) { sun.transform.rotation = sunRotation; sun.intensity = sunIntensity; sun.color = sunColor; }
            RenderSettings.ambientIntensity = ambient;
        }

        // ---------- Giao diện ----------

        Camera ViewCamera => third && third.followCamera && third.followCamera.gameObject.activeInHierarchy ? third.followCamera
            : day && day.hud && day.hud.modes && day.hud.modes.fpsCamera && day.hud.modes.fpsCamera.gameObject.activeInHierarchy ? day.hud.modes.fpsCamera : Camera.main;

        float Heading
        {
            get
            {
                var cam = ViewCamera; var forward = cam ? cam.transform.forward : player.forward; forward.y = 0;
                if (forward.sqrMagnitude < .001f) forward = player.forward;
                return Mathf.Atan2(forward.x, forward.z) * Mathf.Rad2Deg;
            }
        }

        string TargetLabel(HomeDelivery orders) => orders.State == HomeDeliveryState.Carrying ? (orders.Courier ? orders.Courier.displayName + " giao: " : "") + orders.PlaceName : "Bàn giao hàng";

        string Distance => routeLength >= 1000 ? $"{routeLength / 1000:0.0} km" : $"{Mathf.CeilToInt(routeLength)} m";

        string OrderSummary(HomeDelivery orders, bool full)
        {
            string key = GameBindings.Label(GameAction.Map);
            if (!orders || !orders.HasOrder)
                return "Chưa có đơn giao tận nơi" + (full ? "\nĐơn mới tới khi quán đang mở." : $"\n<color=#9aa>{key} · Bản đồ</color>");
            float left = orders.SecondsLeft;
            string time = left >= 0 ? $"{(int)left / 60}:{(int)left % 60:00}" : "trễ giờ";
            if (orders.State == HomeDeliveryState.ReadyForPickup)
                return $"<color=#ffb030>ĐƠN GIAO</color> {orders.MealName}\nLấy túi ở bàn GIAO HÀNG · {Distance}\nGiao tới {orders.PlaceName} · {time}" + (full ? "" : $"\n<color=#9aa>{key} · Bản đồ</color>");
            return $"<color=#ffb030>GIAO TỚI</color> {orders.PlaceName}\nCòn {Distance} · {time}\n{orders.MealName}" + (full ? "" : $"\n<color=#9aa>{key} · Bản đồ</color>");
        }

        void UpdateMinimap()
        {
            var center = player.position; float size = miniArea.rect.width, half = size / 2;
            miniImage.uvRect = new Rect((center.x - minimapMeters / 2 - world.xMin) / world.width, (center.z - minimapMeters / 2 - world.yMin) / world.height,
                minimapMeters / world.width, minimapMeters / world.height);
            Vector2 Mini(Vector3 p) => new Vector2(p.x - center.x, p.z - center.z) / minimapMeters * size;
            miniPlayer.localRotation = Quaternion.Euler(0, 0, -Heading);
            miniShop.anchoredPosition = ClampToBox(Mini(shopPoint), half - 8);
            var orders = HomeDelivery.Current; bool active = orders && orders.HasOrder;
            miniTarget.gameObject.SetActive(active);
            if (active) miniTarget.anchoredPosition = ClampToBox(Mini(orders.Target), half - 9);
            DrawRoute(miniRoute, miniSegments, (hasUserWaypoint || active) ? route.Select(Mini).ToList() : null, 4);
            miniInfo.text = OrderSummary(orders, false);
        }

        void UpdateBigMap()
        {
            float w = mapArea.rect.width, h = mapArea.rect.height;
            Vector2 Map(Vector3 p) => new Vector2(((p.x - world.xMin) / world.width - .5f) * w, ((p.z - world.yMin) / world.height - .5f) * h);
            mapPlayer.anchoredPosition = Map(player.position); mapPlayer.localRotation = Quaternion.Euler(0, 0, -Heading);
            mapShop.anchoredPosition = Map(shopPoint);
            var orders = HomeDelivery.Current; bool active = orders && orders.HasOrder;
            mapTarget.gameObject.SetActive(active);
            if (active) { mapTarget.anchoredPosition = Map(orders.Target); mapTargetLabel.text = TargetLabel(orders); }
            mapWaypoint.gameObject.SetActive(hasUserWaypoint);
            if (hasUserWaypoint) mapWaypoint.anchoredPosition = Map(userWaypoint);
            DrawRoute(mapRoute, mapSegments, (hasUserWaypoint || active) ? route.Select(Map).ToList() : null, 5);
            mapInfo.text = "<size=26><b>BẢN ĐỒ QUẬN 1</b></size>\n\n" + OrderSummary(orders, true) +
                "\n\n<color=#55ff80>▲</color> Bạn (hướng nhìn)\n<color=#4099ff>●</color> Quán của bạn\n<color=#ff9420>●</color> Nơi cần tới\n<color=#ffb830>—</color> Đường đi gợi ý (bám theo phố)" +
                $"\n\nĐơn giao tận nơi đã hoàn thành:{(orders ? orders.Completed : 0)}"+
                (hasUserWaypoint ? "\n\n<color=#e6a0df>● Điểm đường đi tùy chọn</color>" : "\n\nNhấp lên bản đồ để đặt điểm đường đi")+
                $"\n\n<color=#9aa>{GameBindings.Label(GameAction.Map)} hoặc {GameBindings.Label(GameAction.Cancel)} để đóng</color>";
        }

        void UpdateWaypoint(bool show)
        {
            var cam = ViewCamera; var orders = HomeDelivery.Current;
            waypoint.gameObject.SetActive(show && cam);
            if (!waypoint.gameObject.activeSelf) return;
            var target = hasUserWaypoint ? userWaypoint : orders.Target;
            var screen = cam.WorldToScreenPoint(target + Vector3.up * 2.2f);
            var middle = new Vector2(Screen.width, Screen.height) / 2; var dir = (Vector2)screen - middle;
            bool behind = screen.z < 0;
            // Đích ở sau lưng: đặt mũi tên ở mép dưới màn hình, lệch về phía đích.
            if (behind) { dir = -dir; dir.y = -Mathf.Max(Mathf.Abs(dir.y), middle.y); }
            float margin = Mathf.Min(Screen.width, Screen.height) * .09f;
            bool outside = behind || Mathf.Abs(dir.x) > middle.x - margin || Mathf.Abs(dir.y) > middle.y - margin;
            if (outside)
            {
                if (dir.sqrMagnitude < 1) dir = Vector2.down;
                float k = Mathf.Min((middle.x - margin) / Mathf.Max(Mathf.Abs(dir.x), .01f), (middle.y - margin) / Mathf.Max(Mathf.Abs(dir.y), .01f));
                screen = middle + dir * k;
            }
            RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, screen, null, out var local);
            waypoint.anchoredPosition = local;
            waypointArrow.gameObject.SetActive(outside);
            if (outside) waypointArrow.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg - 90);
            waypointText.text = $"{(hasUserWaypoint ? "Điểm đã chọn" : TargetLabel(orders))}\n<b>{Distance}</b>";
        }

        static Vector2 ClampToBox(Vector2 p, float half)
        {
            float k = Mathf.Max(Mathf.Abs(p.x), Mathf.Abs(p.y)) / half;
            return k > 1 ? p / k : p;
        }

        void DrawRoute(RectTransform layer, List<Image> pool, List<Vector2> points, float thickness)
        {
            int used = 0;
            if (points != null)
                for (int i = 1; i < points.Count; i++)
                {
                    var a = points[i - 1]; var b = points[i]; var d = b - a; if (d.sqrMagnitude < .01f) continue;
                    if (used == pool.Count) { var seg = MakeRect("Đoạn đường", layer, Vector2.one * .5f, Vector2.zero).gameObject.AddComponent<Image>(); seg.color = RouteColor; seg.raycastTarget = false; seg.rectTransform.pivot = new Vector2(0, .5f); pool.Add(seg); }
                    var r = pool[used++].rectTransform; r.gameObject.SetActive(true);
                    r.anchoredPosition = a; r.sizeDelta = new Vector2(d.magnitude + thickness / 2, thickness);
                    r.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);
                }
            for (int i = used; i < pool.Count; i++) pool[i].gameObject.SetActive(false);
        }

        void BuildUI()
        {
            var root = new GameObject("Bản đồ khu phố", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            root.transform.SetParent(transform, false);
            var canvas = root.GetComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 30;
            var scaler = root.GetComponent<CanvasScaler>(); scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; scaler.referenceResolution = new Vector2(1600, 900); scaler.matchWidthOrHeight = .5f;
            canvasRect = root.GetComponent<RectTransform>();

            // Mũi tên / điểm đánh dấu trên màn hình (vẽ dưới cùng để minimap che được).
            waypoint = MakeRect("Chỉ hướng tới điểm giao", canvasRect, Vector2.one * .5f, new Vector2(40, 40));
            Icon(waypoint, disc, Orange, 26).name = "Điểm";
            waypointArrow = Icon(waypoint, triangle, Orange, 30); waypointArrow.name = "Mũi tên"; waypointArrow.pivot = new Vector2(.5f, -.35f); waypointArrow.anchoredPosition = Vector2.zero;
            waypointText = Text(MakeRect("Khoảng cách", waypoint, Vector2.one * .5f, new Vector2(220, 60)), "", 18, TextAlignmentOptions.Top);
            waypointText.rectTransform.anchoredPosition = new Vector2(0, -50); waypointText.outlineWidth = .25f; waypointText.outlineColor = Color.black;
            waypoint.gameObject.SetActive(false);

            // Minimap góc dưới bên trái (góc trên bên trái là nút CÀI ĐẶT).
            var mini = MakeRect("Minimap", canvasRect, Vector2.zero, new Vector2(236, 330)); mini.pivot = Vector2.zero; mini.anchoredPosition = new Vector2(16, 16);
            mini.gameObject.AddComponent<Image>().color = PanelColor; miniPanel = mini.gameObject;
            miniArea = MakeRect("Khung", mini, new Vector2(.5f, 1), new Vector2(224, 224)); miniArea.pivot = new Vector2(.5f, 1); miniArea.anchoredPosition = new Vector2(0, -6);
            miniArea.gameObject.AddComponent<RectMask2D>();
            miniImage = Stretch("Ảnh", miniArea).gameObject.AddComponent<RawImage>(); miniImage.raycastTarget = false;
            miniRoute = Stretch("Đường đi", miniArea);
            miniShop = Icon(miniArea, disc, ShopBlue, 14);
            miniTarget = Icon(miniArea, disc, Orange, 16);
            miniPlayer = Icon(miniArea, triangle, PlayerColor, 18);
            var north = Text(MakeRect("Bắc", miniArea, new Vector2(.5f, 1), new Vector2(30, 22)), "B", 16, TextAlignmentOptions.Center); north.rectTransform.anchoredPosition = new Vector2(0, -12); north.outlineWidth = .3f; north.outlineColor = Color.black;
            var info = MakeRect("Thông tin", mini, new Vector2(.5f, 0), new Vector2(220, 96)); info.pivot = new Vector2(.5f, 0); info.anchoredPosition = new Vector2(0, 6);
            miniInfo = Text(info, "", 14, TextAlignmentOptions.TopLeft);

            // Bản đồ lớn.
            var panel = Stretch("Bản đồ lớn", canvasRect); panel.gameObject.AddComponent<Image>().color = new Color(0, 0, 0, .8f); mapPanel = panel.gameObject;
            // Khung bản đồ và bảng chú thích đặt cạnh nhau, cả cụm nằm giữa màn hình.
            float height = 770, width = height * world.width / world.height, sideWidth = 310, gap = 16, total = width + 12 + gap + sideWidth;
            var frame = MakeRect("Khung bản đồ", panel, Vector2.one * .5f, new Vector2(width + 12, height + 12)); frame.anchoredPosition = new Vector2(-total / 2 + (width + 12) / 2, 0);
            frame.gameObject.AddComponent<Image>().color = new Color(.92f, .82f, .55f);
            mapArea = MakeRect("Bản đồ", frame, Vector2.one * .5f, new Vector2(width, height));
            mapImage = Stretch("Ảnh", mapArea).gameObject.AddComponent<RawImage>(); mapImage.raycastTarget = false;
            foreach (var (group, label) in Landmarks) LandmarkLabel(group, label, width, height);
            mapRoute = Stretch("Đường đi", mapArea);
            mapShop = Icon(mapArea, disc, ShopBlue, 22);
            var shopLabel = Text(MakeRect("Chữ", mapShop, Vector2.one * .5f, new Vector2(160, 30)), "QUÁN CỦA BẠN", 15, TextAlignmentOptions.Center); shopLabel.rectTransform.anchoredPosition = new Vector2(0, 22); Outline(shopLabel);
            mapTarget = Icon(mapArea, disc, Orange, 24);
            mapTargetLabel = Text(MakeRect("Chữ", mapTarget, Vector2.one * .5f, new Vector2(240, 30)), "", 16, TextAlignmentOptions.Center); mapTargetLabel.rectTransform.anchoredPosition = new Vector2(0, -24); Outline(mapTargetLabel);
            mapPlayer = Icon(mapArea, triangle, PlayerColor, 26);
            mapWaypoint = Icon(mapArea, disc, new Color(.95f, .2f, .85f), 20);
            var side = MakeRect("Chú thích", panel, Vector2.one * .5f, new Vector2(sideWidth, height)); side.anchoredPosition = new Vector2(total / 2 - sideWidth / 2, 0);
            side.gameObject.AddComponent<Image>().color = new Color(.05f, .07f, .1f, 1);
            var sideText = MakeRect("Chữ", side, Vector2.one * .5f, new Vector2(sideWidth - 30, height - 40));
            mapInfo = Text(sideText, "", 18, TextAlignmentOptions.TopLeft);
            mapPanel.SetActive(false);
        }

        void LandmarkLabel(string group, string label, float width, float height)
        {
            var layout = FindFirstObjectByType<TownLayout>(); var node = layout ? layout.transform.Find(group) : null; if (!node) return;
            var renderers = node.GetComponentsInChildren<Renderer>(); if (renderers.Length == 0) return;
            var bounds = renderers[0].bounds; foreach (var r in renderers) bounds.Encapsulate(r.bounds);
            var text = Text(MakeRect(label, mapArea, Vector2.one * .5f, new Vector2(180, 120)), label, 15, TextAlignmentOptions.Center);
            text.rectTransform.anchoredPosition = new Vector2(((bounds.center.x - world.xMin) / world.width - .5f) * width, ((bounds.center.z - world.yMin) / world.height - .5f) * height);
            text.color = new Color(1, 1, 1, .9f); Outline(text);
        }

        static void Outline(TMP_Text text) { text.outlineWidth = .3f; text.outlineColor = Color.black; }

        static RectTransform MakeRect(string name, Transform parent, Vector2 anchor, Vector2 size)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>(); rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = anchor; rect.pivot = new Vector2(.5f, .5f); rect.sizeDelta = size; rect.anchoredPosition = Vector2.zero;
            return rect;
        }

        static RectTransform Stretch(string name, Transform parent)
        {
            var rect = MakeRect(name, parent, Vector2.zero, Vector2.zero); rect.anchorMax = Vector2.one; rect.offsetMin = rect.offsetMax = Vector2.zero;
            return rect;
        }

        static RectTransform Icon(Transform parent, Sprite sprite, Color color, float size)
        {
            var rect = MakeRect("Biểu tượng", parent, Vector2.one * .5f, Vector2.one * size);
            var image = rect.gameObject.AddComponent<Image>(); image.sprite = sprite; image.color = color; image.raycastTarget = false;
            return rect;
        }

        TMP_Text Text(RectTransform rect, string value, float size, TextAlignmentOptions align)
        {
            var text = rect.gameObject.AddComponent<TextMeshProUGUI>(); if (font) text.font = font;
            text.text = value; text.fontSize = size; text.color = Color.white; text.alignment = align; text.raycastTarget = false;
            text.textWrappingMode = TextWrappingModes.Normal;
            return text;
        }

        // Hình tròn có viền tối (điểm đánh dấu) hoặc mũi tên tam giác hướng lên, vẽ bằng code để không cần file ảnh.
        static Sprite MakeSprite(bool circle)
        {
            const int n = 64; var texture = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var pixels = new Color[n * n];
            for (int y = 0; y < n; y++) for (int x = 0; x < n; x++)
            {
                float u = (x + .5f) / n * 2 - 1, v = (y + .5f) / n * 2 - 1, inside, edge;
                if (circle) { float r = Mathf.Sqrt(u * u + v * v); inside = 1 - Mathf.Clamp01((r - .92f) * 20); edge = r > .7f ? 1 : 0; }
                else
                {
                    // Tam giác đỉnh (0, 1), đáy từ (-.8, -.9) tới (.8, -.9), có khía ở đáy cho giống mũi tên.
                    float half = (1 - v) / 1.9f * .8f, notch = .35f * (1 - Mathf.Abs(u) / .8f);
                    bool hit = v <= 1 && v >= -.9f + notch && Mathf.Abs(u) <= half;
                    inside = hit ? 1 : 0; edge = hit && (Mathf.Abs(u) > half - .14f || v < -.9f + notch + .14f) ? 1 : 0;
                }
                var c = Color.Lerp(Color.white, new Color(.08f, .08f, .08f), edge); c.a = inside;
                pixels[y * n + x] = c;
            }
            texture.SetPixels(pixels); texture.Apply();
            return Sprite.Create(texture, new UnityEngine.Rect(0, 0, n, n), new Vector2(.5f, .5f));
        }
    }
}
