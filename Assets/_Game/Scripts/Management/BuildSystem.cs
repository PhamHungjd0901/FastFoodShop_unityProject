using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;
namespace FastFoodPrototype
{
    [Serializable] public sealed class BuildPieceState { public string material, shape; public Vector3 position; public float yaw; }
    [Serializable] public sealed class BuildSave { public string[] plots, stockIds; public int[] stockUnits; public BuildPieceState[] pieces; }
    public sealed class BuiltPiece : MonoBehaviour { public string material, shape; public float yaw; }

    // Xây nhà bằng vật liệu người chơi tự chọn: mua vật liệu, Shift + Tab chọn vật liệu để cầm, chuột trái lắp cấu kiện, chuột phải gỡ.
    [DefaultExecutionOrder(100)]
    public sealed class BuildSystem : MonoBehaviour
    {
        public static BuildSystem Current { get; private set; }
        public ShopDay day;
        public BuildCatalog catalog;
        public BuildMenuUI menu;
        public float reach = 6, grid = .25f, maxHeight = 3.6f;
        public int shapeIndex;
        public float yaw;
        public BuildCatalog.BuildMaterial HeldMaterial { get; private set; }
        public bool IsHolding => HeldMaterial != null;
        public BuildCatalog.BuildShape Shape => catalog.shapes[Mathf.Clamp(shapeIndex, 0, catalog.shapes.Length - 1)];
        public bool CandidateValid { get; private set; }
        public string Reason { get; private set; } = "";
        readonly Dictionary<string, int> stock = new Dictionary<string, int>();
        readonly HashSet<string> unlocked = new HashSet<string>();
        readonly Dictionary<string, Material> visuals = new Dictionary<string, Material>();
        readonly List<(BuildCatalog.BuildPlot plot, GameObject area, TMP_Text label)> markers = new List<(BuildCatalog.BuildPlot, GameObject, TMP_Text)>();
        Transform root; GameObject ghost, handVisual;
        Vector3 candidate; bool hasCandidate; string validatedKey;
        string message; float messageUntil;
        float Floor => day.placement.floorHeight;
        public int Units(string id) => stock.TryGetValue(id, out var n) ? n : 0;
        public bool IsUnlocked(BuildCatalog.BuildPlot plot) => unlocked.Contains(plot.id);
        public int PieceCount => root ? root.childCount : 0;

        public static BuildSystem Ensure(ShopDay day)
        {
            if (Current || !day) return Current;
            var go = new GameObject("BUILD / Xây dựng nhà"); go.transform.SetParent(day.transform, false);
            var system = go.AddComponent<BuildSystem>(); system.day = day; system.Setup(); return system;
        }
        void Awake() { Current = this; }
        void OnDestroy() { if (Current == this) Current = null; foreach (var m in visuals.Values) if (m) Destroy(m); }
        void Setup()
        {
            catalog = Resources.Load<BuildCatalog>("BuildCatalog"); if (!catalog) catalog = BuildCatalog.CreateDefault();
            root = new GameObject("Cấu kiện đã xây").transform; root.SetParent(transform, false);
            var ui = new GameObject("Build menu"); ui.transform.SetParent(transform, false); menu = ui.AddComponent<BuildMenuUI>(); menu.Create(this);
            foreach (var plot in catalog.plots)
            {
                var area = GameObject.CreatePrimitive(PrimitiveType.Cube); area.name = "Mặt bằng / " + plot.title; Destroy(area.GetComponent<Collider>()); area.layer = 2; area.transform.SetParent(transform, false);
                area.transform.position = new Vector3((plot.min.x + plot.max.x) / 2, Floor + .03f, (plot.min.y + plot.max.y) / 2); area.transform.localScale = new Vector3(plot.max.x - plot.min.x, .02f, plot.max.y - plot.min.y);
                var label = new GameObject("Nhãn mặt bằng").AddComponent<TextMeshPro>(); label.transform.SetParent(area.transform.parent, false); label.transform.position = area.transform.position + Vector3.up * 2.2f;
                if (menu.font) label.font = menu.font; label.fontSize = 4; label.alignment = TextAlignmentOptions.Center; label.rectTransform.sizeDelta = new Vector2(8, 3); label.gameObject.layer = 2;
                markers.Add((plot, area, label));
            }
            UpdateMarkers();
        }

