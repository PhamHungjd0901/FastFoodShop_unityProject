using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
namespace FastFoodPrototype
{
    // Bảng Shift + Tab: chọn vật liệu để cầm, chọn cấu kiện, mua vật liệu và mở thêm mặt bằng.
    public sealed class BuildMenuUI : MonoBehaviour
    {
        public static bool IsOpenNow => BuildSystem.Current && BuildSystem.Current.menu && BuildSystem.Current.menu.IsOpen;
        // Phím / chuột vừa đóng bảng không được tính tiếp cho camera hoặc thao tác lắp ở cùng lúc.
        public static bool JustClosed => Time.frameCount <= LastClosedFrame + 1;
        public static int LastClosedFrame = -10;
        public BuildSystem build;
        public TMP_FontAsset font;
        public GameObject panel;
        public bool IsOpen => panel && panel.activeSelf;
        TMP_Text summary, status;
        readonly List<(Button button, TMP_Text label)> holdRows = new List<(Button, TMP_Text)>(), buyRows = new List<(Button, TMP_Text)>(), shapeRows = new List<(Button, TMP_Text)>(), plotRows = new List<(Button, TMP_Text)>();
        Button putAway;
        bool oldControl; CursorLockMode oldLock; bool oldCursor; int openedFrame; float nextRefresh;
        ShopDay Day => build.day;

        void Update()
        {
            if (!IsOpen) return;
            var keys = Keyboard.current;
            if (keys != null && Time.frameCount > openedFrame && (GameBindings.Pressed(GameAction.Cancel) || GameBindings.Pressed(GameAction.BuildView) || GameBindings.Pressed(GameAction.BuildMenu))) { Close(); return; }
            if (Time.unscaledTime >= nextRefresh) { Refresh(); nextRefresh = Time.unscaledTime + .2f; }
        }
        public void Open()
        {
            if (IsOpen || StaffTaskUI.IsModal || Day.computer.IsVisible || Day.sleeping) return;
            var player = Day.burger.carry.GetComponent<FPSController>(); oldControl = player.CanControl; oldLock = Cursor.lockState; oldCursor = Cursor.visible;
            player.CanControl = false; Cursor.lockState = CursorLockMode.None; Cursor.visible = true;
            panel.SetActive(true); openedFrame = Time.frameCount; status.text = "Chọn vật liệu ở cột trái để cầm. Chọn cấu kiện muốn xây ở cột giữa."; Refresh();
        }
        public void Close()
        {
            if (!IsOpen) return; panel.SetActive(false); LastClosedFrame = Time.frameCount;
            var player = Day.burger.carry.GetComponent<FPSController>(); player.CanControl = oldControl; Cursor.lockState = oldLock; Cursor.visible = oldCursor;
            if (oldLock == CursorLockMode.Locked) player.LockCursor();
        }
        void Refresh()
        {
            var catalog = build.catalog;
            summary.text = $"SỐ DƯ ${Day.shop.Money:N0}   ·   {(Day.shop.IsOpen ? "QUÁN ĐANG MỞ · đóng quán (O) để xây" : "QUÁN ĐANG ĐÓNG · có thể xây")}   ·   Đã phục vụ {Day.totalSales} đơn   ·   {build.PieceCount} cấu kiện";
            for (int i = 0; i < holdRows.Count; i++)
            {
                var m = catalog.materials[i]; bool held = build.HeldMaterial == m;
                holdRows[i].label.text = (held ? "● " : "") + m.title + $"\nCòn {build.Units(m.id)} {m.unit}" + (held ? " · đang cầm" : "");
                holdRows[i].button.interactable = build.Units(m.id) > 0; holdRows[i].button.GetComponent<Image>().color = held ? new Color(.17f, .4f, .33f) : new Color(.12f, .25f, .3f);
            }
            putAway.interactable = build.IsHolding;
            for (int i = 0; i < shapeRows.Count; i++)
            {
                var s = catalog.shapes[i]; bool chosen = build.shapeIndex == i;
                shapeRows[i].label.text = $"{(chosen ? "● " : "")}{i + 1}. {s.title}\n{s.size.x:0.##} × {s.size.y:0.##} × {s.size.z:0.##} m · dùng {s.units} đơn vị";
                shapeRows[i].button.GetComponent<Image>().color = chosen ? new Color(.17f, .4f, .33f) : new Color(.12f, .25f, .3f);
            }
            for (int i = 0; i < buyRows.Count; i++)
            {
                var m = catalog.materials[i];
                buyRows[i].label.text = $"{m.title} · gói {m.packUnits} {m.unit}\n${m.packPrice}"; buyRows[i].button.interactable = Day.shop.Money >= m.packPrice;
            }
            for (int i = 0; i < plotRows.Count; i++)
            {
                var p = catalog.plots[i]; bool open = build.IsUnlocked(p);
                plotRows[i].label.text = open ? $"{p.title}\nĐÃ MỞ" : $"{p.title} · ${p.price}\nCần {p.requiredSales} đơn đã phục vụ (hiện {Day.totalSales})";
                plotRows[i].button.interactable = !open && Day.shop.Money >= p.price && Day.totalSales >= p.requiredSales;
            }
        }
        void Choose(int index)
        {
            var m = build.catalog.materials[index];
            if (build.Hold(m)) { Close(); return; }
            status.text = Day.burger.carry.HandsFree || build.IsHolding ? "Chưa có " + m.title + ". Mua ở cột MUA VẬT LIỆU." : "Đang cầm đồ ăn / nguyên liệu. Đặt xuống trước khi cầm vật liệu xây.";
        }

