using TMPro;
using UnityEngine;
using UnityEngine.UI;
namespace FastFoodPrototype
{
    // Màn hình BẢNG GIÁ trên máy tính quán: chỉnh giá bán burger / khoai / nước. Chỉ áp dụng khi quán ĐÓNG và không còn khách trong quán,
    // để khách đang gọi món không bị đổi giá giữa chừng. Giá mới dùng ngay khi tính tiền, giao tận nơi, phiếu order (MenuOrder.Price) và lưu trong save.
    public sealed class MenuPriceUI : MonoBehaviour
    {
        public PurchasingComputer computer;
        GameObject page; Button openButton, apply, reset; TMP_Text status, message, demand;
        readonly TMP_Text[] priceTexts = new TMP_Text[3], costTexts = new TMP_Text[3]; readonly Button[] steps = new Button[12];
        readonly int[] draft = new int[3];
        static readonly string[] names = { "Burger bò", "Khoai chiên", "Nước uống" };
        static readonly int[] stepValues = { -5, -1, 1, 5 };
        public bool IsOpen => page && page.activeSelf;
        public static MenuPriceUI Ensure(PurchasingComputer pc)
        { var ui = pc.GetComponent<MenuPriceUI>(); if (!ui) { ui = pc.gameObject.AddComponent<MenuPriceUI>(); ui.computer = pc; ui.Build(); } return ui; }
        public bool Locked(out string why)
        {
            why = null; var day = ShopDay.Current;
            if (computer.shop.IsOpen) why = "Quán đang MỞ: chỉ đổi giá khi quán ĐÓNG, để khách đang gọi món không bị đổi giá giữa chừng.";
            else if (day && day.customers.ActiveCount > 0) why = "Còn khách trong quán: chờ khách về hết rồi mới đổi giá.";
            return why != null;
        }
        public void Open() { for (int i = 0; i < 3; i++) draft[i] = MenuPrices.Get(i); message.text = ""; page.SetActive(true); Refresh(); }
        public void Close() { if (page) page.SetActive(false); }
        public void Step(int item, int amount) { if (Locked(out _)) return; draft[item] = Mathf.Clamp(draft[item] + amount, MenuPrices.Min, MenuPrices.Max); Refresh(); }
        public bool Apply()
        {
            if (Locked(out var why)) { message.text = why; return false; }
            MenuPrices.Set(draft); message.text = $"Đã áp dụng giá mới: burger ${MenuPrices.Burger} · khoai ${MenuPrices.Fries} · nước ${MenuPrices.Drink}.";
            computer.shop.hud.Notify(message.text); Refresh(); return true;
        }
        void Update() { if (IsOpen) Refresh(); }
        // Giá vốn mỗi phần tính theo giá nhập hàng trên máy tính (gói nguyên liệu / số phần trong gói)
        float PortionCost(IngredientKind kind)
        { var products = computer.catalogue.products; for (int i = 0; i < products.Length; i++) if (!products[i].IsEquipment && FoodInventory.KindForProduct(i) == kind) return (float)products[i].price / FoodInventory.PackSize(i); return 0; }
        float ItemCost(int item) => item == 0 ? PortionCost(IngredientKind.Beef) + PortionCost(IngredientKind.Bun) + PortionCost(IngredientKind.Lettuce) + PortionCost(IngredientKind.Sauce)
            : item == 1 ? PortionCost(IngredientKind.Potato) : PortionCost(IngredientKind.Cup) + PortionCost(IngredientKind.DrinkBase);
        void Refresh()
        {
            bool locked = Locked(out var why);
            status.text = locked ? "<color=#ffb04d>ĐANG KHOÁ · " + why + "</color>" : "<color=#9fe7b5>Quán đang ĐÓNG · chỉnh giá rồi bấm ÁP DỤNG.</color>";
            bool changed = false;
            for (int i = 0; i < 3; i++)
            {
                int now = MenuPrices.Get(i); if (draft[i] != now) changed = true;
                priceTexts[i].text = draft[i] != now ? $"${draft[i]}  <size=70%>(đang ${now})</size>" : $"${now}";
                float cost = ItemCost(i); costTexts[i].text = $"Giá vốn ~${cost:0.#} · lãi ~${draft[i] - cost:0.#}";
            }
            for (int i = 0; i < steps.Length; i++) steps[i].interactable = !locked;
            apply.interactable = !locked && changed; reset.interactable = !locked;
            demand.text = $"Lượt khách tới so với giá gốc: {MenuPrices.DemandFactor(draft):P0}" + (changed ? $" (giá hiện tại: {MenuPrices.DemandFactor():P0})" : "") + "\nBán đắt thì ít khách hơn, bán rẻ thì đông khách hơn.";
        }
        // ---------- Dựng giao diện lúc chạy (không sửa scene) ----------
        RectTransform Rect(string name, Transform parent, Vector2 pos, Vector2 size)
        { var r = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>(); r.SetParent(parent, false); r.anchorMin = r.anchorMax = r.pivot = new Vector2(0, 1); r.anchoredPosition = pos; r.sizeDelta = size; return r; }
        TMP_Text Text(string name, Transform parent, Vector2 pos, Vector2 size, string value, float fontSize = 19)
        { var t = Rect(name, parent, pos, size).gameObject.AddComponent<TextMeshProUGUI>(); t.font = computer.walletText.font; t.fontSize = fontSize; t.color = Color.white; t.text = value; t.raycastTarget = false; return t; }
        Button MakeButton(string name, Transform parent, Vector2 pos, Vector2 size, string label, UnityEngine.Events.UnityAction action, Color? color = null)
        {
            var r = Rect(name, parent, pos, size); var image = r.gameObject.AddComponent<Image>(); image.color = color ?? new Color(.13f, .3f, .34f);
            var b = r.gameObject.AddComponent<Button>(); b.targetGraphic = image; b.onClick.AddListener(action);
            var t = Text("Label", r, Vector2.zero, size, label); t.alignment = TextAlignmentOptions.Center; return b;
        }
        void Build()
        {
            var screen = computer.panel.transform;
            openButton = MakeButton("Menu prices", screen, new Vector2(966, -78), new Vector2(132, 42), "BẢNG GIÁ MÓN", () => { if (IsOpen) Close(); else Open(); }, new Color(.45f, .27f, .08f));
            openButton.GetComponentInChildren<TMP_Text>().fontSize = 15; // nằm cuối hàng tab của cửa hàng (ComputerStore)
            var p = Rect("Menu price page", screen, new Vector2(28, -128), new Vector2(1074, 595)); page = p.gameObject;
            p.gameObject.AddComponent<Image>().color = new Color(.06f, .09f, .11f, 1); // nền đặc: chặn bấm nhầm vào danh sách hàng phía dưới
            Text("Title", p, new Vector2(20, -12), new Vector2(700, 40), "BẢNG GIÁ MÓN BÁN", 28);
            status = Text("Lock status", p, new Vector2(20, -56), new Vector2(1030, 52), "", 18);
            for (int i = 0; i < 3; i++)
            {
                float y = -120 - i * 88; int item = i;
                Text("Name " + i, p, new Vector2(20, y - 6), new Vector2(260, 34), names[i], 23);
                costTexts[i] = Text("Cost " + i, p, new Vector2(20, y - 42), new Vector2(330, 30), "", 16);
                priceTexts[i] = Text("Price " + i, p, new Vector2(360, y - 8), new Vector2(250, 40), "", 26);
                for (int s = 0; s < 4; s++) { int amount = stepValues[s]; steps[i * 4 + s] = MakeButton($"Step {i} {amount}", p, new Vector2(620 + s * 108, y - 6), new Vector2(98, 44), (amount > 0 ? "+" : "") + amount, () => Step(item, amount)); }
            }
            demand = Text("Demand", p, new Vector2(20, -392), new Vector2(1030, 56), "", 17);
            apply = MakeButton("Apply prices", p, new Vector2(20, -462), new Vector2(330, 48), "ÁP DỤNG GIÁ MỚI", () => Apply(), new Color(.12f, .42f, .22f));
            reset = MakeButton("Default prices", p, new Vector2(370, -462), new Vector2(300, 48), "VỀ GIÁ GỐC (42 / 18 / 12)", () => { for (int i = 0; i < 3; i++) draft[i] = MenuPrices.Defaults[i]; Refresh(); });
            MakeButton("Back to shop", p, new Vector2(800, -462), new Vector2(250, 48), "QUAY LẠI", Close);
            message = Text("Message", p, new Vector2(20, -525), new Vector2(1030, 60), "", 18);
            page.SetActive(false);
        }
    }
}
