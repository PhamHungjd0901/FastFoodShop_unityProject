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
        CustomerActor receiving;
        CleaningSpot spot;
        StockSlot stockSource,stockTarget;
        Coroutine routine;
        float retry;
        bool arrived;
        GameObject cleaningTool;
        bool reporting;
        Vector3 reportTarget;
        void Start(){if(!tasks)tasks=RestaurantTasks.Current;tasks.Configure(this);}
        void Update()
        {
            worker.motor.paused=IsPaused;
            if(IsPaused&&worker.motor.agent.enabled&&worker.motor.agent.isOnNavMesh)worker.motor.agent.isStopped=true;
            if(!tasks||!tasks.day.ready||tasks.day.sleeping||IsPaused||routine!=null||worker.IsBusy||Time.time<retry)return;
            retry=Time.time+1;
            if(role==StaffRole.Kitchen&&tasks.day.shop.IsOpen)
            {if(tasks.ClaimKitchen(this,out currentTicket,out currentLane)){BeginJob(Kitchen());return;}}
            else if(role==StaffRole.Order&&tasks.day.shop.IsOpen)
            {receiving=tasks.NextUnrecorded();if(receiving){receiving.orderReceiver=this;BeginJob(Receive());return;}}
            else if(role==StaffRole.Cleaning)
            {spot=tasks.cleaning.FirstOrDefault(c=>c.IsDirty&&!c.assigned&&!c.playerCleaning);if(spot){spot.assigned=this;BeginJob(Clean());return;}}
            else if(role==StaffRole.Stock&&tasks.FindStockJob(out stockSource,out stockTarget,true)){BeginJob(Stock());return;}
            ReportToWork();
        }
        void BeginJob(IEnumerator job)
        {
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
            worker.motor.label.text=displayName+" · "+RestaurantTasks.RoleName(role)+"\n"+(conversationPause?"Đang nói chuyện":manuallyPaused?"Tạm dừng":worker.IsBusy?worker.Status:activity);
        }
        public void SetRole(StaffRole value)
        {CancelWork();role=value;manuallyPaused=false;activity=role==StaffRole.None?"Đang chờ phân công":"Đã nhận vị trí "+RestaurantTasks.RoleName(role);worker.Say(activity);}
        public void SetPaused(bool value){manuallyPaused=value;worker.motor.paused=IsPaused;if(worker.IsBusy){if(value)worker.Pause();else worker.Resume();}}
        IEnumerator Ready(){while(IsPaused)yield return null;}
        IEnumerator Walk(Vector3 point,string text)
        {activity=text;yield return Ready();yield return worker.motor.WalkTo(point);arrived=worker.motor.Arrived;}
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
            yield return Ready();currentTicket.Carry(worker.hand);worker.workflow=currentLane.workflow;worker.lane=currentLane;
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
            foreach(var kind in new[]{MealKind.Fries,MealKind.Drink})
            {if(!currentTicket||!currentTicket.customer){FinishKitchen(true);yield break;}if(currentTicket.customer.order.Wants(kind)&&!MealService.Current.Has(currentTicket.slot,kind)){yield return MealService.Current.Prepare(this,currentTicket,kind);if(!sideSucceeded){MealService.Current.CancelSide(this);FinishKitchen(false);yield break;}}}
            FinishKitchen(true);
        }
        void FinishKitchen(bool success)
        {
            if(currentLane)currentLane.cook=null;
            if(currentTicket){if(success)tasks.FinishTicket(currentTicket);else tasks.ReleaseTicket(currentTicket,currentLane);}
            currentTicket=null;currentLane=null;worker.workflow=tasks.day.burger;worker.lane=null;worker.preferredOrderSlot=-1;routine=null;retry=Time.time+3;
            activity=success?"Đã giao món, chờ phiếu tiếp theo":"Đang chờ nguyên liệu hoặc lối đi để làm tiếp";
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
                EnsureCleaningTool();cleaningTool.SetActive(true);activity=spot.Title;float elapsed=0;
                while(elapsed<3){yield return Ready();elapsed+=Time.deltaTime;cleaningTool.transform.localRotation=Quaternion.Euler(0,Mathf.Sin(elapsed*9)*25,spot.kind==CleaningKind.Glass?70:25);yield return null;}
                spot.Clean();cleaningTool.SetActive(false);activity="Đã dọn sạch, tìm vị trí tiếp theo";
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
            activity=started&&worker.LastJobSucceeded?"Đã cất hàng, kiểm tra lượt tiếp theo":"Kiểm tra đường vào kho hoặc ô bảo quản";routine=null;retry=Time.time+2;
        }
        public void CancelWork(bool requeue=true)
        {
            reporting=false;
            if(routine!=null)StopCoroutine(routine);routine=null;
            worker.EndShift();
            if(MealService.Current)MealService.Current.CancelSide(this);
            if(currentLane)currentLane.cook=null;
            if(requeue&&currentTicket&&currentTicket.state!=TicketState.Cancelled)tasks.ReleaseTicket(currentTicket,currentLane);
            currentTicket=null;currentLane=null;worker.workflow=tasks.day.burger;worker.lane=null;worker.preferredOrderSlot=-1;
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
            return "Em vẫn ổn. Khi quán đông, mình ưu tiên các phiếu đang chờ nhé. Anh/chị có thể đổi vị trí cho em bằng bảng Shift + V.";
        }
    }
}
