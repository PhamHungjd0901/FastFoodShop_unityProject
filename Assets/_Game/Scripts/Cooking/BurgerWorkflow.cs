using UnityEngine;

namespace FastFoodPrototype
{
    public enum BurgerStep { Empty, RawHeld, FirstSide, FlipRequired, SecondSide, Cooked, TrayAtGrill, TrayHeld, TrayOnTable, Bun, Lettuce, Patty, Sauce, CompleteOnTable, CompleteHeld }
    public enum BurgerAction { RawPatty, Grill, PickupTray, Workbench, Bun, Lettuce, Patty, Sauce, Order, ClearOrder }

    public sealed class BurgerWorkflow : MonoBehaviour
    {
        public BurgerRecipe recipe;
        public PrototypeHUD hud;
        public KitchenCarry carry;
        public string rawSourceName = "tủ đông";
        public string sauceSourceName = "chai SỐT";
        public BurgerStep Step { get; private set; }
        public int DeliveredCount { get; private set; }
        public int PendingOrders { get; private set; }
        public float SideProgress => Mathf.Clamp01(elapsed / recipe.secondsPerSide);
        public GameObject grillPatty, pickupPatty, heldRaw, heldPattyTray, heldBurgerTray;
        public GameObject assemblyTray, assemblyTrayPatty, bottomBun, lettuce, assembledPatty, sauce, topBun;
        public GameObject[] orderBurgers;
        public Renderer grillLamp;
        public Material rawPattyMaterial;
        public Material cookedPattyMaterial;
        private float elapsed;
        private Quaternion pattyRotation;
        private Vector3 pattyPosition;

        public string Objective
        {
            get
            {
                switch (Step)
                {
                    case BurgerStep.Empty: return "01 / LẤY THỊT\nTới " + rawSourceName + " và nhấn E lấy một miếng thịt.";
                    case BurgerStep.RawHeld: return "02 / ĐẶT LÊN BẾP\nNhìn vào bếp nướng và nhấn E.";
                    case BurgerStep.FirstSide: return "03 / NƯỚNG MẶT 1\nChờ mặt đầu chín. Phải tự lật bằng E.";
                    case BurgerStep.FlipRequired: return "04 / LẬT THỊT\nMặt 1 đã chín! Nhìn bếp và nhấn E để lật.";
                    case BurgerStep.SecondSide: return "05 / NƯỚNG MẶT 2\nChờ mặt còn lại chín rồi chuyển ra khay.";
                    case BurgerStep.Cooked: return "06 / CHUYỂN RA KHAY\nNhấn E ở bếp để đặt thịt chín lên khay bên cạnh.";
                    case BurgerStep.TrayAtGrill: return "07 / CẦM KHAY THỊT\nNhìn khay bên cạnh bếp và nhấn E.";
                    case BurgerStep.TrayHeld: return "08 / ĐEM TỚI BÀN LẮP\nNhấn E tại thớt ở bàn chế biến để đặt khay.";
                    case BurgerStep.TrayOnTable: return "09 / THÊM VỎ BÁNH\nNhìn khay BÁNH và nhấn E để đặt đế bánh.";
                    case BurgerStep.Bun: return "10 / THÊM RAU\nNhìn khay RAU và nhấn E.";
                    case BurgerStep.Lettuce: return "11 / THÊM THỊT\nNhìn thịt trong khay trên bàn và nhấn E.";
                    case BurgerStep.Patty: return "12 / THÊM SỐT\nNhìn " + sauceSourceName + " và nhấn E.";
                    case BurgerStep.Sauce: return "13 / HOÀN THÀNH\nNhấn E ở thớt để đậy nắp bánh.";
                    case BurgerStep.CompleteOnTable: return "14 / LẤY BURGER\nNhấn E ở thớt để cầm khay burger hoàn chỉnh.";
                    default: return "15 / ĐƯA RA QUẦY ORDER\nNhấn E tại mâm ở quầy để đặt burger.";
                }
            }
        }

        public string HeldDescription => Step == BurgerStep.RawHeld ? "ĐANG CẦM: THỊT SỐNG" : Step == BurgerStep.TrayHeld ? "ĐANG CẦM: KHAY THỊT CHÍN"
            : Step == BurgerStep.CompleteHeld ? "ĐANG CẦM: BURGER HOÀN CHỈNH" : "TAY TRỐNG";

        public string CookingDescription => Step == BurgerStep.FirstSide ? $"MẶT 1   {Mathf.CeilToInt(Mathf.Max(0, recipe.secondsPerSide - elapsed))} giây"
            : Step == BurgerStep.SecondSide ? $"MẶT 2   {Mathf.CeilToInt(Mathf.Max(0, recipe.secondsPerSide - elapsed))} giây"
            : Step == BurgerStep.FlipRequired ? "MẶT 1 CHÍN · NHẤN E ĐỂ LẬT"
            : Step == BurgerStep.Cooked ? "HAI MẶT ĐÃ CHÍN · CHUYỂN RA KHAY"
            : $"QUẦY ORDER   {PendingOrders}/{orderBurgers.Length} MÂM · TỔNG {DeliveredCount}";