        void Update()
        {
            if (ControlsMenu.BlocksGameplay) return;
            var keys = Keyboard.current; var mouse = Mouse.current;
            if (keys == null || !day.ready || menu.IsOpen || BuildMenuUI.JustClosed) return;
            UpdateMarkers();
            var demolition = day.GetComponent<DemolitionTool>();
            if (StaffTaskUI.IsModal || day.sleeping || day.computer.IsVisible || demolition && demolition.IsActive) { HideGhost(); return; }
            bool locked = Cursor.lockState == CursorLockMode.Locked;
            if (locked && GameBindings.Pressed(GameAction.BuildMenu) && !day.placement.IsPlacing && !day.hud.modes.IsBuildMode) { HideGhost(); menu.Open(); return; }
            if (!IsHolding || !locked || day.hud.modes.IsBuildMode) { HideGhost(); return; }
            if (GameBindings.Pressed(GameAction.PickupReturn)) { StopHolding("Đã cất " + HeldMaterial.title + " vào túi vật liệu."); return; }
            if (GameBindings.Pressed(GameAction.RotateCW) && Shape.rotates) yaw = yaw == 0 ? 90 : 0;
            for (int i = 0; i < Mathf.Min(9, catalog.shapes.Length); i++) if (GameBindings.Pressed(GameAction.Shape1 + i)) SelectShape(i);
            float scroll = mouse != null ? mouse.scroll.ReadValue().y : 0;
            if (scroll > .01f) SelectShape((shapeIndex + catalog.shapes.Length - 1) % catalog.shapes.Length); else if (scroll < -.01f) SelectShape((shapeIndex + 1) % catalog.shapes.Length);
            RefreshCandidate();
            if (GameBindings.Pressed(GameAction.Primary)) TryPlace();
            else if (GameBindings.Pressed(GameAction.Secondary)) TryRemove();
        }
        void LateUpdate()
        {
            if (menu.IsOpen || !IsHolding || StaffTaskUI.IsModal || day.computer.IsVisible || day.hud.modes.IsBuildMode) return;
            var hud = day.hud; int have = Units(HeldMaterial.id);
            if (hud.heldText) hud.heldText.text = $"ĐANG CẦM: {HeldMaterial.title} · còn {have} {HeldMaterial.unit}  /  Q cất";
            hud.objectiveText.text = "XÂY DỰNG NHÀ\n1–" + catalog.shapes.Length + " hoặc lăn chuột: đổi cấu kiện · R xoay\nChuột trái lắp · Chuột phải gỡ và nhận lại vật liệu\nShift + Tab: đổi vật liệu, mua thêm, mở mặt bằng";
            string state = Time.unscaledTime < messageUntil ? message : !hasCandidate ? Reason : CandidateValid ? (have >= Shape.units ? "XANH · Chuột trái để lắp" : $"ĐỎ · Thiếu {HeldMaterial.title}: cần {Shape.units}, còn {have}") : "ĐỎ · " + Reason;
            hud.promptText.text = $"{Shape.title} bằng {HeldMaterial.title} · dùng {Shape.units} {HeldMaterial.unit}" + (Shape.rotates ? $" · hướng {yaw:0}°" : "") + "\n" + state;
        }

