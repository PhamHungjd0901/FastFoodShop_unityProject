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
        public bool requireCarriedMeat;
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
        EmployeeWorker actingEmployee;
        bool pendingPlayerAction;
        public bool IsPreparing => pendingPlayerAction;
        // Hệ số tốc độ nướng: >1 khi có nhân viên khác vào phụ người đang nấu (RestaurantTasks gán mỗi frame)
        [System.NonSerialized] public float speed = 1;
        public bool ClaimEmployee()
        {
            if(EmployeeOwns||PlayerOwns||pendingPlayerAction)return false;
            if(Step==BurgerStep.RawHeld||Step==BurgerStep.TrayHeld||Step==BurgerStep.CompleteHeld)return false;
            EmployeeOwns=true;RefreshVisuals();return true;
        }
        public bool TryEmployeeAction(BurgerAction action,int slot=-1,EmployeeWorker worker=null)
        {
            if(!EmployeeOwns)return false;employeeAction=true;actingEmployee=worker;
            try{return TryAction(action,slot);}finally{employeeAction=false;actingEmployee=null;}
        }
        public void ReleaseEmployee()
        {
            if(!EmployeeOwns)return;
            // Park carried food at a real station before handing the workflow back or saving the day.
            if(Step==BurgerStep.RawHeld)SetStep(requireCarriedMeat?BurgerStep.Empty:BurgerStep.FirstSide);
            else if(Step==BurgerStep.TrayHeld)SetStep(BurgerStep.TrayOnTable);
            else if(Step==BurgerStep.CompleteHeld)SetStep(BurgerStep.CompleteOnTable);
            EmployeeOwns=false;RefreshVisuals();
        }
        public float[] orderCosts = new float[3];
        public void Restore(BurgerStep step, float time, int delivered, bool[] trays, float cost, float[] costs)
        { CancelPreparation(); Step = step; PlayerOwns = step != BurgerStep.Empty && !orderOwner; elapsed = time; DeliveredCount = delivered; batchCost = cost; orderCosts = costs ?? new float[3]; PendingOrders = 0; for (int i=0;i<orderBurgers.Length;i++) { bool active = trays != null && i<trays.Length && trays[i]; orderBurgers[i].SetActive(active); if(active)PendingOrders++; } RefreshVisuals(); }
        public bool TakeOrder(int slot) { if(slot<0||slot>=orderBurgers.Length||!orderBurgers[slot].activeSelf)return false; orderBurgers[slot].SetActive(false); PendingOrders--; return true; }
        public float SideProgress => Mathf.Clamp01(elapsed / recipe.secondsPerSide);
        public GameObject grillPatty, pickupPatty, heldRaw, heldPattyTray, heldBurgerTray;
        public GameObject pickupTray;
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
                    case BurgerStep.Empty: return requireCarriedMeat?"01 / LẤY THỊT TỪ TỦ\nMở tủ thịt, lấy 1 phần rồi mang tới bếp nướng thật và nhấn E.":"01 / LẤY THỊT\nTới " + rawSourceName + " và nhấn E lấy một miếng thịt.";
                    case BurgerStep.RawHeld: return "02 / ĐẶT LÊN BẾP\nNhìn vào bếp nướng và nhấn E.";
                    case BurgerStep.FirstSide: return "03 / NƯỚNG MẶT 1\nChờ mặt đầu chín. Phải tự lật bằng E.";
                    case BurgerStep.FlipRequired: return "04 / LẬT THỊT\nMặt 1 đã chín! Nhìn bếp và nhấn E để lật.";
                    case BurgerStep.SecondSide: return "05 / NƯỚNG MẶT 2\nChờ mặt còn lại chín rồi chuyển ra khay.";
                    case BurgerStep.Cooked: return "06 / CHUYỂN RA KHAY\nNhấn E ở bếp để chuyển thịt chín ra khay trên bàn inox.";
                    case BurgerStep.TrayAtGrill: return "07 / CẦM KHAY THỊT\nTới bàn inox cạnh khu sơ chế và nhấn E để nhấc cả khay.";
                    case BurgerStep.TrayHeld: return "08 / ĐEM TỚI BÀN LẮP\nNhấn E tại thớt ở bàn chế biến để đặt khay.";
                    case BurgerStep.TrayOnTable: return "09 / THÊM VỎ BÁNH\nNhìn khay BÁNH và nhấn E để đặt đế bánh.";
                    case BurgerStep.Bun: return "10 / RAU ĐÃ SƠ CHẾ\nRửa rau ở bồn, thái tại thớt, cất lại tủ / kệ rồi nhấn E ở khay RAU.";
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
            if(pendingPlayerAction)return "Đang thao tác burger · Chờ hoàn tất trước khi làm bước tiếp theo";
            if(EmployeeOwns&&action!=BurgerAction.Order&&action!=BurgerAction.ClearOrder)
                return "Nhân viên đang dùng trạm bếp này · Chờ làm xong rồi tương tác";
            bool meatAtGrill=requireCarriedMeat&&action==BurgerAction.Grill&&Step==BurgerStep.Empty&&carry&&carry.Held&&carry.Held.IsRaw(IngredientKind.Beef);
            if(carry&&!carry.HandsFree&&!carry.BurgerInHands&&!meatAtGrill)return "Tay đang bận · Đặt món xuống trước";
            if (action == BurgerAction.ClearOrder) return customers ? "[E] Xem đơn đang chờ" : "[E] Dọn mâm thử nghiệm ở quầy";
            if (action == BurgerAction.RawPatty && Step == BurgerStep.Empty) return IngredientHint(IngredientKind.Beef,"[E] Lấy 1 miếng thịt sống");
            if (action == BurgerAction.Grill)
            {
                if(requireCarriedMeat&&Step==BurgerStep.Empty)return meatAtGrill?"[E] Đặt phần thịt đang cầm lên bếp nướng":"Lấy 1 phần thịt sống từ tủ rồi mang tới bếp này";
                if (Step == BurgerStep.RawHeld) return $"[E] Đặt thịt và nướng mặt 1 · {recipe.secondsPerSide:0} giây";
                if (Step == BurgerStep.FlipRequired) return "[E] Lật thịt để nướng mặt 2";
                if (Step == BurgerStep.Cooked) return "[E] Chuyển thịt chín ra khay trên bàn inox";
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

        string IngredientHint(IngredientKind kind,string available)
        {
            if(!inventory||inventory.BurgerSource(kind))return available;
            if(kind==IngredientKind.Lettuce&&inventory.Available(kind))return "Rau chưa sẵn sàng · Rửa ở bồn → thái tại thớt → đặt lại tủ / kệ bếp";
            return "Thiếu "+FoodInventory.Name(kind)+" · Bổ sung vào tủ / kệ bếp";
        }

        public bool TryAction(BurgerAction action, int orderSlot = -1)
        {
            var player=carry?carry.GetComponent<CookingPlayerAction>():null;
            if(pendingPlayerAction||!employeeAction&&player&&player.IsWorking){Tell("Hoàn tất hoặc dừng thao tác hiện tại trước khi làm bước tiếp theo.");return false;}
            if(EmployeeOwns&&!employeeAction){Tell("Nhân viên đang dùng trạm bếp này. Chờ làm xong rồi tương tác nhé.");return false;}
            var supplied=employeeAction?(actingEmployee?actingEmployee.Held:null):carry?carry.Held:null;
            bool placingMeat=requireCarriedMeat&&action==BurgerAction.Grill&&(Step==BurgerStep.Empty||Step==BurgerStep.RawHeld)&&supplied&&supplied.IsRaw(IngredientKind.Beef);
            if(requireCarriedMeat&&action==BurgerAction.RawPatty&&(!employeeAction||!supplied||!supplied.IsRaw(IngredientKind.Beef)))
            {Tell("Lấy phần thịt thật từ tủ thịt và mang tới bếp nướng.");return false;}
            if (!employeeAction && carry && !carry.HandsFree&&!carry.BurgerInHands&&!placingMeat) { Tell("Tay đang bận · Đặt món xuống trước khi làm burger."); return false; }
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
                    int destination=slot;
                    if(!employeeAction&&carry)return AnimateAction(action,()=>DeliverOrder(counter,destination),destination);
                    return DeliverOrder(counter,destination);
                }
                if (customers) { Tell(customers.OrderSummary); return false; }
                if (PendingOrders > 0)
                {
                    ClearOrderTrays();
                    return true;
                }
            }
            BurgerStep? next = null;
            if (placingMeat&&Step==BurgerStep.Empty)next=BurgerStep.FirstSide;
            else if (action == BurgerAction.RawPatty && Step == BurgerStep.Empty) next = BurgerStep.RawHeld;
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
            if(requireCarriedMeat&&action==BurgerAction.Grill&&Step==BurgerStep.RawHeld&&!placingMeat){Tell("Chưa có phần thịt thật để đặt lên bếp.");return false;}
            IngredientKind use = action == BurgerAction.RawPatty ? IngredientKind.Beef : action == BurgerAction.Bun ? IngredientKind.Bun : action == BurgerAction.Lettuce ? IngredientKind.Lettuce : action == BurgerAction.Sauce ? IngredientKind.Sauce : IngredientKind.None;
            if(requireCarriedMeat&&action==BurgerAction.RawPatty)use=IngredientKind.None;
            var source=ingredientSource;ingredientSource=null;
            if(inventory&&use!=IngredientKind.None)
            {
                source=inventory.BurgerSource(use,source);
                if(!source){Tell(IngredientHint(use,"Nguyên liệu đang được sử dụng."));return false;}
            }
            var expected=Step;var target=next.Value;bool fromEmployee=employeeAction;
            if(!fromEmployee&&carry)return AnimateAction(action,()=>CompleteAction(expected,target,use,source,false,placingMeat));
            return CompleteAction(expected,target,use,source,fromEmployee,placingMeat);
        }

        bool CompleteAction(BurgerStep expected,BurgerStep next,IngredientKind use,StockSlot source,bool fromEmployee,bool physicalMeat=false)
        {
            if(Step!=expected)return false;
            if(physicalMeat)
            {
                float cost=0;
                bool consumed=fromEmployee?actingEmployee&&actingEmployee.ConsumeCookingIngredient(IngredientKind.Beef,out cost):carry.ConsumeHeld(IngredientKind.Beef,out cost);
                if(!consumed){Tell("Phần thịt đang cầm đã thay đổi. Lấy thịt sống trước khi nướng.");return false;}
                inventory.day.ingredientCost+=cost;batchCost+=cost;
            }
            if(inventory&&use!=IngredientKind.None)
            {
                float old=inventory.day.ingredientCost;
                if(!inventory.Consume(use,source,true))return false;
                batchCost+=inventory.day.ingredientCost-old;
            }
            if(!fromEmployee)PlayerOwns=next!=BurgerStep.Empty;
            SetStep(next);
            if (next == BurgerStep.Lettuce && RestaurantAudio.Current)
            {
                var prepStation = FindObjectsByType<BurgerStation>(FindObjectsSortMode.None).FirstOrDefault(s => s.workflow == this && s.action == BurgerAction.Lettuce);
                RestaurantAudio.Current.PlayChopping(prepStation ? prepStation.transform.position : transform.position);
            }
            return true;
        }

        bool DeliverOrder(BurgerWorkflow counter,int slot)
        {
            if(Step!=BurgerStep.CompleteHeld||slot<0||slot>=counter.orderBurgers.Length||counter.orderBurgers[slot].activeSelf||MealService.Current&&!MealService.Current.CanPlace(slot,MealKind.Burger))
            {Tell("Mâm order đã thay đổi. Chọn mâm còn cần burger.");return false;}
            counter.orderBurgers[slot].SetActive(true);
            if(slot<counter.orderCosts.Length)counter.orderCosts[slot]=batchCost;
            batchCost=0;counter.PendingOrders++;counter.DeliveredCount++;
            SetStep(BurgerStep.Empty);
            Tell("Đã đặt burger lên mâm order. Có thể bắt đầu burger tiếp theo.");return true;
        }

        bool AnimateAction(BurgerAction action,System.Func<bool> complete,int orderSlot=-1)
        {
            var player=carry.GetComponent<CookingPlayerAction>();
            // Earlier prototype scenes have no humanoid cooking library. District 1 always requires it.
            if(gameObject.scene.name!="Restaurant_District1")
            {
                if(player)player.InitializeAnimation();
                if(!player||!player.library)return complete();
            }
            var lane=FindObjectsByType<CookingLane>(FindObjectsSortMode.None).FirstOrDefault(l=>l.workflow==this);
            var station=FindObjectsByType<BurgerStation>(FindObjectsSortMode.None).FirstOrDefault(s=>s.workflow==this&&s.action==action&&(action!=BurgerAction.Order||s.orderSlot==orderSlot));
            var point=(action==BurgerAction.Order||action==BurgerAction.RawPatty||action==BurgerAction.PickupTray)&&station?station.transform.position:lane?lane.MotionContact(action):station?station.transform.position:transform.position;
            var motion=action==BurgerAction.Grill?CookingTestAction.Grilling:action==BurgerAction.Sauce?CookingTestAction.Seasoning:
                action==BurgerAction.RawPatty||action==BurgerAction.PickupTray||action==BurgerAction.Workbench&&Step==BurgerStep.CompleteOnTable?CookingTestAction.SelfServing:CookingTestAction.Serving;
            pendingPlayerAction=true;
            bool started=player&&player.PlayAt(motion,point,action==BurgerAction.Grill?3.2f:action==BurgerAction.Sauce?3.5f:1.5f,success=>
            {
                pendingPlayerAction=false;
                if(success&&this&&gameObject.activeInHierarchy&&!EmployeeOwns)complete();
            });
            if(!started){pendingPlayerAction=false;Tell("Chưa thể thực hiện động tác. Cất dụng cụ và kiểm tra animation của nhân vật.");}
            return started;
        }

        void CancelPreparation()
        {
            if(pendingPlayerAction&&carry)carry.GetComponent<CookingPlayerAction>()?.Cancel();
            pendingPlayerAction=false;
        }
        void OnDisable()=>CancelPreparation();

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
            if (pickupTray) pickupTray.SetActive(Step <= BurgerStep.TrayAtGrill);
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
