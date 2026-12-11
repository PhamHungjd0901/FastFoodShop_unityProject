using System.Collections;
using System.Linq;
using UnityEngine;
namespace FastFoodPrototype
{
    public enum EmployeeJob { None, FetchBeef, FetchBun, FetchLettuce, FetchSauce, CookMeat, MakeBurger, DeliverBurger, TransferStock }
    public sealed class EmployeeWorker : MonoBehaviour
    {
        public ShopDay day; public NpcMotor motor; public Transform hand;
        public string displayName="Lan";
        public BurgerWorkflow workflow;
        public CookingLane lane;
        public int preferredOrderSlot=-1;
        public bool LastJobSucceeded {get;private set;}
        public IngredientKind WaitingIngredient {get;private set;}
        BurgerWorkflow Flow=>workflow?workflow:day.burger;
        StockSlot transferSource,transferTarget;
        BurgerWorkflow ownedFlow;
        bool ownsWorkflow;
        public GameObject sourceAsset, rawVisual, trayVisual, burgerVisual;
        public string Status {get;private set;}="Lan: Sẵn sàng nhận việc";
        public EmployeeJob Job {get;private set;}
        public bool IsBusy => Job!=EmployeeJob.None;
        public bool IsPaused => motor.paused;
        public CookingTestAction? WorkAnimation {get;private set;}
        public Vector3 WorkContact {get;private set;}
        public void SetCookingMotion(CookingTestAction? action,Vector3 point)
        {
            WorkAnimation=action;WorkContact=point;
            if(!action.HasValue){var animation=GetComponent<CookingNpcAnimation>();if(animation)animation.ReleaseWorkstation();}
            if(action.HasValue&&!motor.IsMoving)
            {
                var d=point-transform.position;d.y=0;if(d.sqrMagnitude>.01f)transform.rotation=Quaternion.LookRotation(d);
                var member=GetComponent<StaffMember>();
                if(member&&member.currentTicket&&member.currentTicket.paper&&member.currentTicket.paper.transform.IsChildOf(hand))
                {
                    var paperPoint=member.tasks.ticketTray.position+Vector3.right*(member.currentTicket.slot-1)*.28f;
                    if(lane&&lane.fittedCookingContacts){paperPoint=lane.MotionContact(BurgerAction.Workbench)+Vector3.right*.42f;paperPoint.y=lane.workSurface.position.y-.035f;}
                    member.currentTicket.Place(member.tasks.transform,paperPoint);
                }
            }
        }
        public IEnumerator PerformCooking(CookingTestAction action,float duration,Vector3 point)
        {
            if(!GetComponent<CookingNpcAnimation>())yield break;
            duration=Mathf.Max(duration*1.6f,2.4f);
            SetCookingMotion(action,point);float elapsed=0;
            var facing=point-transform.position;facing.y=0;if(facing.sqrMagnitude>.01f)transform.rotation=Quaternion.LookRotation(facing);
            while(elapsed<duration){yield return WaitReady();elapsed+=Time.deltaTime*WorkSpeed;yield return null;}
            SetCookingMotion(null,WorkContact);
        }
        // >1 khi có người phụ: thao tác nấu ngắn lại (xem RestaurantTasks.AssistSpeed)
        float WorkSpeed{get{var member=GetComponent<StaffMember>();return member?member.WorkSpeed:1;}}
        public int CompletedJobs {get;private set;}
        public StockItem Held {get;private set;}
        public StockSlot Origin {get;private set;}
        bool cookingPortion;
        public bool TakeCookingIngredient(StockSlot source,IngredientKind kind)
        {
            if(Held||!source||!source.item||!source.item.IsRaw(kind))return false;
            var item=source.TakeOne();if(!item)return false;
            Held=item;Origin=source;cookingPortion=true;AttachHeld();return true;
        }
        public bool ConsumeCookingIngredient(IngredientKind kind,out float cost)
        {
            cost=0;if(!Held||!Held.IsRaw(kind))return false;
            cost=Held.portionCost;Held.units--;
            if(Held.units==0){var empty=ReleaseStock();empty.gameObject.SetActive(false);Destroy(empty.gameObject);}
            return true;
        }
        public void ReturnCookingIngredient(){if(cookingPortion)ReturnStock();}
        // Ownership is local to this employee; a shared workflow can belong to another cook.
        public bool IsCarryingPreparedFood => ownsWorkflow && ownedFlow && ownedFlow.EmployeeOwns
            && (ownedFlow.Step == BurgerStep.RawHeld || ownedFlow.Step == BurgerStep.TrayHeld || ownedFlow.Step == BurgerStep.CompleteHeld);
        Coroutine routine; bool failed; StockSlot destination;
        [Min(.1f)] public float resourceWaitSeconds=45,stationWaitSeconds=20;
        KitchenWorkPoint preparationSite;
        StockSlot preparationIngredient;
        public KitchenWorkPoint PreparationSite => preparationSite;
        void Start(){day.customers.EnsureNavigation();motor.Place(transform.position);}
        void LateUpdate()
        {
            bool owns=ownsWorkflow&&ownedFlow&&ownedFlow.EmployeeOwns;
            rawVisual.SetActive(owns&&Flow.Step==BurgerStep.RawHeld&&!Held);
            trayVisual.SetActive(owns&&Flow.Step==BurgerStep.TrayHeld);
            burgerVisual.SetActive(owns&&Flow.Step==BurgerStep.CompleteHeld);
            motor.label.text=Status;
        }
        public void Say(string message){Status=displayName+": "+message;day.hud.NotifyBackground(Status);}
        public bool Assign(EmployeeJob job)
        {
            if(day.sleeping||day.placement.IsPlacing){Say("Đợi sửa quán / nghỉ xong rồi giao việc nhé.");return false;}
            if(IsBusy){Say(IsPaused?"Em đang dừng. Nói tiếp tục để làm nốt việc.":"Em đang làm việc trước, chờ em xong nhé.");return false;}
            if(job==EmployeeJob.None)return false;
            if(job>=EmployeeJob.CookMeat&&job<=EmployeeJob.DeliverBurger)
            {if(!Flow.ClaimEmployee()){Say("Trạm đang bận hoặc món đang được cầm. Đặt xuống trước nhé.");return false;}ownsWorkflow=true;ownedFlow=Flow;}
            if(!day.customers.EnsureNavigation()||!motor.Place(transform.position)){ReleaseWorkflow();Say("Lối đi bị chặn. Dọn đường tới bếp giúp em.");return false;}
            WaitingIngredient=IngredientKind.None;var member=GetComponent<StaffMember>();if(member)member.ClearIngredientWait();
            Job=job;failed=false;LastJobSucceeded=false;motor.paused=false;routine=StartCoroutine(Work());return true;
        }
        public bool AssignTransfer(StockSlot source,StockSlot target){if(IsBusy||!source||!source.item||!target)return false;transferSource=source;transferTarget=target;return Assign(EmployeeJob.TransferStock);}
        public void Pause(){if(!IsBusy){Say("Em chưa có việc. Hãy giao việc nhé.");return;}motor.paused=true;if(motor.agent.enabled&&motor.agent.isOnNavMesh){motor.agent.isStopped=true;motor.agent.velocity=Vector3.zero;}Say("Em dừng tại đây. Nói tiếp tục để làm nốt.");}
        public void Resume(){if(!IsBusy){Say("Em đang rảnh, hãy giao việc nhé.");return;}motor.paused=false;Say("Em tiếp tục việc đang làm.");}
        IEnumerator WaitReady(){while(motor.paused)yield return null;}
        IEnumerator Travel(Vector3 target,string message,bool precise=false)
        {
            SetCookingMotion(null,WorkContact);
            Status=displayName+": "+message;yield return WaitReady();yield return motor.WalkTo(target,precise);
            if(!motor.Arrived)Fail(string.IsNullOrEmpty(motor.BlockedReason)?"Không tới được chỗ làm. Kiểm tra lối đi nhé.":motor.BlockedReason);
        }
        void Fail(string why){failed=true;Say(why);}
        bool Act(BurgerAction action,int slot=-1){if(Flow.TryEmployeeAction(action,slot,this))return true;Fail("Chưa làm tiếp được. Kiểm tra nguyên liệu và mâm trống nhé.");return false;}
        Vector3 Prep(float x)=>new Vector3(x,.1f,18.9f);
        Vector3 Contact(BurgerAction action)
        {
            if(lane&&lane.fittedCookingContacts)return lane.MotionContact(action);
            var flow=Flow;
            var visual=action==BurgerAction.Grill?flow.grillPatty:flow.assemblyTray;
            return visual?visual.transform.position:transform.position+transform.forward*.5f+Vector3.up;
        }
        IEnumerator Work()
        {
            try
            {
                if(Job==EmployeeJob.TransferStock)yield return Transfer();
                else if(Job<=EmployeeJob.FetchSauce)yield return Fetch();
                else if(Job==EmployeeJob.DeliverBurger)yield return Deliver();
                else yield return Cook(Job==EmployeeJob.MakeBurger);
                if(!failed){CompletedJobs++;Say(Job==EmployeeJob.CookMeat?"Thịt chín cả hai mặt, em để ở khay cạnh bếp.":Job==EmployeeJob.MakeBurger?"Burger xong trên bàn. Nói giao burger để em mang ra quầy.":Job==EmployeeJob.DeliverBurger?"Em đã đặt burger đúng mâm ở quầy.":"Em đã mang nguyên liệu tới bàn bếp.");}
            }
            finally
            {
                SetCookingMotion(null,WorkContact);
                ReleasePreparation();
                if (cookingPortion) ReturnCookingIngredient();
                LastJobSucceeded = !failed;
                ReleaseWorkflow();
                Job = EmployeeJob.None;
                motor.paused = false;
                motor.Halt();
                routine = null;
            }
        }
        IEnumerator Cook(bool assemble)
        {
            var flow=Flow;
            if (lane && (flow.Step == BurgerStep.FirstSide || flow.Step == BurgerStep.SecondSide))
            {
                yield return Travel(lane.Approach(BurgerAction.Grill), "Quay lại lò nướng để tiếp tục", lane.fittedCookingContacts);
                if (failed) yield break;
            }
            while(!failed)
            {
                yield return WaitReady();var step=flow.Step;
                if(!assemble&&step>=BurgerStep.TrayAtGrill){if(step!=BurgerStep.TrayAtGrill)Fail("Thịt đã qua bước nướng. Giao em làm burger hoặc giao món nhé.");yield break;}
                if(step==BurgerStep.CompleteOnTable)yield break;
                if(step==BurgerStep.CompleteHeld){Fail("Cần đặt burger xuống trước.");yield break;}
                if(step==BurgerStep.FirstSide||step==BurgerStep.SecondSide){SetCookingMotion(CookingTestAction.Grilling,Contact(BurgerAction.Grill));Status=displayName+": Đang nướng "+(step==BurgerStep.FirstSide?"mặt 1":"mặt 2");yield return null;continue;}
                WorkAnimation=null;
                BurgerAction action;Vector3 point;
                switch(step)
                {
                    case BurgerStep.Empty:action=BurgerAction.RawPatty;point=Prep(-5.7f);break;
                    case BurgerStep.RawHeld:case BurgerStep.FlipRequired:case BurgerStep.Cooked:action=BurgerAction.Grill;point=Prep(-5);break;
                    case BurgerStep.TrayAtGrill:action=BurgerAction.PickupTray;point=Prep(-4.15f);break;
                    case BurgerStep.TrayHeld:case BurgerStep.Sauce:action=BurgerAction.Workbench;point=Prep(-2.6f);break;
                    case BurgerStep.TrayOnTable:action=BurgerAction.Bun;point=Prep(-.9f);break;
                    case BurgerStep.Bun:action=BurgerAction.Lettuce;point=Prep(-.15f);break;
                    case BurgerStep.Lettuce:action=BurgerAction.Patty;point=Prep(-2.6f);break;
                    default:action=BurgerAction.Sauce;point=Prep(.6f);break;
                }
                StockSlot ingredient=null;
                var kind=action==BurgerAction.RawPatty?IngredientKind.Beef:action==BurgerAction.Bun?IngredientKind.Bun:action==BurgerAction.Lettuce?IngredientKind.Lettuce:action==BurgerAction.Sauce?IngredientKind.Sauce:IngredientKind.None;
                if(RestaurantTasks.Current&&kind!=IngredientKind.None)
                {
                    float waiting=0;
                    while(!(ingredient=RestaurantTasks.Current.IngredientSource(kind)))
                    {
                        WaitingIngredient=kind;
                        SetCookingMotion(null,WorkContact);Say("Chờ tiếp "+FoodInventory.Name(kind)+" vào tủ / kệ bếp; món đang làm được giữ lại.");
                        while(waiting<resourceWaitSeconds&&!RestaurantTasks.Current.IngredientSource(kind))
                        {yield return WaitReady();yield return new WaitForSeconds(.25f);if(!IsPaused)waiting+=.25f;}
                        if(!RestaurantTasks.Current.IngredientSource(kind)){Fail("Thiếu "+FoodInventory.Name(kind)+". Đã trả phiếu để làm tiếp khi có hàng.");yield break;}
                    }
                    WaitingIngredient=IngredientKind.None;
                    yield return Travel(RestaurantTasks.Current.StockApproach(ingredient),"Đi lấy "+FoodInventory.Name(kind)+" từ tủ / kệ");if(failed)yield break;
                    if(ingredient.fridge){ingredient.fridge.SetOpen(true);yield return new WaitForSeconds(.7f);}
                    if(action==BurgerAction.RawPatty&&flow.requireCarriedMeat)
                    {
                        if(!TakeCookingIngredient(ingredient,IngredientKind.Beef)){Fail("Chưa lấy được phần thịt từ tủ.");yield break;}
                        if(ingredient.fridge)ingredient.fridge.SetOpen(false);
                        ingredient=null;
                    }
                }
                if(lane)point=lane.Approach(action);
                if(action==BurgerAction.Lettuce)yield return WaitForPreparationBoard();
                if(failed)yield break;
                yield return Travel(point,step==BurgerStep.FlipRequired?"Tới lật thịt nướng mặt 2":"Tới trạm "+action,lane&&lane.fittedCookingContacts);
                if(ingredient&&ingredient.fridge)ingredient.fridge.SetOpen(false);
                if(failed)yield break;yield return WaitReady();
                if(action==BurgerAction.Lettuce)yield return WaitForPreparationBoard();
                if(failed)yield break;
                var surface=Contact(action);
                if(action==BurgerAction.Lettuce)
                {
                    yield return PrepareLettuce(ingredient,surface);if(failed)yield break;
                    yield return PerformCooking(CookingTestAction.Serving,1.2f,surface);
                }
                else if(action==BurgerAction.Sauce)yield return PerformCooking(CookingTestAction.Seasoning,1.2f,surface);
                else if(action==BurgerAction.Grill&&step==BurgerStep.FlipRequired)yield return PerformCooking(CookingTestAction.Grilling,1.1f,surface);
                else if(action==BurgerAction.Grill&&step==BurgerStep.Cooked||action==BurgerAction.Patty)yield return PerformCooking(CookingTestAction.Serving,1.2f,surface);
                else if(action==BurgerAction.Bun||action==BurgerAction.Workbench)yield return PerformCooking(step==BurgerStep.Sauce?CookingTestAction.SelfServing:CookingTestAction.Serving,.8f,surface);
                else if(action==BurgerAction.RawPatty||action==BurgerAction.PickupTray)yield return PerformCooking(CookingTestAction.SelfServing,.8f,surface);
                if(preparationIngredient){preparationIngredient.reserved=false;preparationIngredient=null;}
                flow.ingredientSource=ingredient;if(!Act(action))yield break;
                ReleasePreparation();
                yield return new WaitForSeconds(.45f/WorkSpeed);
            }
        }
        IEnumerator WaitForPreparationBoard()
        {
            var site=lane?lane.prepSite:null;if(!site)yield break;
            var board=site.GetComponentInParent<KitchenAppliance>();float waiting=0;
            while((board&&board.Item)||site.IsOccupiedByOther(this))
            {
                SetCookingMotion(null,WorkContact);Status=displayName+": Thớt đang bận, chờ người dùng lấy món / rời thớt";
                yield return WaitReady();waiting+=Time.deltaTime;
                if(waiting>=stationWaitSeconds){Fail("Thớt đang bận. Đã trả phiếu; giữ món dở để làm tiếp.");yield break;}
                yield return null;
            }
            if(site.TryClaim(this))preparationSite=site;else Fail("Thớt vừa được người khác giữ chỗ. Sẽ thử lại.");
        }
        IEnumerator PrepareLettuce(StockSlot source,Vector3 surface)
        {
            if(!source||!source.item||source.reserved){Fail("Rau đã được người khác lấy. Chờ tiếp rau rồi làm tiếp.");yield break;}
            var item=source.item;
            if(item.ReadyForBurger)yield break;
            var animation=GetComponent<CookingNpcAnimation>();
            if(!animation||!animation.library||!animation.library.Find(CookingTestAction.WashingLoop)?.clip||!animation.library.Find(CookingTestAction.CuttingLoop)?.clip)
            {Fail("Thiếu animation rửa / thái rau. Chưa thể hoàn tất burger.");yield break;}
            preparationIngredient=source;source.reserved=true;
            if(!item.washed)
            {
                yield return PerformCooking(CookingTestAction.WashingLoop,1.2f,surface);
                if(source.item!=item){Fail("Rau sơ chế đã thay đổi.");yield break;}
                // A partially prepared stock item remains valid when a job is interrupted or saved.
                item.washed=true;item.processed=false;item.visualState=0;
            }
            if(!item.ReadyForBurger)
            {
                yield return PerformCooking(CookingTestAction.CuttingLoop,1.6f,surface);
                if(source.item!=item){Fail("Rau sơ chế đã thay đổi.");yield break;}
                item.processed=true;item.visualState=2;item.ReplaceVisual(item.cutVisual);
            }
        }
        void ReleasePreparation()
        {
            if(preparationSite)preparationSite.Release(this);preparationSite=null;
            if(preparationIngredient)preparationIngredient.reserved=false;preparationIngredient=null;
        }
        IEnumerator Deliver()
        {
            if(Flow.Step!=BurgerStep.CompleteOnTable){Fail("Chưa có burger hoàn chỉnh trên bàn. Hãy bảo em làm burger trước.");yield break;}
            int slot=preferredOrderSlot;
            if(slot<0)for(int i=0;i<day.customers.actors.Length;i++)if(day.customers.actors[i]&&day.customers.actors[i].IsWaiting&&!day.burger.orderBurgers[i].activeSelf){slot=i;break;}
            if(slot<0)slot=System.Array.FindIndex(day.burger.orderBurgers,g=>!g.activeSelf);
            if(slot<0){Fail("Các mâm đã đầy, chờ khách lấy món nhé.");yield break;}
            yield return Travel(lane?lane.Approach(BurgerAction.Workbench):Prep(-2.6f),"Tới lấy burger hoàn chỉnh");if(failed)yield break;
            yield return WaitReady();if(!Act(BurgerAction.Workbench))yield break;
            yield return Travel(new Vector3(day.customers.queues[slot].x,.1f,18.65f),"Mang burger tới mâm "+(slot+1));if(failed)yield break;
            yield return WaitReady();
            if (OrderTrayService.Current && OrderTrayService.Current.CounterContact(slot, out var contact))
                yield return PerformCooking(CookingTestAction.Serving, .8f, contact);
            Act(BurgerAction.Order,slot);
        }
        IEnumerator Fetch()
        {
            var kind=Job==EmployeeJob.FetchBeef?IngredientKind.Beef:Job==EmployeeJob.FetchBun?IngredientKind.Bun:Job==EmployeeJob.FetchLettuce?IngredientKind.Lettuce:IngredientKind.Sauce;
            var source=day.inventory.StoredSlots.FirstOrDefault(s=>s.item.ingredient==kind&&!s.reserved);
            destination=FindObjectsByType<StockSlot>(FindObjectsSortMode.None).Where(s=>s.storage==SlotStorage.Worktop&&!s.item&&!s.reserved&&!day.delivery.receivingSlots.Contains(s)&&s.transform.position.z>10&&s.transform.position.z<22).OrderBy(s=>Vector3.Distance(s.transform.position,Prep(-2.6f))).FirstOrDefault();
            if(!source||!destination){Fail(!source?"Trong kho hết "+FoodInventory.Name(kind):"Cần một ô trống trên bàn bếp.");yield break;}
            destination.reserved=true;
            Vector3 approach=source.transform.position;approach.y=.1f;
            if(source.fridge)approach+=Vector3.right*1.35f;else approach+=Vector3.back*1.1f;
            yield return Travel(approach,"Tới lấy "+FoodInventory.Name(kind));if(failed){destination.reserved=false;yield break;}
            if(source.fridge){source.fridge.SetOpen(true);yield return new WaitForSeconds(.7f);}
            yield return WaitReady();
            if(!source.item||source.reserved){destination.reserved=false;Fail("Nguyên liệu đã được lấy rồi.");yield break;}
            Origin=source;Held=source.item;source.item=null;source.reserved=true;AttachHeld();
            if(source.fridge)source.fridge.SetOpen(false);
            Vector3 drop=destination.transform.position;drop.y=.1f;drop+=Vector3.back*1.1f;
            yield return Travel(drop,"Mang "+FoodInventory.Name(kind)+" tới bàn bếp");if(failed){ReturnStock();yield break;}
            yield return WaitReady();
            if(destination.item){Fail("Ô bàn vừa bị chiếm, em trả nguyên liệu về kho.");ReturnStock();yield break;}
            var stock=ReleaseStock();destination.Put(stock);destination.reserved=false;destination=null;
        }
        IEnumerator Transfer()
        {
            var source=transferSource;destination=transferTarget;
            if(!source||!source.item||!destination||destination.item){Fail("Ô hàng vừa thay đổi.");yield break;}
            var tasks=RestaurantTasks.Current;
            yield return Travel(tasks.StockApproach(source),"Tới nhận gói hàng");if(failed)yield break;
            if(source.fridge){source.fridge.SetOpen(true);yield return new WaitForSeconds(.7f);}
            yield return WaitReady();if(!source.item){Fail("Hàng đã được lấy.");yield break;}
            Origin=source;Held=source.item;source.item=null;source.reserved=true;AttachHeld();if(source.fridge)source.fridge.SetOpen(false);
            yield return Travel(tasks.StockApproach(destination),StockArea.IsWarehouse(destination)?"Mang hàng vào kho sau":"Tiếp hàng ra tủ / kệ bếp");
            if(failed){ReturnStock();yield break;}yield return WaitReady();
            if(destination.fridge){destination.fridge.SetOpen(true);yield return new WaitForSeconds(.7f);}
            if(destination.item){Fail("Ô đích đã có hàng.");ReturnStock();yield break;}
            var target=destination;target.Put(ReleaseStock());if(target.fridge)target.fridge.SetOpen(false);destination=null;transferSource=transferTarget=null;
        }
        void AttachHeld(){var body=Held.GetComponent<Rigidbody>();if(body){body.linearVelocity=Vector3.zero;body.angularVelocity=Vector3.zero;body.isKinematic=true;body.useGravity=false;}foreach(var c in Held.GetComponentsInChildren<Collider>(true))c.enabled=false;Held.transform.SetParent(hand,false);Held.transform.localPosition=Vector3.zero;Held.transform.localRotation=Quaternion.identity;SetLayer(Held.gameObject,2);}
        static void SetLayer(GameObject go,int layer){foreach(var t in go.GetComponentsInChildren<Transform>(true))t.gameObject.layer=layer;}
        StockItem ReleaseStock(){var stock=Held;Held=null;if(Origin&&!cookingPortion)Origin.reserved=false;Origin=null;cookingPortion=false;if(stock)SetLayer(stock.gameObject,0);return stock;}
        void ReturnStock(){if(Held){var origin=Origin;var stock=ReleaseStock();if(origin&&origin.HasRoomFor(stock))origin.Put(stock);else{stock.transform.SetParent(null,true);stock.transform.position=transform.position+Vector3.up;DroppedItem.PreparePhysics(stock.gameObject);var dropped=stock.GetComponent<DroppedItem>();if(!dropped)dropped=stock.gameObject.AddComponent<DroppedItem>();dropped.stock=stock;dropped.enabled=true;}}if(destination)destination.reserved=false;destination=null;}
        public void RestoreHeld(StockItem value,StockSlot origin){Held=value;Origin=origin;cookingPortion=origin&&origin.item&&origin.item!=value;if(origin&&!cookingPortion)origin.reserved=true;AttachHeld();ReturnStock();}
        void ReleaseWorkflow(){if(ownsWorkflow&&ownedFlow)ownedFlow.ReleaseEmployee();ownsWorkflow=false;ownedFlow=null;}
        public void EndShift(){WaitingIngredient=IngredientKind.None;failed=true;LastJobSucceeded=false;if(routine!=null)StopCoroutine(routine);routine=null;SetCookingMotion(null,WorkContact);ReleasePreparation();ReturnStock();ReleaseWorkflow();if(transferSource)transferSource.reserved=false;if(transferTarget)transferTarget.reserved=false;transferSource=transferTarget=null;Job=EmployeeJob.None;motor.paused=false;motor.Halt();Status=displayName+": Sẵn sàng nhận việc";}
    }
}