        public void SelectShape(int index) { shapeIndex = Mathf.Clamp(index, 0, catalog.shapes.Length - 1); if (!Shape.rotates) yaw = 0; validatedKey = null; }
        public bool Hold(BuildCatalog.BuildMaterial material)
        {
            if (material == null) return false;
            if (Units(material.id) <= 0) { Tell("Chưa có " + material.title + ". Mua vật liệu trước."); return false; }
            var previous = HeldMaterial; HeldMaterial = null;
            if (!day.burger.carry.HandsFree || day.placement.IsPlacing) { HeldMaterial = previous; Tell("Đặt đồ ăn / nguyên liệu đang cầm xuống trước khi cầm vật liệu xây."); return false; }
            HeldMaterial = material; validatedKey = null;
            if (handVisual) Destroy(handVisual);
            handVisual = GameObject.CreatePrimitive(PrimitiveType.Cube); handVisual.name = "Vật liệu đang cầm"; Destroy(handVisual.GetComponent<Collider>()); handVisual.layer = 2;
            handVisual.transform.SetParent(day.burger.carry.hand, false); handVisual.transform.localPosition = Vector3.zero; handVisual.transform.localRotation = Quaternion.identity; handVisual.transform.localScale = new Vector3(.22f, .12f, .14f);
            handVisual.GetComponent<Renderer>().sharedMaterial = Visual(material);
            Tell("Đang cầm " + material.title + ". Chuột trái để lắp " + Shape.title.ToLower() + ".");
            return true;
        }
        public void StopHolding(string note = null)
        {
            if (!IsHolding) return;
            HeldMaterial = null; if (handVisual) Destroy(handVisual); handVisual = null; HideGhost();
            if (note != null) day.hud.Notify(note);
        }

        public bool BuyMaterial(BuildCatalog.BuildMaterial material, out string result)
        {
            if (!day.shop.Spend(material.packPrice)) { result = $"Không đủ tiền mua {material.title}: cần ${material.packPrice}."; return false; }
            stock[material.id] = Units(material.id) + material.packUnits; day.buildPurchases += material.packPrice;
            result = $"Đã mua {material.packUnits} {material.unit} {material.title} · -${material.packPrice}. Vật liệu đã vào túi xây dựng."; return true;
        }
        public bool BuyPlot(BuildCatalog.BuildPlot plot, out string result)
        {
            if (IsUnlocked(plot)) { result = plot.title + " đã mở."; return false; }
            if (day.totalSales < plot.requiredSales) { result = $"Cần phục vụ thành công {plot.requiredSales} đơn để mở {plot.title} (hiện {day.totalSales})."; return false; }
            if (!day.shop.Spend(plot.price)) { result = $"Không đủ tiền mở {plot.title}: cần ${plot.price}."; return false; }
            unlocked.Add(plot.id); day.buildPurchases += plot.price; UpdateMarkers();
            result = $"Đã mở {plot.title} · -${plot.price}. Có thể xây và đặt thiết bị trong khu này."; return true;
        }

        // Khu xây được gồm vùng bố trí sẵn của quán và các phần mặt bằng đã mua.
        public bool InUnlockedPlot(Bounds box) => catalog.plots.Any(p => unlocked.Contains(p.id) && p.Contains(box));
        public bool InBuildArea(Bounds box, out BuildCatalog.BuildPlot locked)
        {
            locked = catalog.plots.FirstOrDefault(p => !unlocked.Contains(p.id) && p.Overlaps(box));
            if (locked != null) return false;
            return day.placement.zones.Any(z => z.Contains(box)) || InUnlockedPlot(box);
        }
        Vector3 Extents(BuildCatalog.BuildShape shape, float angle)
        {
            var s = shape.size / 2; return Mathf.Abs(Mathf.DeltaAngle(angle, 90)) < 1 || Mathf.Abs(Mathf.DeltaAngle(angle, 270)) < 1 ? new Vector3(s.z, s.y, s.x) : s;
        }
        BuildCatalog.BuildShape ShapeOf(BuiltPiece piece) => catalog.shapes.FirstOrDefault(s => s.id == piece.shape);
        BuildCatalog.BuildMaterial MaterialOf(string id) => catalog.materials.FirstOrDefault(m => m.id == id);

