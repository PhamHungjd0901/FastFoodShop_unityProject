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
        // Phụ bếp làm chung: đứng cạnh người giữ phiếu, phiếu đó nấu nhanh hơn (RestaurantTasks.AssistSpeed)
        public OrderTicket assisting;
        public bool AssistActive {get;private set;}
        public float assistReach=2.2f;
        // Tốc độ thao tác của người này: >1 khi phiếu đang làm có người phụ
        public float WorkSpeed=>tasks?tasks.AssistSpeed(currentTicket?currentTicket:makingFor):1;
        // Thanh tiến trình trên đầu: tên việc + phần trăm (-1 = không hiện thanh)
        public string TaskTitle {get;private set;}="";
        public float TaskProgress {get;private set;}=-1;
        float jobProgress=-1;
        bool delivering;GameObject deliveryBag;
        public Vector3 SavePosition=>delivering&&HomeDelivery.Current?HomeDelivery.Current.CourierStandby:transform.position;
        Transform progressRoot,progressFill;Renderer progressFillRenderer;
        CustomerActor receiving;
        CleaningSpot spot;
        ServingTray clearingTray;
        Transform trayTable;
        Vector3 trayPosition;
        Quaternion trayRotation;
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
                if(delivering)return activity;
                if(assisting&&HasLead(assisting))return AssistActive?"Phụ "+assisting.owner.displayName+" làm món":"Đi theo phụ "+assisting.owner.displayName;
                if(reporting)return "Vào vị trí";
                if(worker.Job==EmployeeJob.DeliverBurger||sideKind!=MealKind.None)return "Giao món";
                if(IsBusy)return role==StaffRole.Order?"Nhận order":role==StaffRole.Stock?"Tiếp nguyên liệu":role==StaffRole.Cleaning?"Dọn dẹp":role==StaffRole.Delivery?"Giao hàng":"Làm bếp";
                return role==StaffRole.Kitchen?"Bếp · Sẵn sàng":role==StaffRole.Order?"Order · Sẵn sàng":role==StaffRole.Cleaning?"Dọn dẹp · Sẵn sàng":role==StaffRole.Stock?"Kho · Sẵn sàng":role==StaffRole.Delivery?"Giao hàng · Chờ đơn":"Chờ phân công";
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
            {if(tasks.ClaimKitchen(this,out currentTicket,out currentLane)){BeginJob(Kitchen());return;}if(TryHelp())return;if(TryAssist())return;}
            else if(role==StaffRole.Order&&tasks.day.shop.IsOpen)
            {receiving=tasks.NextUnrecorded();if(receiving){receiving.orderReceiver=this;BeginJob(Receive());return;}}
            else if(role==StaffRole.Cleaning)
            {
                if (TryClearServingTray()) return;
                spot=tasks.cleaning.FirstOrDefault(c=>c.IsDirty&&!c.assigned&&!c.playerCleaning);
                if(spot){spot.assigned=this;BeginJob(Clean());return;}
            }
            else if(role==StaffRole.Stock&&tasks.FindStockJob(out stockSource,out stockTarget,true)){BeginJob(Stock());return;}
            else if(role==StaffRole.Delivery&&tasks.day.shop.IsOpen&&HomeDelivery.Current&&HomeDelivery.Current.ClaimCourier(this)){BeginJob(DeliverHome());return;}
            if (role != StaffRole.None && !tasks.staff.Any(s => s && s.role == StaffRole.Cleaning && !s.IsPaused) && TryClearServingTray()) return;
            ReportToWork();
        }

        bool TryClearServingTray()
        {
            clearingTray = OrderTrayService.Current ? OrderTrayService.Current.ClaimDirty(this) : null;
            if (!clearingTray) return false;
            BeginJob(ClearServingTray());
            return true;
        }

        IEnumerator ClearServingTray()
        {
            var tray = clearingTray;
            try
            {
                if (!tray || !tasks.day.customers.EnsureNavigation()) yield break;
                var agent = worker.motor.agent;
                if ((!agent.enabled || !agent.isOnNavMesh) && !worker.motor.Place(transform.position)) yield break;
                if (!OrderTrayService.TryApproach(tray.transform.position, agent, out var approach))
                {
                    activity = "Chưa có lối tới mâm đã dùng";
                    retry = Time.time + 4;
                    yield break;
                }
                yield return Walk(approach, "Tới bàn lấy mâm đã dùng");
                if (!arrived || !tray || tray.cleaner != this) yield break;
                trayTable = tray.surface;
                trayPosition = tray.transform.position;
                trayRotation = tray.transform.rotation;
                yield return worker.PerformCooking(CookingTestAction.SelfServing, .7f, trayPosition);
                tray.Carry(transform);
                var wash = FindObjectsByType<KitchenAppliance>(FindObjectsSortMode.None)
                    .Where(a => a.process == KitchenProcess.Wash && a.workPoint)
                    .OrderBy(a => (a.transform.position - transform.position).sqrMagnitude).FirstOrDefault();
                bool reachesSink = wash && OrderTrayService.TryApproach(wash.workPoint.position, agent, out _);
                Vector3 drop = new Vector3(tasks.day.customers.queues[0].x, .15f, 18.65f);
                if (reachesSink) OrderTrayService.TryApproach(wash.workPoint.position, agent, out drop);
                yield return Walk(drop, "Mang mâm về khu rửa");
                if (!arrived) yield break;
                if (reachesSink) yield return worker.PerformCooking(CookingTestAction.WashingLoop, 1.2f, wash.workPoint.position);
                if (OrderTrayService.Current) OrderTrayService.Current.ClearWashedTray(tray);
                clearingTray = null;
                activity = "Đã dọn mâm trên bàn";
            }
            finally { ReleaseServingTray(); }
        }

        void ReleaseServingTray()
        {
            if (!clearingTray) return;
            if (clearingTray.carrier == transform) clearingTray.SetDown(trayTable, trayPosition, trayRotation);
            clearingTray.cleaner = null;
            clearingTray = null;
            trayTable = null;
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
            RefreshTask();
            label.text=displayName+"\n"+(TaskTitle.Length>0?TaskTitle+"\n":"")+CompactStatus;
            if(!nameplateStyled)
            {
                label.fontSize=11;label.enableAutoSizing=false;label.richText=false;
                label.alignment=TMPro.TextAlignmentOptions.Bottom;label.overflowMode=TMPro.TextOverflowModes.Ellipsis;
                label.textWrappingMode=TMPro.TextWrappingModes.NoWrap;label.maxVisibleLines=3;
                label.rectTransform.sizeDelta=new Vector2(18,5.4f);label.transform.localScale=Vector3.one*.08f;
                label.outlineWidth=.15f;nameplateStyled=true;
            }
            label.transform.position=transform.position+Vector3.up*(worker.motor.agent.height+.55f);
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
            UpdateProgressBar(visible&&TaskProgress>=0,camera);
        }
        // ================= THANH TIẾN TRÌNH + TÊN VIỆC TRÊN ĐẦU =================
        static bool HasLead(OrderTicket ticket)=>ticket&&ticket.owner;
        void RefreshTask()
        {
            TaskTitle="";TaskProgress=-1;
            if(manuallyPaused&&!delivering)return;
            if(currentTicket){float speed=WorkSpeed;TaskTitle="Phiếu #"+currentTicket.number+" · Mâm "+(currentTicket.slot+1)+(speed>1.01f?" · nhanh x"+speed.ToString("0.0"):"");TaskProgress=tasks.TicketProgress(currentTicket);return;}
            if(assisting&&HasLead(assisting)){float speed=tasks.AssistSpeed(assisting);TaskTitle="Phụ phiếu #"+assisting.number+(speed>1.01f?" · nhanh x"+speed.ToString("0.0"):"");TaskProgress=tasks.TicketProgress(assisting);return;}
            if(makingFor){TaskTitle="Phụ "+(makingKind==MealKind.Fries?"khoai":"nước")+" · Mâm "+(makingFor.slot+1);TaskProgress=sideStation?sideStation.Progress:0;return;}
            if(delivering&&HomeDelivery.Current){TaskTitle="Giao tới "+HomeDelivery.Current.PlaceName;TaskProgress=Mathf.Max(0,jobProgress);return;}
            if(receiving){TaskTitle="Order mâm "+(receiving.slot+1);TaskProgress=Mathf.Max(0,jobProgress);return;}
            if(spot&&routine!=null){TaskTitle=spot.Title;TaskProgress=Mathf.Max(0,jobProgress);return;}
            if(stockSource&&routine!=null)TaskTitle="Tiếp hàng vào kho / bếp";
        }
        void UpdateProgressBar(bool show,Camera camera)
        {
            if(!show){if(progressRoot)progressRoot.gameObject.SetActive(false);return;}
            if(!progressRoot)
            {
                progressRoot=new GameObject("Thanh tiến trình").transform;progressRoot.SetParent(transform,false);
                Transform Bar(string name,Color color,float z)
                {
                    var quad=GameObject.CreatePrimitive(PrimitiveType.Quad);quad.name=name;Destroy(quad.GetComponent<Collider>());quad.layer=2;
                    quad.transform.SetParent(progressRoot,false);quad.transform.localPosition=new Vector3(0,0,z);
                    var r=quad.GetComponent<Renderer>();r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;r.receiveShadows=false;
                    var shader=Shader.Find("Universal Render Pipeline/Unlit");r.material=new Material(shader?shader:Shader.Find("Unlit/Color")){color=color};
                    return quad.transform;
                }
                Bar("Nền",new Color(.05f,.06f,.07f,1),0).localScale=new Vector3(.72f,.085f,1);
                progressFill=Bar("Phần đã làm",new Color(.25f,.85f,.35f),-.004f);progressFillRenderer=progressFill.GetComponent<Renderer>();
            }
            progressRoot.gameObject.SetActive(true);
            progressRoot.position=transform.position+Vector3.up*(worker.motor.agent.height+.22f);
            progressRoot.rotation=Quaternion.LookRotation(progressRoot.position-camera.transform.position);
            float p=Mathf.Clamp01(TaskProgress);
            progressFill.localScale=new Vector3(Mathf.Max(.001f,.68f*p),.055f,1);progressFill.localPosition=new Vector3(-.34f+.34f*p,0,-.004f);
            bool boosted=(currentTicket&&WorkSpeed>1.01f)||(assisting&&AssistActive);
            progressFillRenderer.material.color=boosted?new Color(1,.72f,.15f):new Color(.25f,.85f,.35f);
        }
        void OnDestroy(){if(progressRoot)foreach(var r in progressRoot.GetComponentsInChildren<Renderer>(true))if(r.material)Destroy(r.material);if(deliveryBag)Destroy(deliveryBag);}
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
            {activity="Đang nghe món và in phiếu";yield return Ready();for(float t=0;t<1.5f;t+=Time.deltaTime){jobProgress=t/1.5f*.6f;yield return Ready();yield return null;}jobProgress=.6f;yield return Walk(tasks.TicketApproach,"Tới máy in và đặt phiếu lên khay");yield return Ready();if(arrived&&receiving&&receiving.IsWaiting)tasks.ReceiveOrder(receiving);}
            else activity="Chưa tới được quầy order";
            if(receiving)receiving.orderReceiver=null;receiving=null;routine=null;retry=Time.time+1;jobProgress=-1;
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
        // ================= LÀM CHUNG: bếp rảnh vào phụ người đang giữ phiếu -> phiếu đó nấu nhanh hơn =================
        bool TicketWaiting=>tasks.tickets.Any(t=>t&&t.state==TicketState.Printed&&!t.owner&&t.customer&&!t.customer.leaving)&&tasks.lanes.Any(l=>l&&l.Available);
        int HelpersOf(OrderTicket ticket)=>tasks.staff.Count(s=>s&&s!=this&&s.assisting==ticket);
        bool TryAssist()
        {
            if(TicketWaiting)return false;
            var ticket=tasks.tickets.Where(t=>t&&t.state==TicketState.Cooking&&t.owner&&t.owner!=this&&!t.owner.IsPaused&&t.customer&&!t.customer.leaving&&HelpersOf(t)<tasks.maxAssistants)
                .OrderBy(HelpersOf).ThenBy(t=>t.number).FirstOrDefault();
            if(!ticket)return false;
            assisting=ticket;BeginJob(Assist());return true;
        }
        bool AssistLive(OrderTicket ticket)=>ticket&&assisting==ticket&&ticket.state==TicketState.Cooking&&ticket.owner&&ticket.owner!=this&&ticket.customer&&!ticket.customer.leaving&&role==StaffRole.Kitchen&&tasks.day.shop.IsOpen;
        bool AssistSpot(StaffMember lead,out Vector3 spot)
        {
            var t=lead.transform;
            foreach(var offset in new[]{t.right*.85f,-t.right*.85f,-t.forward*.9f+t.right*.5f,-t.forward*.9f-t.right*.5f})
            {
                if(!NavMesh.SamplePosition(t.position+offset,out var hit,.45f,NavMesh.AllAreas))continue;
                var gap=hit.position-t.position;gap.y=0;if(gap.magnitude<.5f)continue;
                spot=hit.position;return true;
            }
            spot=default;return false;
        }
        IEnumerator Assist()
        {
            var ticket=assisting;
            if(!AssistLive(ticket)){assisting=null;yield break;}
            worker.Say("Em vào phụ "+ticket.owner.displayName+" làm phiếu #"+ticket.number+" cho nhanh");
            float lost=0;
            while(AssistLive(ticket)&&!TicketWaiting)
            {
                yield return Ready();
                if(!AssistLive(ticket))break;
                var lead=ticket.owner;
                var gap=lead.transform.position-transform.position;gap.y=0;
                if(gap.magnitude>assistReach)
                {
                    AssistActive=false;worker.SetCookingMotion(null,worker.WorkContact);
                    activity="Đi theo phụ "+lead.displayName;
                    if(!AssistSpot(lead,out var target)){lost+=.5f;if(lost>10)break;yield return new WaitForSeconds(.5f);continue;}
                    yield return Walk(target,"Đi theo phụ "+lead.displayName);
                    if(!arrived){lost+=1;if(lost>10)break;yield return new WaitForSeconds(.5f);}
                    continue;
                }
                lost=0;AssistActive=true;activity="Phụ "+lead.displayName+" làm phiếu #"+ticket.number;
                if(lead.worker.WorkAnimation.HasValue)
                {
                    var contact=lead.worker.WorkContact;
                    if(!worker.WorkAnimation.HasValue||worker.WorkAnimation.Value!=lead.worker.WorkAnimation.Value)worker.SetCookingMotion(lead.worker.WorkAnimation.Value,contact);
                }
                else if(worker.WorkAnimation.HasValue)worker.SetCookingMotion(null,worker.WorkContact);
                else {var face=lead.transform.position-transform.position;face.y=0;if(face.sqrMagnitude>.01f)transform.rotation=Quaternion.RotateTowards(transform.rotation,Quaternion.LookRotation(face),180*.25f);}
                yield return new WaitForSeconds(.25f);
            }
            worker.SetCookingMotion(null,worker.WorkContact);
            AssistActive=false;assisting=null;routine=null;retry=Time.time+.5f;
            activity=TicketWaiting?"Có phiếu mới, em tự nhận làm":"Phụ xong, chờ việc tiếp";
        }
        // ================= GIAO HÀNG TẬN NƠI: lấy túi ở bàn giao hàng, đi bộ theo vỉa hè tới tận chỗ khách =================
        public float courierSpeed=3.6f;
        IEnumerator DeliverHome()
        {
            var orders=HomeDelivery.Current;
            if(!orders||!orders.IsCourier(this)){yield break;}
            delivering=true;jobProgress=0;
            yield return Walk(orders.CourierPickupStand,"Tới bàn giao hàng lấy túi");
            if(!arrived||!orders.IsCourier(this)||orders.State!=HomeDeliveryState.ReadyForPickup){string why=arrived?"Đơn đã có người khác giao":"Chưa tới được bàn giao hàng";EndDelivery(false);activity=why;retry=Time.time+4;yield break;}
            yield return Ready();
            if(!orders.CourierPickUp(this)){EndDelivery(false);activity="Đơn vừa đổi, chờ đơn khác";retry=Time.time+3;yield break;}
            deliveryBag=GameObject.CreatePrimitive(PrimitiveType.Cube);deliveryBag.name="Túi giao hàng";Destroy(deliveryBag.GetComponent<Collider>());deliveryBag.layer=2;
            deliveryBag.transform.SetParent(worker.hand,false);deliveryBag.transform.localPosition=new Vector3(0,-.12f,.05f);deliveryBag.transform.localScale=new Vector3(.28f,.3f,.18f);
            var bagShader=Shader.Find("Universal Render Pipeline/Lit");if(bagShader)deliveryBag.GetComponent<Renderer>().material=new Material(bagShader){color=new Color(.72f,.52f,.3f)};
            worker.Say("Em đi giao "+orders.MealName+" tới "+orders.PlaceName+" ạ");
            var route=orders.CourierRoute(transform.position,orders.Destination);
            float total=TownRoute.Length(route);
            yield return Travel(route,"Đang giao tới "+orders.PlaceName,d=>jobProgress=total>0?d/total:1,()=>orders.IsCourier(this)&&orders.State==HomeDeliveryState.Carrying);
            bool delivered=orders.IsCourier(this)&&orders.State==HomeDeliveryState.Carrying;
            if(delivered)orders.CourierDeliver(this);
            if(deliveryBag){var r=deliveryBag.GetComponent<Renderer>();if(r&&r.material)Destroy(r.material);Destroy(deliveryBag);}deliveryBag=null;
            jobProgress=1;
            var back=orders.CourierRoute(transform.position,orders.CourierStandby);
            yield return Travel(back,delivered?"Giao xong, đang về quán":"Đơn đã huỷ, đang về quán",null,null);
            EndDelivery(false);
            activity=delivered?"Đã giao xong, chờ đơn tiếp":"Đơn đã huỷ, chờ đơn khác";retry=Time.time+2;
        }
        // Đi theo các điểm trên vỉa hè (ngoài phố không có NavMesh): tắt agent, tự di chuyển, bật lại khi về quán
        IEnumerator Travel(System.Collections.Generic.List<Vector3> route,string text,System.Action<float> progress,System.Func<bool> keepGoing)
        {
            activity=text;var agent=worker.motor.agent;
            worker.SetCookingMotion(null,worker.WorkContact);worker.motor.Halt();
            if(agent.enabled)agent.enabled=false;
            float done=0;
            for(int i=1;i<route.Count;i++)
            {
                var from=Ground(route[i-1]);var to=Ground(route[i]);
                float length=Vector3.Distance(new Vector3(from.x,0,from.z),new Vector3(to.x,0,to.z));float along=0;
                while(along<length)
                {
                    if(keepGoing!=null&&!keepGoing()){worker.motor.externalSpeed=0;yield break;}
                    if(IsPaused){worker.motor.externalSpeed=0;yield return null;continue;}
                    along=Mathf.Min(length,along+courierSpeed*Time.deltaTime);
                    var p=Vector3.Lerp(from,to,length>0?along/length:1);p.y=Ground(p).y;transform.position=p;
                    var heading=to-from;heading.y=0;if(heading.sqrMagnitude>.001f)transform.rotation=Quaternion.RotateTowards(transform.rotation,Quaternion.LookRotation(heading),540*Time.deltaTime);
                    worker.motor.externalSpeed=courierSpeed;
                    progress?.Invoke(done+along);
                    yield return null;
                }
                done+=length;
            }
            worker.motor.externalSpeed=0;
        }
        Vector3 Ground(Vector3 p)
        {
            foreach(var hit in Physics.RaycastAll(new Vector3(p.x,p.y+2.5f,p.z),Vector3.down,5,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore).OrderBy(h=>h.distance))
                if(!hit.transform.IsChildOf(transform)&&hit.normal.y>.7f&&!hit.collider.GetComponentInParent<TownTraffic>()&&!hit.collider.GetComponentInParent<TownMotorbikes>())return new Vector3(p.x,hit.point.y,p.z);
            return new Vector3(p.x,.12f,p.z);
        }
        // Kết thúc chuyến giao (cả khi bị huỷ giữa đường): trả túi về bàn nếu chưa giao, đưa người về cạnh quán và bật lại NavMesh
        void EndDelivery(bool cancelled)
        {
            if(!delivering)return;delivering=false;jobProgress=-1;
            var orders=HomeDelivery.Current;
            if(orders)orders.ReleaseCourier(this);
            if(deliveryBag){var r=deliveryBag.GetComponent<Renderer>();if(r&&r.material)Destroy(r.material);Destroy(deliveryBag);}deliveryBag=null;
            worker.motor.externalSpeed=0;
            var agent=worker.motor.agent;
            if(!agent.enabled||!agent.isOnNavMesh)
            {
                var home=orders?orders.CourierStandby:transform.position;
                if(!worker.motor.Place(transform.position)){transform.position=home;worker.motor.Place(home);}
            }
            if(cancelled)activity="Đã dừng giao hàng";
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
                while(elapsed<5){yield return Ready();elapsed+=Time.deltaTime;jobProgress=elapsed/5;yield return null;}
                spot.Clean();motion.Stop();activity="Đã dọn sạch, tìm vị trí tiếp theo";
            }
            else activity="Chưa tới được chỗ bẩn";
            if(spot)spot.assigned=null;spot=null;routine=null;retry=Time.time+1;jobProgress=-1;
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
            ReleaseServingTray();
            worker.EndShift();
            if(MealService.Current)MealService.Current.CancelSide(this);
            if(currentLane)currentLane.cook=null;
            if(requeue&&currentTicket&&currentTicket.state!=TicketState.Cancelled)tasks.ReleaseTicket(currentTicket,currentLane);
            currentTicket=null;currentLane=null;worker.workflow=tasks.day.burger;worker.lane=null;worker.preferredOrderSlot=-1;
            makingFor=null;makingKind=MealKind.None;
            assisting=null;AssistActive=false;jobProgress=-1;
            EndDelivery(true);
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