        private void Awake()
        {
            pattyRotation = grillPatty.transform.localRotation;
            pattyPosition = grillPatty.transform.localPosition;
            RefreshVisuals();
        }

        private void Update()
        {
            if (Step != BurgerStep.FirstSide && Step != BurgerStep.SecondSide) return;
            elapsed += Time.deltaTime;
            if (Step == BurgerStep.SecondSide)
            {
                float flip = Mathf.Clamp01(elapsed / .45f);
                grillPatty.transform.localRotation = pattyRotation * Quaternion.Euler(0, 0, Mathf.SmoothStep(0, 180, flip));
                grillPatty.transform.localPosition = pattyPosition + Vector3.up * (Mathf.Sin(flip * Mathf.PI) * .16f);
            }
            if (elapsed < recipe.secondsPerSide) return;
            SetStep(Step == BurgerStep.FirstSide ? BurgerStep.FlipRequired : BurgerStep.Cooked);
        }

        public string Prompt(BurgerAction action, int orderSlot = -1)
        {
            if (action == BurgerAction.ClearOrder) return "[E] Dọn mâm thử nghiệm ở quầy";
            if (action == BurgerAction.RawPatty && Step == BurgerStep.Empty) return "[E] Lấy 1 miếng thịt sống";
            if (action == BurgerAction.Grill)
            {
                if (Step == BurgerStep.RawHeld) return $"[E] Đặt thịt và nướng mặt 1 · {recipe.secondsPerSide:0} giây";
                if (Step == BurgerStep.FlipRequired) return "[E] Lật thịt để nướng mặt 2";
                if (Step == BurgerStep.Cooked) return "[E] Gắp thịt chín ra khay bên cạnh";
                if (Step == BurgerStep.FirstSide || Step == BurgerStep.SecondSide) return CookingDescription;
            }
            if (action == BurgerAction.PickupTray && Step == BurgerStep.TrayAtGrill) return "[E] Cầm khay thịt chín";
            if (action == BurgerAction.Workbench)
            {
                if (Step == BurgerStep.TrayHeld) return "[E] Đặt khay thịt lên bàn lắp burger";
                if (Step == BurgerStep.Sauce) return "[E] Đậy nắp bánh · Hoàn thành burger";
                if (Step == BurgerStep.CompleteOnTable) return "[E] Cầm khay burger để đưa ra quầy";
            }
            if (action == BurgerAction.Bun && Step == BurgerStep.TrayOnTable) return "[E] Thêm đế bánh";
            if (action == BurgerAction.Lettuce && Step == BurgerStep.Bun) return "[E] Thêm rau lên đế bánh";
            if (action == BurgerAction.Patty && Step == BurgerStep.Lettuce) return "[E] Lấy thịt trong khay đặt lên bánh";
            if (action == BurgerAction.Sauce && Step == BurgerStep.Patty) return "[E] Thêm sốt";
            if (action == BurgerAction.Order)
            {
                if (Step == BurgerStep.CompleteHeld)
                {
                    if (PendingOrders >= orderBurgers.Length) return "Quầy đã đầy · Dùng nút DỌN MÂM trước khi đặt thêm";
                    if (orderSlot >= 0 && orderSlot < orderBurgers.Length && orderBurgers[orderSlot].activeSelf) return "Mâm này đã có burger · Chọn một mâm trống";
                    return "[E] Đặt burger lên mâm order này";
                }
                if (PendingOrders > 0) return "[E] Dọn các mâm thử nghiệm ở quầy";
                return "Mâm trống · Đem burger hoàn chỉnh tới đây";
            }
            return "Chưa thể dùng · " + Objective.Split('\n')[1];
        }