        public void RefreshCandidate()
        {
            var camera = day.hud.interaction.fpsCamera.transform; var ray = new Ray(camera.position, camera.forward);
            Vector3 point, normal; BuiltPiece host = null;
            if (Physics.Raycast(ray, out var hit, reach, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) { point = hit.point; normal = hit.normal; host = hit.collider.GetComponentInParent<BuiltPiece>(); }
            else if (new Plane(Vector3.up, new Vector3(0, Floor, 0)).Raycast(ray, out float distance) && distance <= reach) { point = ray.GetPoint(distance); normal = Vector3.up; }
            else { hasCandidate = false; CandidateValid = false; Reason = $"Nhìn vào sàn, tường hoặc cấu kiện đã xây trong phạm vi {reach:0} m."; HideGhost(); return; }
            var ext = Extents(Shape, yaw);
            int axis = Mathf.Abs(normal.x) > Mathf.Abs(normal.y) ? (Mathf.Abs(normal.x) > Mathf.Abs(normal.z) ? 0 : 2) : (Mathf.Abs(normal.y) > Mathf.Abs(normal.z) ? 1 : 2);
            var hostExt = host ? Extents(ShapeOf(host) ?? Shape, host.yaw) : Vector3.zero; var c = Vector3.zero;
            for (int a = 0; a < 3; a++)
            {
                // Mặt được nhìn quyết định phía gắn; hai trục còn lại thẳng hàng với cấu kiện bên cạnh hoặc bám lưới 0,25 m tính từ mặt sàn.
                if (a == axis) c[a] = point[a] + Mathf.Sign(normal[a]) * ext[a];
                else if (host && Mathf.Abs(hostExt[a] - ext[a]) < .01f) c[a] = host.transform.position[a];
                else { float offset = a == 1 ? Floor : 0; c[a] = Mathf.Round((point[a] - ext[a] - offset) / grid) * grid + ext[a] + offset; }
            }
            if (c.y - ext.y < Floor) c.y = Floor + ext.y;
            candidate = c; hasCandidate = true;
            string key = $"{HeldMaterial.id}|{Shape.id}|{yaw}|{c:F3}|{day.shop.IsOpen}";
            if (key != validatedKey) { CandidateValid = Validate(Shape, c, yaw, out string why); Reason = why; validatedKey = key; }
            ShowGhost(c, ext, CandidateValid && Units(HeldMaterial.id) >= Shape.units);
        }
        public bool Validate(BuildCatalog.BuildShape shape, Vector3 center, float angle, out string reason)
        {
            if (day.shop.IsOpen) { reason = "Đóng quán (O) trước khi xây."; return false; }
            var ext = Extents(shape, angle); var box = new Bounds(center, ext * 2);
            if (box.max.y > Floor + maxHeight + .01f) { reason = $"Vượt chiều cao cho phép {maxHeight:0.#} m."; return false; }
            if (!InBuildArea(box, out var lockedPlot)) { reason = lockedPlot != null ? $"{lockedPlot.title} chưa mở · Shift + Tab để mua (${lockedPlot.price})." : "Ngoài khu được phép xây."; return false; }
            var half = Vector3.Max(ext - Vector3.one * .03f, Vector3.one * .01f);
            foreach (var collider in Physics.OverlapBox(center, half, Quaternion.identity, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            {
                if (collider.bounds.max.y <= Floor + .08f && box.min.y >= Floor - .01f) continue;
                reason = collider.GetComponentInParent<BuiltPiece>() ? "Trùng với cấu kiện đã xây." : collider is CharacterController ? "Vướng người chơi. Lùi ra khỏi vị trí lắp." : "Vướng tường, thiết bị hoặc đồ vật."; return false;
            }
            var around = box; around.Expand(new Vector3(.6f, 0, .6f));
            foreach (var agent in FindObjectsByType<NavMeshAgent>(FindObjectsSortMode.None))
            {
                var p = agent.transform.position;
                if (agent.isActiveAndEnabled && p.x > around.min.x && p.x < around.max.x && p.z > around.min.z && p.z < around.max.z && box.min.y < p.y + 1.8f) { reason = "Vướng nhân viên hoặc khách đang đứng."; return false; }
            }
            if (box.max.y > Floor + .3f && box.min.y < Floor + 1.9f)
            {
                if (day.placement.BlocksPassage(box)) { reason = "Chặn lối đi được giữ trống cho khách / nhân viên."; return false; }
                if (!PlacementRouteGuard.Allows(box)) { reason = "Chặn đường tới quầy, bếp, tủ hoặc kho."; return false; }
            }
            reason = "Có thể lắp"; return true;
        }
        public bool TryPlace()
        {
            if (!IsHolding) return false;
            if (!hasCandidate || !CandidateValid) { Tell("Chưa lắp được: " + Reason); return false; }
            int have = Units(HeldMaterial.id);
            if (have < Shape.units) { Tell($"Thiếu {HeldMaterial.title}: {Shape.title.ToLower()} cần {Shape.units} {HeldMaterial.unit}, còn {have}."); return false; }
            stock[HeldMaterial.id] = have - Shape.units; Create(HeldMaterial, Shape, candidate, yaw); Changed();
            if (Units(HeldMaterial.id) <= 0) StopHolding("Đã dùng hết " + HeldMaterial.title + ". Shift + Tab để mua thêm.");
            return true;
        }
        public bool TryRemove()
        {
            var camera = day.hud.interaction.fpsCamera.transform;
            if (!Physics.Raycast(camera.position, camera.forward, out var hit, reach, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) || !hit.collider.GetComponentInParent<BuiltPiece>()) { Tell("Nhìn vào cấu kiện đã xây để gỡ."); return false; }
            return Remove(hit.collider.GetComponentInParent<BuiltPiece>());
        }
        public bool Remove(BuiltPiece piece)
        {
            if (!piece) return false;
            if (day.shop.IsOpen) { Tell("Đóng quán (O) trước khi gỡ cấu kiện."); return false; }
            var bounds = PieceBounds(piece);
            foreach (Transform child in root)
            {
                var other = child.GetComponent<BuiltPiece>(); if (!other || other == piece) continue; var b = PieceBounds(other);
                if (b.min.y >= bounds.max.y - .02f && b.min.y <= bounds.max.y + .02f && b.min.x < bounds.max.x - .01f && b.max.x > bounds.min.x + .01f && b.min.z < bounds.max.z - .01f && b.max.z > bounds.min.z + .01f) { Tell("Gỡ cấu kiện phía trên trước."); return false; }
            }
            var shape = ShapeOf(piece); var material = MaterialOf(piece.material);
            if (shape != null && material != null) stock[material.id] = Units(material.id) + shape.units;
            piece.gameObject.SetActive(false); Destroy(piece.gameObject); Changed();
            Tell(shape != null && material != null ? $"Đã gỡ {shape.title.ToLower()} · nhận lại {shape.units} {material.unit} {material.title}." : "Đã gỡ cấu kiện."); return true;
        }
        Bounds PieceBounds(BuiltPiece piece) { var shape = ShapeOf(piece); return new Bounds(piece.transform.position, shape != null ? Extents(shape, piece.yaw) * 2 : Vector3.one); }
        GameObject Create(BuildCatalog.BuildMaterial material, BuildCatalog.BuildShape shape, Vector3 position, float angle)
        {
            GameObject go;
            if (shape.prefab) go = Instantiate(shape.prefab);
            else { go = GameObject.CreatePrimitive(PrimitiveType.Cube); go.transform.localScale = shape.size; }
            go.name = shape.title + " · " + material.title; go.transform.SetParent(root, true); go.transform.SetPositionAndRotation(position, Quaternion.Euler(0, angle, 0));
            foreach (var r in go.GetComponentsInChildren<Renderer>()) r.sharedMaterial = Visual(material);
            var piece = go.AddComponent<BuiltPiece>(); piece.material = material.id; piece.shape = shape.id; piece.yaw = angle;
            return go;
        }
        void Changed() { Physics.SyncTransforms(); day.customers.InvalidateNavigation(); validatedKey = null; }
        Material Visual(BuildCatalog.BuildMaterial material)
        {
            if (material.visual) return material.visual;
            if (visuals.TryGetValue(material.id, out var cached) && cached) return cached;
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            var m = shader ? new Material(shader) : new Material(day.placement.validMaterial); m.name = "Vật liệu xây / " + material.title;
            m.color = material.color; if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", material.color);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", material.transparent ? .85f : .15f);
            if (material.transparent && shader)
            {
                m.SetFloat("_Surface", 1); m.SetFloat("_Blend", 0); m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha); m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha); m.SetFloat("_ZWrite", 0);
                m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); m.SetOverrideTag("RenderType", "Transparent"); m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            }
            visuals[material.id] = m; return m;
        }
        void ShowGhost(Vector3 center, Vector3 ext, bool valid)
        {
            if (!ghost) { ghost = GameObject.CreatePrimitive(PrimitiveType.Cube); ghost.name = "Xem trước cấu kiện"; Destroy(ghost.GetComponent<Collider>()); ghost.layer = 2; ghost.transform.SetParent(transform, false); }
            ghost.SetActive(true); ghost.transform.SetPositionAndRotation(center, Quaternion.identity); ghost.transform.localScale = ext * 2 + Vector3.one * .01f;
            ghost.GetComponent<Renderer>().sharedMaterial = valid ? day.placement.validMaterial : day.placement.invalidMaterial;
        }
        void HideGhost() { if (ghost) ghost.SetActive(false); }
        void UpdateMarkers()
        {
            bool building = IsHolding || menu && menu.IsOpen || day.placement.IsPlacing || day.hud.modes.IsBuildMode;
            var camera = day.hud.modes.IsBuildMode ? day.hud.modes.buildCamera : day.hud.interaction.fpsCamera;
            foreach (var (plot, area, label) in markers)
            {
                bool open = IsUnlocked(plot); area.SetActive(building); label.gameObject.SetActive(building && !day.hud.modes.IsBuildMode || building && !open);
                area.GetComponent<Renderer>().sharedMaterial = open ? day.placement.validMaterial : day.placement.invalidMaterial;
                label.text = open ? plot.title + "\nĐÃ MỞ · được xây và đặt thiết bị" : $"{plot.title} · CHƯA MỞ\n${plot.price} · cần {plot.requiredSales} đơn đã phục vụ\nShift + Tab để mua";
                if (camera && label.gameObject.activeSelf) label.transform.rotation = Quaternion.LookRotation(label.transform.position - camera.transform.position);
            }
        }
        void Tell(string text) { message = text; messageUntil = Time.unscaledTime + 3; day.hud.Notify(text); }

