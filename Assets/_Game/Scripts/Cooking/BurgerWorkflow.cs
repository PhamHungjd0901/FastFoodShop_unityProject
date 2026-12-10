using UnityEngine;
using System.Linq;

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
        public FoodInventory inventory;
        public CustomerDirector customers;
        public float Elapsed => elapsed;
        public float batchCost;
        public BurgerWorkflow orderOwner;
        [System.NonSerialized] public StockSlot ingredientSource;
        public bool EmployeeOwns { get; private set; }
        public bool PlayerOwns { get; private set; }
        bool employeeAction;
        // Hệ số tốc độ nướng: >1 khi có nhân viên khác vào phụ người đang nấu (RestaurantTasks gán mỗi frame)
        [System.NonSerialized] public float speed = 1;
        public bool ClaimEmployee()
        {
            if(EmployeeOwns||PlayerOwns)return false;
            if(Step==BurgerStep.RawHeld||Step==BurgerStep.TrayHeld||Step==BurgerStep.CompleteHeld)return false;
            EmployeeOwns=true;RefreshVisuals();return true;
        }
        public bool TryEmployeeAction(BurgerAction action,int slot=-1)
        {
            if(!EmployeeOwns)return false;employeeAction=true;
            try{return TryAction(action,slot);}finally{employeeAction=false;}
        }
        public void ReleaseEmployee()
        {
            if(!EmployeeOwns)return;
            // Park carried food at a real station before handing the workflow back or saving the day.
            if(Step==BurgerStep.RawHeld)SetStep(BurgerStep.FirstSide);
            else if(Step==BurgerStep.TrayHeld)SetStep(BurgerStep.TrayOnTable);
            else if(Step==BurgerStep.CompleteHeld)SetStep(BurgerStep.CompleteOnTable);
            EmployeeOwns=false;RefreshVisuals();
        }
        public float[] orderCosts = new float[3];
        public void Restore(BurgerStep step, float time, int delivered, bool[] trays, float cost, float[] costs)
        { Step = step; PlayerOwns = step != BurgerStep.Empty && !orderOwner; elapsed = time; DeliveredCount = delivered; batchCost = cost; orderCosts = costs ?? new float[3]; PendingOrders = 0; for (int i=0;i<orderBurgers.Length;i++) { bool active = trays != null && i<trays.Length && trays[i]; orderBurgers[i].SetActive(active); if(active)PendingOrders++; } RefreshVisuals(); }
        public bool TakeOrder(int slot) { if(slot<0||slot>=orderBurgers.Length||!orderBurgers[slot].activeSelf)return false; orderBurgers[slot].SetActive(false); PendingOrders--; return true; }
        public float SideProgress => Mathf.Clamp01(elapsed / recipe.secondsPerSide);
        public GameObject grillPatty, pickupPatty, heldRaw, heldPattyTray, heldBurgerTray;
        public GameObject assemblyTray, assemblyTrayPatty, bottomBun, lettuce, assembledPatty, sauce, topBun;
        public GameObject[] orderBurgers;
        public Renderer grillLamp;
        public Material rawPattyMaterial;
        public Material cookedPattyMaterial;
        private float elapsed;
        private AudioSource fryingAudio;
        public void StowPrepared(){batchCost=0;SetStep(BurgerStep.Empty);}
        public void EquipPrepared(float cost){batchCost=cost;PlayerOwns=true;SetStep(BurgerStep.CompleteHeld);}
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
            if(!grillPatty)return;InitializeVisuals();
        }
        public void InitializeVisuals()
        {
            pattyRotation = grillPatty.transform.localRotation;
            pattyPosition = grillPatty.transform.localPosition;
            RefreshVisuals();
        }

        private void Update()
        {
            bool fryingNow = Step == BurgerStep.FirstSide || Step == BurgerStep.SecondSide;
            if (RestaurantAudio.Current)
            {
                if (fryingNow && grillPatty) RestaurantAudio.Current.SetLoop(grillPatty.transform, RestaurantAudio.Current.frying, .2f, ref fryingAudio);
                else RestaurantAudio.Current.StopLoop(ref fryingAudio);
            }
            if (Step != BurgerStep.FirstSide && Step != BurgerStep.SecondSide) return;
            elapsed += Time.deltaTime * Mathf.Max(1, speed);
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
            if(EmployeeOwns&&action!=BurgerAction.Order&&action!=BurgerAction.ClearOrder)
                return "Nhân viên đang dùng trạm bếp này · Chờ làm xong rồi tương tác";
            if(carry&&!carry.HandsFree&&!carry.BurgerInHands)return "Tay đang bận · Đặt món xuống trước";
            if (action == BurgerAction.ClearOrder) return customers ? "[E] Xem đơn đang chờ" : "[E] Dọn mâm thử nghiệm ở quầy";
            if (action == BurgerAction.RawPatty && Step == BurgerStep.Empty) return IngredientHint(IngredientKind.Beef,"[E] Lấy 1 miếng thịt sống");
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
            if (action == BurgerAction.Bun && Step == BurgerStep.TrayOnTable) return IngredientHint(IngredientKind.Bun,"[E] Thêm đế bánh");
            if (action == BurgerAction.Lettuce && Step == BurgerStep.Bun) return IngredientHint(IngredientKind.Lettuce,"[E] Thêm rau lên đế bánh");
            if (action == BurgerAction.Patty && Step == BurgerStep.Lettuce) return "[E] Lấy thịt trong khay đặt lên bánh";
            if (action == BurgerAction.Sauce && Step == BurgerStep.Patty) return IngredientHint(IngredientKind.Sauce,"[E] Thêm sốt");
            if (action == BurgerAction.Order)
            {
                if (Step == BurgerStep.CompleteHeld)
                {
                    if (PendingOrders >= orderBurgers.Length) return "Quầy đã đầy · Dùng nút DỌN MÂM trước khi đặt thêm";
                    if (orderSlot >= 0 && orderSlot < orderBurgers.Length && orderBurgers[orderSlot].activeSelf) return "Mâm này đã có burger · Chọn một mâm trống";
                    return "[E] Đặt burger lên mâm order này";
                }
                if (customers) return customers.OrderSummary;
                if (PendingOrders > 0) return "[E] Dọn các mâm thử nghiệm ở quầy";
                return "Mâm trống · Đem burger hoàn chỉnh tới đây";
            }
            return "Chưa thể dùng · " + Objective.Split('\n')[1];
        }

        string IngredientHint(IngredientKind kind,string available)=>inventory&&!inventory.StoredSlots.Any(s=>s.item.ingredient==kind&&!s.reserved)?"Thiếu "+FoodInventory.Name(kind)+" · Bổ sung vào tủ / kệ bếp":available;

        public bool TryAction(BurgerAction action, int orderSlot = -1)
        {
            if(EmployeeOwns&&!employeeAction){Tell("Nhân viên đang dùng trạm bếp này. Chờ làm xong rồi tương tác nhé.");return false;}
            if (!employeeAction && carry && !carry.HandsFree&&!carry.BurgerInHands) { Tell("Tay đang bận · Đặt món xuống trước khi làm burger."); return false; }
            if (action == BurgerAction.ClearOrder) { if (customers) { Tell(customers.OrderSummary); return false; } ClearOrderTrays(); return true; }
            if (action == BurgerAction.Order)
            {
                if (Step == BurgerStep.CompleteHeld)
                {
                    var counter=orderOwner?orderOwner:this;var trays=counter.orderBurgers;
                    if (counter.PendingOrders >= trays.Length) { Tell("Quầy đã đầy. Nhìn mâm khác và dọn mâm trước."); return false; }
                    int slot = orderSlot;
                    if (slot < 0) slot = System.Array.FindIndex(trays, burger => !burger.activeSelf);
                    if (slot < 0 || slot >= trays.Length || trays[slot].activeSelf) { Tell("Mâm này đã có burger. Hãy chọn mâm còn trống."); return false; }
                    if(MealService.Current&&!MealService.Current.CanPlace(slot,MealKind.Burger)){Tell("Mâm này chưa nhận order hoặc không cần thêm burger.");return false;}
                    trays[slot].SetActive(true);
                    if (slot < counter.orderCosts.Length) counter.orderCosts[slot] = batchCost;
                    batchCost = 0;
                    counter.PendingOrders++;
                    counter.DeliveredCount++;
                    SetStep(BurgerStep.Empty);
                    Tell("Đã đặt burger lên mâm order. Có thể bắt đầu burger tiếp theo.");
                    return true;
                }
                if (customers) { Tell(customers.OrderSummary); return false; }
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
            IngredientKind use = action == BurgerAction.RawPatty ? IngredientKind.Beef : action == BurgerAction.Bun ? IngredientKind.Bun : action == BurgerAction.Lettuce ? IngredientKind.Lettuce : action == BurgerAction.Sauce ? IngredientKind.Sauce : IngredientKind.None;
            if (inventory && use != IngredientKind.None) { float old = inventory.day.ingredientCost;var source=ingredientSource;ingredientSource=null;if(!inventory.Consume(use,source))return false; batchCost += inventory.day.ingredientCost-old; }
            if(!employeeAction)PlayerOwns=next.Value!=BurgerStep.Empty;
            SetStep(next.Value);
            if(!employeeAction&&carry)
            {
                var player=carry.GetComponent<CookingPlayerAction>();
                var station=FindObjectsByType<BurgerStation>(FindObjectsSortMode.None).FirstOrDefault(s=>s.workflow==this&&s.action==action);
                if(player&&station&&(action==BurgerAction.Grill||action==BurgerAction.Lettuce||action==BurgerAction.Sauce||action==BurgerAction.Bun||action==BurgerAction.Patty||action==BurgerAction.Workbench&&next.Value==BurgerStep.CompleteOnTable))
                {
                    var lane=FindObjectsByType<CookingLane>(FindObjectsSortMode.None).FirstOrDefault(l=>l.workflow==this);
                    var point=lane?lane.MotionContact(action):station.transform.position;
                    player.PlayAt(action==BurgerAction.Grill?CookingTestAction.Grilling:action==BurgerAction.Lettuce?CookingTestAction.CuttingLoop:action==BurgerAction.Sauce?CookingTestAction.Seasoning:CookingTestAction.Serving,point,action==BurgerAction.Grill?3.2f:3.5f);
                }
            }
            if (action == BurgerAction.Lettuce && RestaurantAudio.Current)
            {
                var prepStation = FindObjectsByType<BurgerStation>(FindObjectsSortMode.None).FirstOrDefault(s => s.workflow == this && s.action == action);
                RestaurantAudio.Current.PlayChopping(prepStation ? prepStation.transform.position : transform.position);
            }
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
            if(step==BurgerStep.Empty)PlayerOwns=false;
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
            heldRaw.SetActive(!EmployeeOwns && Step == BurgerStep.RawHeld);
            heldPattyTray.SetActive(!EmployeeOwns && Step == BurgerStep.TrayHeld);
            heldBurgerTray.SetActive(!EmployeeOwns && Step == BurgerStep.CompleteHeld);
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
