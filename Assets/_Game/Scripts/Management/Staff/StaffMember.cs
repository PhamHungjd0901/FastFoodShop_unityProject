using System.Collections;
using System.Linq;
using UnityEngine;
using UnityEngine.AI;
namespace FastFoodPrototype
{
    [DefaultExecutionOrder(40)]
    public sealed class StaffMember : MonoBehaviour
    {
        public string id,displayName="Lan";
        public string fixedDisplayName;
        public StaffRole openingRole;
        public RestaurantTasks tasks;
        public EmployeeWorker worker;
        public StaffRole role;
        public bool manuallyPaused,conversationPause;
        public bool IsPaused=>manuallyPaused||conversationPause;
        public bool IsBusy=>routine!=null||worker.IsBusy;
        public string activity="Sẵn sàng nhận việc";
        public OrderTicket currentTicket;
        public CookingLane currentLane;
        public SideDishStation sideStation;
        public MealKind sideKind;
        public float sideCost;
        public GameObject sideVisual;
        public bool sideSucceeded;
        // Đang làm khoai / nước cho phiếu nào (người giữ phiếu hoặc người phụ) -> để 2 người không làm trùng một món
        public OrderTicket makingFor;
        public MealKind makingKind;
        CustomerActor receiving;
        CleaningSpot spot;
        StockSlot stockSource,stockTarget;
        Coroutine routine;
        float retry;
        bool arrived;
        GameObject cleaningTool;
        bool reporting;
        Vector3 reportTarget;
        public float nameplateDistance=6;
        bool nameplateStyled;
        IngredientKind[] waitingIngredients=new IngredientKind[0];
        public IngredientKind[] WaitingIngredients
        {
            get
            {
                var kinds=worker&&worker.WaitingIngredient!=IngredientKind.None?new[]{worker.WaitingIngredient}:waitingIngredients;
                return tasks&&tasks.day.inventory?kinds.Where(kind=>!tasks.day.inventory.Available(kind)).ToArray():kinds;
            }
        }
        public string IngredientWaitStatus=>"Chờ "+string.Join(" + ",WaitingIngredients.Select(FoodInventory.Name));
        public void SetIngredientWait(params IngredientKind[] kinds){waitingIngredients=kinds??new IngredientKind[0];}
        public void ClearIngredientWait(){waitingIngredients=new IngredientKind[0];}
        public string CompactStatus
        {
            get
            {
                if(conversationPause)return "Đang nói chuyện";
                if(manuallyPaused)return "Tạm dừng";
                if(WaitingIngredients.Length>0)return IngredientWaitStatus;
                var text=((worker.IsBusy?worker.Status:activity)??"").ToLowerInvariant();
                if(text.Contains("thiếu")||text.Contains("chờ tiếp"))return "Thiếu hàng · "+GameBindings.Label(GameAction.StockOverview)+" xem kho";
                if(text.Contains("thớt")&&text.Contains("bận"))return "Chờ thớt trống";
                if(text.Contains("bị chặn")||text.Contains("bị chắn")||text.Contains("không có đường"))return "Chờ mở lối đi";
                if(worker.WorkAnimation.HasValue)
                {
                    switch(worker.WorkAnimation.Value)
                    {
                        case CookingTestAction.Grilling:return "Nướng thịt";
                        case CookingTestAction.CuttingLoop:case CookingTestAction.Cutting:return "Thái rau";
                        case CookingTestAction.WashingLoop:case CookingTestAction.Washing:return "Rửa rau";
                        case CookingTestAction.Pan:return "Chiên khoai";
                        case CookingTestAction.Pouring:case CookingTestAction.StirringLoop:return "Pha nước";
                        default:return "Làm món";
                    }
                }
                if(reporting)return "Vào vị trí";
                if(worker.Job==EmployeeJob.DeliverBurger||sideKind!=MealKind.None)return "Giao món";
                if(IsBusy)return role==StaffRole.Order?"Nhận order":role==StaffRole.Stock?"Tiếp nguyên liệu":role==StaffRole.Cleaning?"Dọn dẹp":"Làm bếp";
                return role==StaffRole.Kitchen?"Bếp · Sẵn sàng":role==StaffRole.Order?"Order · Sẵn sàng":role==StaffRole.Cleaning?"Dọn dẹp · Sẵn sàng":role==StaffRole.Stock?"Kho · Sẵn sàng":"Chờ phân công";
            }
        }
        void Start(){if(!tasks)tasks=RestaurantTasks.Current;tasks.Configure(this);}
        void Update()
        {
            worker.motor.paused=IsPaused;
            if(IsPaused&&worker.motor.agent.enabled&&worker.motor.agent.isOnNavMesh)worker.motor.agent.isStopped=true;
            if(!tasks||!tasks.day.ready||tasks.day.sleeping||IsPaused||routine!=null||worker.IsBusy||Time.time<retry)return;
            retry=Time.time+1;
            if(role==StaffRole.Kitchen&&tasks.day.shop.IsOpen)
            {if(tasks.ClaimKitchen(this,out currentTicket,out currentLane)){BeginJob(Kitchen());return;}if(TryHelp())return;}
            else if(role==StaffRole.Order&&tasks.day.shop.IsOpen)
            {receiving=tasks.NextUnrecorded();if(receiving){receiving.orderReceiver=this;BeginJob(Receive());return;}}
            else if(role==StaffRole.Cleaning)
            {spot=tasks.cleaning.FirstOrDefault(c=>c.IsDirty&&!c.assigned&&!c.playerCleaning);if(spot){spot.assigned=this;BeginJob(Clean());return;}}
            else if(role==StaffRole.Stock&&tasks.FindStockJob(out stockSource,out stockTarget,true)){BeginJob(Stock());return;}
            ReportToWork();
        }
        void BeginJob(IEnumerator job)
        {
            ClearIngredientWait();
            reporting=false;
            routine=StartCoroutine(RunJob(job));
        }
        IEnumerator RunJob(IEnumerator job)
        {
            // Store the coroutine handle before a job can finish synchronously on a failed path.
            yield return null;
            yield return job;
            routine=null;
        }
        void ReportToWork()
        {
            if(!tasks.day.shop.IsOpen || role==StaffRole.None)
            {if(reporting){worker.motor.Halt();reporting=false;}return;}
            var target=tasks.StandbyPoint(this);
            var agent=worker.motor.agent;
            if(!agent.enabled||!agent.isOnNavMesh)
                if(!worker.motor.Place(transform.position)){activity="Chưa tìm được lối vào vị trí làm việc";return;}
            if(!NavMesh.SamplePosition(target,out var hit,1.1f,NavMesh.AllAreas)){activity="Vị trí làm việc đang bị chặn";return;}
            target=hit.position;
            var delta=target-transform.position;delta.y=0;
            if(delta.sqrMagnitude<.4f*.4f)
            {
                if(reporting)worker.motor.Halt();reporting=false;
                activity="Đã vào vị trí "+RestaurantTasks.RoleName(role)+", đang chờ việc";
                if(role==StaffRole.Order)transform.rotation=Quaternion.LookRotation(Vector3.back);
                return;
            }
            if(reporting && Vector3.Distance(reportTarget,target)<.2f && agent.hasPath && !agent.isStopped)return;
            var path=new NavMeshPath();
            if(!agent.CalculatePath(target,path)||path.status!=NavMeshPathStatus.PathComplete)
            {reporting=false;activity="Không có đường tới vị trí làm việc, sẽ thử lại";return;}
            agent.SetPath(path);agent.isStopped=false;reportTarget=target;reporting=true;
            activity="Đang vào vị trí "+RestaurantTasks.RoleName(role);
        }
        void LateUpdate()
        {
            if(!worker||!worker.motor.label)return;
            var label=worker.motor.label;
            label.text=displayName+"\n"+CompactStatus;
            if(!nameplateStyled)
            {
                label.fontSize=11;label.enableAutoSizing=false;label.richText=false;
                label.alignment=TMPro.TextAlignmentOptions.Center;label.overflowMode=TMPro.TextOverflowModes.Ellipsis;
                label.textWrappingMode=TMPro.TextWrappingModes.NoWrap;label.maxVisibleLines=2;
                label.rectTransform.sizeDelta=new Vector2(18,3.6f);label.transform.localScale=Vector3.one*.08f;
                label.outlineWidth=.15f;nameplateStyled=true;
            }
            label.transform.position=transform.position+Vector3.up*(worker.motor.agent.height+.25f);
            var player=tasks.day.burger.carry.transform;
            var third=player.GetComponent<IUHThirdPerson>();var camera=third?third.followCamera:Camera.main;
            float distance=Vector3.Distance(player.position,transform.position);
            bool visible=camera&&distance<nameplateDistance&&!ControlsMenu.BlocksGameplay&&!StaffTaskUI.IsModal&&!tasks.day.computer.IsVisible;
            if(visible)
            {
                var view=camera.WorldToViewportPoint(label.transform.position);
                visible=view.z>0&&view.x>0&&view.x<1&&view.y>0&&view.y<1;
                if(visible)
                    foreach(var hit in Physics.RaycastAll(camera.transform.position,label.transform.position-camera.transform.position,view.z>0?Vector3.Distance(camera.transform.position,label.transform.position):0,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))
                        if(!hit.transform.IsChildOf(transform)&&!hit.transform.GetComponentInParent<FPSController>()){visible=false;break;}
            }
            label.enabled=visible;
            if(visible){label.color=new Color(1,1,1,1-Mathf.InverseLerp(nameplateDistance-1.5f,nameplateDistance,distance));label.transform.rotation=Quaternion.LookRotation(label.transform.position-camera.transform.position);}
        }
        public void SetRole(StaffRole value)
        {CancelWork();role=value;manuallyPaused=false;activity=role==StaffRole.None?"Đang chờ phân công":"Đã nhận vị trí "+RestaurantTasks.RoleName(role);worker.Say(activity);}
        public void SetPaused(bool value){manuallyPaused=value;worker.motor.paused=IsPaused;if(worker.IsBusy){if(value)worker.Pause();else worker.Resume();}}
        IEnumerator Ready(){while(IsPaused)yield return null;}
        IEnumerator Walk(Vector3 point,string text)
        {activity=text;yield return Ready();yield return worker.motor.WalkTo(point);arrived=worker.motor.Arrived;if(!arrived)activity=worker.motor.BlockedReason;}
        IEnumerator Receive()
        {
            if(!receiving||receiving.leaving){receiving=null;yield break;}
            yield return Walk(new Vector3(tasks.day.customers.queues[receiving.slot].x,.15f,18.65f),"Tới quầy nhận order");
            if(arrived&&receiving&&receiving.IsWaiting)
            {activity="Đang nghe món và in phiếu";yield return Ready();yield return new WaitForSeconds(1.5f);yield return Walk(tasks.TicketApproach,"Tới máy in và đặt phiếu lên khay");yield return Ready();if(arrived&&receiving&&receiving.IsWaiting)tasks.ReceiveOrder(receiving);}
            else activity="Chưa tới được quầy order";
            if(receiving)receiving.orderReceiver=null;receiving=null;routine=null;retry=Time.time+1;
        }
        IEnumerator Kitchen()
        {
            if(!currentTicket||!currentTicket.customer){FinishKitchen(false);yield break;}
            yield return Walk(tasks.TicketApproach,"Tới khay lấy phiếu #"+currentTicket.number);
            if(!arrived){FinishKitchen(false);yield break;}
            yield return Ready();if(!currentTicket||!currentLane||!currentTicket.customer||currentTicket.customer.leaving){FinishKitchen(false);yield break;}
            currentTicket.Carry(worker.hand);worker.workflow=currentLane.workflow;worker.lane=currentLane;
            bool burgerNeeded=currentTicket.customer.order.burger&&(!MealService.Current||!MealService.Current.Has(currentTicket.slot,MealKind.Burger));
            if(burgerNeeded&&currentLane.workflow.Step!=BurgerStep.CompleteOnTable)
            {
                if(!worker.Assign(EmployeeJob.MakeBurger)){FinishKitchen(false);yield break;}
                while(worker.IsBusy){if(IsPaused)worker.motor.paused=true;yield return null;}
                if(!worker.LastJobSucceeded){FinishKitchen(false);yield break;}
            }
            yield return Ready();
            if(!currentTicket||!currentTicket.customer||currentTicket.customer.leaving){FinishKitchen(false);yield break;}
            if(burgerNeeded){worker.preferredOrderSlot=currentTicket.slot;if(!worker.Assign(EmployeeJob.DeliverBurger)){FinishKitchen(false);yield break;}while(worker.IsBusy)yield return null;if(!worker.LastJobSucceeded){FinishKitchen(false);yield break;}}
            if(MealService.Current)
            for(int pass=0;pass<2;pass++) // vòng 2: người phụ làm hỏng thì tự làm nốt
            {
                foreach(var kind in new[]{MealKind.Fries,MealKind.Drink})
                {
                    if(!currentTicket||!currentTicket.customer){FinishKitchen(true);yield break;}
                    if(!currentTicket.customer.order.Wants(kind)||MealService.Current.Has(currentTicket.slot,kind)||OthersMaking(currentTicket,kind))continue; // đã có, hoặc đang có người phụ làm
                    makingFor=currentTicket;makingKind=kind;
                    yield return MealService.Current.Prepare(this,currentTicket,kind);
                    makingFor=null;makingKind=MealKind.None;
                    if(!sideSucceeded){MealService.Current.CancelSide(this);FinishKitchen(false);yield break;}
                }
                while(currentTicket&&OthersMaking(currentTicket,MealKind.None)){activity="Chờ người phụ làm xong món";yield return Ready();yield return null;}
            }
            FinishKitchen(true);
        }
        // ================= PHỤ BẾP: người bếp rảnh làm khoai / nước cho phiếu người khác đang nấu =================
        bool OthersMaking(OrderTicket ticket,MealKind kind)=>tasks.staff.Any(s=>s&&s!=this&&s.makingFor==ticket&&(kind==MealKind.None||s.makingKind==kind));
        bool TryHelp()
        {
            var meals=MealService.Current;if(!meals)return false;
            var stations=FindObjectsByType<SideDishStation>(FindObjectsSortMode.None);
            foreach(var ticket in tasks.tickets.Where(t=>t&&t.state==TicketState.Cooking&&t.owner&&t.owner!=this&&t.customer&&!t.customer.leaving).OrderBy(t=>t.number))
                foreach(var kind in new[]{MealKind.Drink,MealKind.Fries}) // người giữ phiếu làm khoai trước -> người phụ ưu tiên nước
                {
                    if(!ticket.customer.order.Wants(kind)||meals.Has(ticket.slot,kind)||OthersMaking(ticket,kind))continue;
                    if(!meals.HasIngredients(kind)||!stations.Any(s=>s.kind==kind&&!s.owner))continue; // thiếu hàng / máy bận -> khỏi phụ
                    makingFor=ticket;makingKind=kind;BeginJob(Help());return true;
                }
            return false;
        }
        IEnumerator Help()
        {
            var ticket=makingFor;var kind=makingKind;int slot=ticket.slot;string what=kind==MealKind.Fries?"khoai":"nước";
            worker.Say("Em phụ "+(ticket.owner?ticket.owner.displayName:"bếp")+" làm "+what+" mâm "+(slot+1));
            yield return MealService.Current.Prepare(this,ticket,kind);
            bool ok=sideSucceeded;if(!ok)MealService.Current.CancelSide(this);
            makingFor=null;makingKind=MealKind.None;routine=null;retry=Time.time+(ok?1:3);
            activity=ok?"Đã phụ giao "+what+" mâm "+(slot+1)+", chờ việc tiếp":"Chưa phụ được "+what+", sẽ thử lại";
        }
        void FinishKitchen(bool success)
        {
            var reason=WaitingIngredients.Length>0?IngredientWaitStatus:worker.Status;
            if(MealService.Current)MealService.Current.CancelSide(this);
            if(currentLane)currentLane.cook=null;
            if(currentTicket){if(success)tasks.FinishTicket(currentTicket);else tasks.ReleaseTicket(currentTicket,currentLane);}
            currentTicket=null;currentLane=null;worker.workflow=tasks.day.burger;worker.lane=null;worker.preferredOrderSlot=-1;routine=null;retry=Time.time+3;
            makingFor=null;makingKind=MealKind.None;
            activity=success?"Đã giao món, chờ phiếu tiếp theo":"Chưa làm xong: "+reason+" · Sẽ thử lại";
        }
        void EnsureCleaningTool()
        {
            if(cleaningTool)return;
            cleaningTool=new GameObject("Prototype cleaning tool");cleaningTool.transform.SetParent(worker.hand,false);
            var handle=GameObject.CreatePrimitive(PrimitiveType.Cylinder);handle.transform.SetParent(cleaningTool.transform,false);handle.transform.localScale=new Vector3(.025f,.48f,.025f);handle.transform.localPosition=new Vector3(0,-.15f,.1f);Destroy(handle.GetComponent<Collider>());
            var head=GameObject.CreatePrimitive(PrimitiveType.Cube);head.transform.SetParent(cleaningTool.transform,false);head.transform.localScale=new Vector3(.4f,.06f,.17f);head.transform.localPosition=new Vector3(0,-.65f,.1f);Destroy(head.GetComponent<Collider>());
            var mat=new Material(Shader.Find("Universal Render Pipeline/Lit"));mat.color=new Color(.2f,.65f,.7f);head.GetComponent<Renderer>().material=mat;
            foreach(var t in cleaningTool.GetComponentsInChildren<Transform>())t.gameObject.layer=2;
        }
        IEnumerator Clean()
        {
            yield return Walk(spot.approach,"Tới "+spot.Title.ToLowerInvariant());
            if(arrived&&spot.IsDirty)
            {
                var motion=GetComponent<CleaningMotion>();if(!motion)motion=gameObject.AddComponent<CleaningMotion>();
                var point=spot.transform.position;if(spot.kind==CleaningKind.Table)point.y=1.05f;else if(spot.kind==CleaningKind.Glass)point.y=1.4f;
                motion.Begin(spot.kind,point);activity=spot.Title;float elapsed=0;
                while(elapsed<5){yield return Ready();elapsed+=Time.deltaTime;yield return null;}
                spot.Clean();motion.Stop();activity="Đã dọn sạch, tìm vị trí tiếp theo";
            }
            else activity="Chưa tới được chỗ bẩn";
            if(spot)spot.assigned=null;spot=null;routine=null;retry=Time.time+1;
        }
        IEnumerator Stock()
        {
            activity="Nhận hàng và tiếp nguyên liệu";
            bool started=worker.AssignTransfer(stockSource,stockTarget);
            if(started)while(worker.IsBusy)yield return null;
            if(stockSource)stockSource.reserved=false;if(stockTarget)stockTarget.reserved=false;stockSource=null;stockTarget=null;
            bool success=started&&worker.LastJobSucceeded;
            activity=success?"Đã cất hàng, kiểm tra lượt tiếp theo":"Chưa thể tiếp hàng · Kiểm tra kho, ô bảo quản và lối đi";routine=null;retry=Time.time+(success?2:10);
        }
        public void CancelWork(bool requeue=true)
        {
            ClearIngredientWait();
            var cleaningMotion=GetComponent<CleaningMotion>();if(cleaningMotion)cleaningMotion.Stop();
            reporting=false;
            if(routine!=null)StopCoroutine(routine);routine=null;
            worker.EndShift();
            if(MealService.Current)MealService.Current.CancelSide(this);
            if(currentLane)currentLane.cook=null;
            if(requeue&&currentTicket&&currentTicket.state!=TicketState.Cancelled)tasks.ReleaseTicket(currentTicket,currentLane);
            currentTicket=null;currentLane=null;worker.workflow=tasks.day.burger;worker.lane=null;worker.preferredOrderSlot=-1;
            makingFor=null;makingKind=MealKind.None;
            if(receiving)receiving.orderReceiver=null;receiving=null;
            if(spot)spot.assigned=null;spot=null;
            if(stockSource)stockSource.reserved=false;if(stockTarget)stockTarget.reserved=false;stockSource=null;stockTarget=null;
            if(cleaningTool)cleaningTool.SetActive(false);activity="Sẵn sàng nhận việc";retry=Time.time+1;
        }
        public string Talk(int topic)
        {
            if(topic==0)return "Em phụ trách "+RestaurantTasks.RoleName(role)+". "+(IsBusy?"Đang làm: "+activity:"Hiện em đang chờ việc phù hợp.");
            if(topic==1)return tasks.day.inventory.Summary+". Nếu thiếu hàng ở tủ bếp, hãy phân người phụ trách kho để tiếp hàng từ kho sau.";
            if(topic==2)return "Order nhận món và in phiếu lên khay. Bếp lấy một phiếu, nấu rồi giao đúng mâm. Một người có thể làm lần lượt nhiều phiếu.";
            return "Em vẫn ổn. Khi quán đông, mình ưu tiên các phiếu đang chờ nhé. Anh/chị có thể đổi vị trí cho em bằng bảng "+GameBindings.Label(GameAction.StaffBoard)+".";
        }
    }
}