        public BuildSave Capture()
        {
            var pieces = root.Cast<Transform>().Select(t => t.GetComponent<BuiltPiece>()).Where(p => p && p.gameObject.activeSelf).Select(p => new BuildPieceState { material = p.material, shape = p.shape, position = p.transform.position, yaw = p.yaw }).ToArray();
            return new BuildSave { plots = unlocked.ToArray(), stockIds = stock.Keys.ToArray(), stockUnits = stock.Keys.Select(k => stock[k]).ToArray(), pieces = pieces };
        }
        public void Restore(BuildSave save)
        {
            StopHolding(); stock.Clear(); unlocked.Clear();
            foreach (Transform child in root.Cast<Transform>().ToArray()) { child.gameObject.SetActive(false); Destroy(child.gameObject); }
            if (save != null)
            {
                if (save.plots != null) foreach (var id in save.plots) unlocked.Add(id);
                if (save.stockIds != null && save.stockUnits != null) for (int i = 0; i < Mathf.Min(save.stockIds.Length, save.stockUnits.Length); i++) stock[save.stockIds[i]] = save.stockUnits[i];
                if (save.pieces != null) foreach (var p in save.pieces)
                    {
                        var material = MaterialOf(p.material); var shape = catalog.shapes.FirstOrDefault(s => s.id == p.shape);
                        if (material != null && shape != null) Create(material, shape, p.position, p.yaw);
                    }
            }
            Physics.SyncTransforms(); validatedKey = null; UpdateMarkers();
        }
    }
}