        public bool TryAction(BurgerAction action, int orderSlot = -1)
        {
            if (carry && carry.Held) { Tell("Đặt đồ đang cầm lên bàn hoặc nhấn Q trả lại trước khi làm burger."); return false; }
            if (action == BurgerAction.ClearOrder) { ClearOrderTrays(); return true; }
            if (action == BurgerAction.Order)
            {
                if (Step == BurgerStep.CompleteHeld)
                {
                    if (PendingOrders >= orderBurgers.Length) { Tell("Quầy đã đầy. Nhìn mâm khác và dọn mâm trước."); return false; }
                    int slot = orderSlot;
                    if (slot < 0) slot = System.Array.FindIndex(orderBurgers, burger => !burger.activeSelf);
                    if (slot < 0 || slot >= orderBurgers.Length || orderBurgers[slot].activeSelf) { Tell("Mâm này đã có burger. Hãy chọn mâm còn trống."); return false; }
                    orderBurgers[slot].SetActive(true);
                    PendingOrders++;
                    DeliveredCount++;
                    SetStep(BurgerStep.Empty);
                    Tell("Đã đặt burger lên mâm order. Có thể bắt đầu burger tiếp theo.");
                    return true;
                }
                if (PendingOrders > 0)
                {
                    ClearOrderTrays();
                    return true;
                }
            }
            BurgerStep? next = null;
            if (action == BurgerAction.RawPatty && Step == BurgerStep.Empty) next = BurgerStep.RawHeld;
            else if (action == BurgerAction.Grill && Step == BurgerStep.RawHeld) next = BurgerStep.FirstSide;
            else if (action == BurgerAction.Grill && Step == BurgerStep.FlipRequired) next = BurgerStep.SecondSide;
            else if (action == BurgerAction.Grill && Step == BurgerStep.Cooked) next = BurgerStep.TrayAtGrill;
            else if (action == BurgerAction.PickupTray && Step == BurgerStep.TrayAtGrill) next = BurgerStep.TrayHeld;
            else if (action == BurgerAction.Workbench && Step == BurgerStep.TrayHeld) next = BurgerStep.TrayOnTable;
            else if (action == BurgerAction.Bun && Step == BurgerStep.TrayOnTable) next = BurgerStep.Bun;
            else if (action == BurgerAction.Lettuce && Step == BurgerStep.Bun) next = BurgerStep.Lettuce;
            else if (action == BurgerAction.Patty && Step == BurgerStep.Lettuce) next = BurgerStep.Patty;
            else if (action == BurgerAction.Sauce && Step == BurgerStep.Patty) next = BurgerStep.Sauce;
            else if (action == BurgerAction.Workbench && Step == BurgerStep.Sauce) next = BurgerStep.CompleteOnTable;
            else if (action == BurgerAction.Workbench && Step == BurgerStep.CompleteOnTable) next = BurgerStep.CompleteHeld;
            if (!next.HasValue) { Tell(Prompt(action).Replace("Chưa thể dùng · ", "")); return false; }
            SetStep(next.Value);
            return true;
        }

        public void ClearOrderTrays()
        {
            foreach (var burger in orderBurgers) burger.SetActive(false);
            PendingOrders = 0;
            Tell("Đã dọn mâm thử nghiệm. Tổng số burger hoàn thành vẫn được giữ.");
        }

        private void SetStep(BurgerStep step)
        {
            Step = step;
            elapsed = 0f;
            if (hud) hud.ClearNotification();
            RefreshVisuals();
        }

        private void Tell(string text) { if (hud) hud.Notify(text); }

        private void RefreshVisuals()
        {
            grillPatty.SetActive(Step >= BurgerStep.FirstSide && Step <= BurgerStep.Cooked);
            var pattyMaterial = Step < BurgerStep.SecondSide ? rawPattyMaterial : cookedPattyMaterial;
            if (pattyMaterial) foreach (var renderer in grillPatty.GetComponentsInChildren<Renderer>(true)) renderer.sharedMaterial = pattyMaterial;
            if (Step < BurgerStep.SecondSide) { grillPatty.transform.localRotation = pattyRotation; grillPatty.transform.localPosition = pattyPosition; }
            pickupPatty.SetActive(Step == BurgerStep.TrayAtGrill);
            heldRaw.SetActive(Step == BurgerStep.RawHeld);
            heldPattyTray.SetActive(Step == BurgerStep.TrayHeld);
            heldBurgerTray.SetActive(Step == BurgerStep.CompleteHeld);
            bool onTable = Step >= BurgerStep.TrayOnTable && Step <= BurgerStep.CompleteOnTable;
            assemblyTray.SetActive(onTable);
            assemblyTrayPatty.SetActive(onTable && Step < BurgerStep.Patty);
            bottomBun.SetActive(onTable && Step >= BurgerStep.Bun);
            lettuce.SetActive(onTable && Step >= BurgerStep.Lettuce);
            assembledPatty.SetActive(onTable && Step >= BurgerStep.Patty);
            sauce.SetActive(onTable && Step >= BurgerStep.Sauce);
            topBun.SetActive(Step == BurgerStep.CompleteOnTable);
            if (grillLamp) grillLamp.material.color = Step == BurgerStep.FlipRequired ? Color.yellow : Step == BurgerStep.Cooked ? Color.green
                : Step == BurgerStep.FirstSide || Step == BurgerStep.SecondSide ? new Color(1, .3f, .08f) : new Color(.15f, .2f, .2f);
        }
    }
}