        RectTransform Rect(string name, Transform parent, Vector2 pos, Vector2 size)
        { var r = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>(); r.SetParent(parent, false); r.anchorMin = r.anchorMax = r.pivot = new Vector2(0, 1); r.anchoredPosition = pos; r.sizeDelta = size; return r; }
        TMP_Text Text(string name, Transform parent, Vector2 pos, Vector2 size, string value, int fontSize = 19)
        { var t = Rect(name, parent, pos, size).gameObject.AddComponent<TextMeshProUGUI>(); if (font) t.font = font; t.fontSize = fontSize; t.color = Color.white; t.text = value; t.raycastTarget = false; t.textWrappingMode = TextWrappingModes.Normal; return t; }
        RectTransform Panel(string name, Transform parent, Vector2 pos, Vector2 size, Color color)
        { var r = Rect(name, parent, pos, size); r.gameObject.AddComponent<Image>().color = color; return r; }
        (Button, TMP_Text) MakeButton(string name, Transform parent, Vector2 pos, Vector2 size, System.Action click)
        {
            var r = Panel(name, parent, pos, size, new Color(.12f, .25f, .3f)); var button = r.gameObject.AddComponent<Button>(); button.onClick.AddListener(() => { click(); Refresh(); });
            var label = Text("Label", r, new Vector2(12, -6), size - new Vector2(24, 10), "", 17); return (button, label);
        }
        public void Create(BuildSystem owner)
        {
            build = owner; font = Day.tasks ? Day.tasks.font : Day.customers ? Day.customers.font : null;
            if (!FindFirstObjectByType<UnityEngine.EventSystems.EventSystem>()) new GameObject("EventSystem", typeof(UnityEngine.EventSystems.EventSystem), typeof(UnityEngine.InputSystem.UI.InputSystemUIInputModule));
            var canvas = gameObject.AddComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 65;
            var scaler = gameObject.AddComponent<CanvasScaler>(); scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; scaler.referenceResolution = new Vector2(1600, 900); scaler.matchWidthOrHeight = .5f; gameObject.AddComponent<GraphicRaycaster>();
            var p = Panel("Build inventory", transform, new Vector2(60, -50), new Vector2(1480, 800), new Color(.025f, .045f, .065f, .94f)); panel = p.gameObject;
            Text("Title", p, new Vector2(30, -20), new Vector2(1000, 44), "XÂY DỰNG NHÀ · TÚI VẬT LIỆU", 30);
            summary = Text("Summary", p, new Vector2(30, -68), new Vector2(1420, 30), "", 18);
            var catalog = build.catalog;
            Text("Hold header", p, new Vector2(30, -110), new Vector2(340, 30), "VẬT LIỆU ĐANG CÓ · bấm để cầm", 19);
            for (int i = 0; i < catalog.materials.Length; i++) { int n = i; holdRows.Add(MakeButton("Hold " + catalog.materials[i].id, p, new Vector2(30, -148 - i * 78), new Vector2(340, 68), () => Choose(n))); }
            (putAway, _) = MakeButton("Put away", p, new Vector2(30, -148 - catalog.materials.Length * 78), new Vector2(340, 48), () => { build.StopHolding("Đã cất vật liệu vào túi."); });
            putAway.GetComponentInChildren<TMP_Text>().text = "Cất vật liệu đang cầm";
            Text("Shape header", p, new Vector2(400, -110), new Vector2(340, 30), "CẤU KIỆN MUỐN XÂY", 19);
            for (int i = 0; i < catalog.shapes.Length; i++) { int n = i; shapeRows.Add(MakeButton("Shape " + catalog.shapes[i].id, p, new Vector2(400, -148 - i * 78), new Vector2(340, 68), () => build.SelectShape(n))); }
            Text("Buy header", p, new Vector2(770, -110), new Vector2(330, 30), "MUA VẬT LIỆU · giao ngay vào túi", 19);
            for (int i = 0; i < catalog.materials.Length; i++) { int n = i; buyRows.Add(MakeButton("Buy " + catalog.materials[i].id, p, new Vector2(770, -148 - i * 78), new Vector2(330, 68), () => { build.BuyMaterial(build.catalog.materials[n], out string result); status.text = result; })); }
            Text("Plot header", p, new Vector2(1130, -110), new Vector2(330, 30), "MỞ RỘNG MẶT BẰNG", 19);
            for (int i = 0; i < catalog.plots.Length; i++) { int n = i; plotRows.Add(MakeButton("Plot " + catalog.plots[i].id, p, new Vector2(1130, -148 - i * 90), new Vector2(330, 80), () => { build.BuyPlot(build.catalog.plots[n], out string result); status.text = result; })); }
            Text("Plot hint", p, new Vector2(1130, -148 - catalog.plots.Length * 90), new Vector2(330, 200), "Khu chưa mở hiện màu đỏ khi đang cầm vật liệu hoặc dời thiết bị. Khu đã mở cho phép xây và đặt thiết bị.", 16);
            status = Text("Status", p, new Vector2(30, -690), new Vector2(1420, 40), "", 19); status.color = new Color(1, .86f, .45f);
            Text("Footer", p, new Vector2(30, -740), new Vector2(1420, 50), "Đang cầm: chuột trái lắp · chuột phải gỡ và nhận lại vật liệu · R xoay · 1–5 / lăn chuột đổi cấu kiện · Q cất. Esc hoặc Tab để đóng bảng.", 17);
            panel.SetActive(false);
        }
    }
}
