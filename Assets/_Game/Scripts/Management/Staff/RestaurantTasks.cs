using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
namespace FastFoodPrototype
{
    public enum StaffRole { None, Kitchen, Order, Cleaning, Stock, Delivery }
    [Serializable] public sealed class StaffRecord {public string id,name;public StaffRole role;public bool paused;public Vector3 position;}
    [Serializable] public sealed class LaneRecord {public string id;public int index;public BurgerStep step;public float elapsed,cost;}
    [Serializable] public sealed class CleanRecord {public string id;public float dirt;}
    [Serializable] public sealed class RestaurantTaskSave {public StaffRecord[] staff;public LaneRecord[] lanes;public CleanRecord[] cleaning;public int nextTicket=1;}
    public struct StaffDemand {public int work,assigned,recommended;public int Missing=>Mathf.Max(0,recommended-assigned);}
    [DefaultExecutionOrder(-150)]
    public sealed class RestaurantTasks : MonoBehaviour
    {
        public static RestaurantTasks Current {get;private set;}
        public ShopDay day;
        public StaffTaskUI ui;
        public CookingLane[] lanes;
        public CleaningSpot[] cleaning;
        public Transform ticketTray;
        public Vector3 ticketApproachOffset=new Vector3(0,0,-1.25f);
        public Vector3 TicketApproach=>new Vector3(ticketTray.position.x,.15f,ticketTray.position.z)+ticketApproachOffset;
        public GameObject employeePrefab;
        public List<StaffMember> staff=new List<StaffMember>();
        public List<OrderTicket> tickets=new List<OrderTicket>();
        public TMPro.TMP_FontAsset font;
        public int maxStaff=8,lowStockPortions=2;
        // Tuyển dụng: phí tuyển trả một lần; lương mỗi người trả cuối ngày cùng chi phí cố định (ShopDay.EndDay)
        public int hireCost=150,dailyWagePerStaff=15;
        public int TotalDailyWages=>staff.Count(s=>s)*dailyWagePerStaff;
        public int nextTicket=1;
        float dirtyClock;
        // Làm chung một phiếu: mỗi người phụ đứng cạnh người nấu cộng thêm assistBonus tốc độ (tối đa maxAssistants người)
        [Range(0,2)] public float assistBonus=.6f;
        public int maxAssistants=2;
        public int Assistants(OrderTicket ticket)=>ticket?staff.Count(s=>s&&s.assisting==ticket&&s.AssistActive):0;
        public float AssistSpeed(OrderTicket ticket)=>1+assistBonus*Mathf.Min(maxAssistants,Assistants(ticket));
        public bool AnyBusy=>staff.Any(s=>s&&s.IsBusy);
        public int UnrecordedCount=>day.customers.actors.Count(c=>c&&c.IsWaiting&&!c.OrderAccepted);
        public int KitchenWork=>tickets.Count(t=>t&&(t.state==TicketState.Printed||t.state==TicketState.Cooking));
        public int DirtyCount=>cleaning.Count(c=>c&&c.IsDirty);
        void Awake(){Current=this;}
        void OnDestroy(){if(Current==this)Current=null;}
        void Update()
        {
            if(!day.ready)return;
            foreach(var lane in lanes)if(lane&&lane.workflow)lane.workflow.speed=lane.cook?lane.cook.WorkSpeed:1;
            foreach(var ticket in tickets.ToArray())
                if(ticket&&ticket.state!=TicketState.Paid&&ticket.state!=TicketState.Cancelled&&(!ticket.customer||ticket.customer.leaving))CancelTicket(ticket);
            if(day.shop.IsOpen){dirtyClock+=Time.deltaTime;if(dirtyClock>75){dirtyClock=0;var spot=cleaning.FirstOrDefault(c=>c.kind==CleaningKind.Glass&&!c.IsDirty);if(spot)spot.Mark(.6f);}}
        }
        public static string RoleName(StaffRole role)=>role==StaffRole.Kitchen?"Bếp":role==StaffRole.Order?"Order và in phiếu":role==StaffRole.Cleaning?"Dọn dẹp":role==StaffRole.Stock?"Kho và tiếp nguyên liệu":role==StaffRole.Delivery?"Giao hàng tận nơi":"Chưa phân công";
        public StaffDemand Demand(StaffRole role)
        {
            int work=role==StaffRole.Kitchen?KitchenWork:role==StaffRole.Order?UnrecordedCount:role==StaffRole.Cleaning?DirtyCount:role==StaffRole.Stock?StockWorkCount():role==StaffRole.Delivery?(HomeDelivery.Current&&HomeDelivery.Current.State==HomeDeliveryState.ReadyForPickup?1:0):0;
            int capacity=role==StaffRole.Kitchen?lanes.Count(l=>l&&l.gameObject.activeInHierarchy):role==StaffRole.Order||role==StaffRole.Delivery?1:2;
            return new StaffDemand{work=work,assigned=staff.Count(s=>s&&s.role==role&&!s.IsPaused),recommended=Mathf.Min(work,capacity)};
        }
        public CustomerActor NextUnrecorded()=>day.customers.actors.FirstOrDefault(c=>c&&c.IsWaiting&&!c.OrderAccepted&&!c.orderReceiver);
        public bool ReceiveOrder(CustomerActor customer)
        {
            if(!customer||!customer.IsWaiting||customer.OrderAccepted)return false;
            customer.OrderAccepted=true;customer.orderReceiver=null;
            var go=new GameObject("Phiếu order #"+nextTicket);go.transform.SetParent(transform);
            var ticket=go.AddComponent<OrderTicket>();ticket.number=nextTicket++;ticket.slot=customer.slot;ticket.customer=customer;customer.ticket=ticket;ticket.state=TicketState.Printed;
            var paper=GameObject.CreatePrimitive(PrimitiveType.Cube);paper.name="Receipt paper #"+ticket.number;paper.transform.localScale=new Vector3(.25f,.008f,.43f);Destroy(paper.GetComponent<Collider>());paper.layer=2;
            var mat=new Material(Shader.Find("Universal Render Pipeline/Unlit"));mat.color=new Color(.95f,.94f,.85f);paper.GetComponent<Renderer>().sharedMaterial=mat;ticket.paperMaterial=mat;
            ticket.paper=paper;
            var label=new GameObject("Receipt text").AddComponent<TMPro.TextMeshPro>();label.transform.SetParent(paper.transform,false);label.transform.localPosition=new Vector3(0,.6f,0);label.transform.localRotation=Quaternion.Euler(90,0,0);label.transform.localScale=new Vector3(.14f,.14f,1);
            // Counteract the paper mesh scale so the letters remain readable in world space.
            label.font=font;label.fontSize=7;label.color=Color.black;label.alignment=TMPro.TextAlignmentOptions.Center;label.rectTransform.sizeDelta=new Vector2(25,35);ticket.label=label;
            tickets.Add(ticket);PlacePrinted(ticket);day.hud.NotifyBackground("Đã in phiếu #"+ticket.number+" · Mâm "+(ticket.slot+1));return true;
        }
        // Tiến độ 0..1 của một phiếu: burger (theo bước nướng / lắp) + khoai + nước, mỗi món đã lên mâm tính đủ
        public float TicketProgress(OrderTicket ticket)
        {
            if(!ticket||!ticket.customer)return 0;
            if(ticket.state==TicketState.AtCounter||ticket.state==TicketState.Paid)return 1;
            var order=ticket.customer.order;var meals=MealService.Current;float sum=0;int parts=0;
            if(order.burger)
            {
                parts++;
                if(meals?meals.Has(ticket.slot,MealKind.Burger):day.burger.orderBurgers[ticket.slot].activeSelf)sum+=1;
                else
                {
                    var lane=lanes.FirstOrDefault(l=>l&&l.index==ticket.laneIndex);var flow=lane?lane.workflow:null;
                    if(flow)
                    {
                        float step=(int)flow.Step;
                        if(flow.Step==BurgerStep.FirstSide||flow.Step==BurgerStep.SecondSide)step+=flow.SideProgress;
                        sum+=Mathf.Clamp01(step/(float)BurgerStep.CompleteHeld)*.95f;
                    }
                }
            }
            foreach(var kind in new[]{MealKind.Fries,MealKind.Drink})
            {
                if(!order.Wants(kind))continue;parts++;
                if(meals&&meals.Has(ticket.slot,kind)){sum+=1;continue;}
                var maker=staff.FirstOrDefault(s=>s&&s.makingFor==ticket&&s.makingKind==kind);
                if(maker&&maker.sideStation)sum+=maker.sideStation.Progress*.9f;
            }
            return parts>0?sum/parts:0;
        }
        public void PlacePrinted(OrderTicket ticket){ticket.state=TicketState.Printed;ticket.owner=null;ticket.Place(transform,ticketTray.position+Vector3.right*(ticket.slot-1)*.28f);}
        public bool ClaimKitchen(StaffMember member,out OrderTicket ticket,out CookingLane lane)
        {
            ticket=null;lane=null;
            foreach(var candidate in tickets.Where(t=>t&&t.state==TicketState.Printed&&!t.owner&&t.customer&&!t.customer.leaving).OrderBy(t=>t.number))
            {
                var station=candidate.laneIndex>=0?lanes.FirstOrDefault(l=>l.index==candidate.laneIndex&&l.Available):lanes.Where(l=>l.Available).OrderByDescending(l=>l.workflow.Step!=BurgerStep.Empty).ThenBy(l=>l.index==0?1:0).ThenBy(l=>l.index).FirstOrDefault();
                if(!station)continue;
                ticket=candidate;lane=station;candidate.owner=member;candidate.laneIndex=station.index;candidate.state=TicketState.Cooking;candidate.Refresh();station.cook=member;return true;
            }
            return false;
        }
        public void FinishTicket(OrderTicket ticket)
        {
            if(!ticket||ticket.state==TicketState.Cancelled)return;
            ticket.state=TicketState.AtCounter;ticket.owner=null;ticket.Place(transform,new Vector3(day.customers.queues[ticket.slot].x,1.47f,17.5f));
        }
        public void Paid(CustomerActor customer)
        {
            var ticket=customer.ticket;if(ticket){ticket.state=TicketState.Paid;RemoveTicket(ticket);}
            var table=cleaning.Where(c=>c.kind==CleaningKind.Table).OrderBy(c=>c.dirt).FirstOrDefault();if(table)table.Mark();
            var floor=cleaning.FirstOrDefault(c=>c.kind==CleaningKind.Sweep);if(floor)floor.Mark(.6f);
        }
        void RemoveTicket(OrderTicket ticket){tickets.Remove(ticket);if(ticket)Destroy(ticket.gameObject);}
        public void CancelTicket(OrderTicket ticket)
        {
            if(!ticket)return;ticket.state=TicketState.Cancelled;
            if(ticket.owner)ticket.owner.CancelWork(false);
            if(ticket.slot>=0&&ticket.slot<day.burger.orderBurgers.Length){if(MealService.Current)MealService.Current.ClearTray(ticket.slot);else if(day.burger.orderBurgers[ticket.slot].activeSelf)day.burger.TakeOrder(ticket.slot);}
            RemoveTicket(ticket);
        }
        public void ReleaseTicket(OrderTicket ticket,CookingLane lane)
        {if(lane)lane.cook=null;if(ticket&&ticket.state!=TicketState.Cancelled&&ticket.state!=TicketState.Paid)PlacePrinted(ticket);}
        public StockSlot IngredientSource(IngredientKind kind)=>day.inventory.StoredSlots.FirstOrDefault(s=>s.item.ingredient==kind&&!s.reserved);
        public Vector3 StockApproach(StockSlot slot)
        {
            if(StockArea.IsWarehouse(slot))return new Vector3(slot.transform.position.x,.15f,slot.transform.position.z-1.2f);
            return new Vector3(slot.transform.position.x+(slot.fridge?1.35f:0),.15f,slot.transform.position.z-(slot.fridge?0:1.1f));
        }
        static bool Fits(StockSlot slot,StockItem item)=>slot.storage==SlotStorage.Worktop||slot.storage==SlotStorage.DryShelf&&item.storage==FoodStorage.Dry||slot.storage==SlotStorage.Refrigerator&&item.storage==FoodStorage.Chilled||slot.storage==SlotStorage.Freezer&&item.storage==FoodStorage.Frozen||slot.storage==SlotStorage.Utensils&&item.storage==FoodStorage.Utensil;
        public bool FindStockJob(out StockSlot source,out StockSlot target,bool reserve=false)
        {
            source=null;target=null;var slots=FindObjectsByType<StockSlot>(FindObjectsSortMode.None);
            foreach(var candidate in day.delivery.receivingSlots.Where(s=>s&&s.item&&!s.reserved))
            {var to=slots.FirstOrDefault(s=>StockArea.IsWarehouse(s)&&!s.item&&!s.reserved&&Fits(s,candidate.item));if(to){source=candidate;target=to;break;}}
            if(!source)
            foreach(var candidate in slots.Where(s=>StockArea.IsWarehouse(s)&&s.item&&s.item.units>0&&!s.reserved))
            {
                if(candidate.item.ingredient==IngredientKind.None||day.inventory.Count(candidate.item.ingredient)>lowStockPortions)continue;
                var to=slots.FirstOrDefault(s=>!StockArea.IsWarehouse(s)&&!day.delivery.receivingSlots.Contains(s)&&!s.item&&!s.reserved&&s.storage!=SlotStorage.Worktop&&Fits(s,candidate.item));
                if(to){source=candidate;target=to;break;}
            }
            if(source&&reserve){source.reserved=true;target.reserved=true;}
            return source&&target;
        }
        int StockWorkCount()
        {
            var slots=FindObjectsByType<StockSlot>(FindObjectsSortMode.None);
            int incoming=day.delivery.receivingSlots.Count(s=>s&&s.item);
            int low=slots.Where(s=>StockArea.IsWarehouse(s)&&s.item&&s.item.ingredient!=IngredientKind.None&&day.inventory.Count(s.item.ingredient)<=lowStockPortions).Select(s=>s.item.ingredient).Distinct().Count();return incoming+low;
        }
        public StaffMember AddEmployee()
        {
            if(staff.Count>=maxStaff){day.hud.Notify("Bản thử giới hạn "+maxStaff+" nhân viên.");return null;}
            var go=Instantiate(employeePrefab,transform);var member=go.GetComponent<StaffMember>();member.id=Guid.NewGuid().ToString("N");member.displayName="NV "+(staff.Count+1);Configure(member);go.transform.position=new Vector3(-5+(staff.Count%4)*1.8f,.15f,11+(staff.Count/4));go.SetActive(true);staff.Add(member);day.customers.EnsureNavigation();member.worker.motor.Place(go.transform.position);return member;
        }
        // Người chơi tuyển: trừ phí rồi mới tạo. AddEmployee() vẫn miễn phí vì Restore() dùng nó để dựng lại nhân viên đã có.
        public StaffMember TryHire()
        {
            if(staff.Count>=maxStaff){day.hud.Notify("Bản thử giới hạn "+maxStaff+" nhân viên.");return null;}
            if(!day.shop.Spend(hireCost)){day.hud.Notify("Không đủ tiền để tuyển: cần $"+hireCost+".");return null;}
            day.hirePurchases+=hireCost;var member=AddEmployee();
            for(int n=staff.Count+1;staff.Any(s=>s!=member&&s.displayName==member.displayName);n++)member.worker.displayName=member.displayName="NV "+n; // tránh trùng tên sau khi sa thải
            day.hud.Notify("Đã tuyển "+member.displayName+" · -$"+hireCost+". Lương $"+dailyWagePerStaff+"/ngày.");return member;
        }
        // Sa thải: giữ lại ít nhất 1 người, không hoàn phí tuyển. Dọn giống lúc Restore() bớt người.
        public bool Fire(StaffMember member)
        {
            if(!member||!staff.Contains(member))return false;
            if(staff.Count<=1){day.hud.Notify("Quán cần ít nhất 1 nhân viên.");return false;}
            member.CancelWork(true);staff.Remove(member); // true: phiếu đang nấu dở trả lại khay cho người khác làmmember.gameObject.SetActive(false);Destroy(member.gameObject);
            day.hud.Notify("Đã sa thải "+member.displayName+". Lương mỗi ngày còn $"+TotalDailyWages+".");return true;
        }
        public void Configure(StaffMember member)
        {if(!string.IsNullOrEmpty(member.fixedDisplayName))member.displayName=member.fixedDisplayName;member.tasks=this;member.worker.day=day;member.worker.workflow=day.burger;member.worker.displayName=member.displayName;member.worker.lane=null;}
        public Vector3 StandbyPoint(StaffMember member)
        {
            int index=staff.Where(s=>s&&s.role==member.role).ToList().IndexOf(member);
            index=Mathf.Max(0,index);
            if(member.role==StaffRole.Order)
                return new Vector3(day.customers.queues[Mathf.Min(index+1,day.customers.queues.Length-1)].x,.15f,18.65f);
            if(member.role==StaffRole.Kitchen)
            {
                var available=lanes.Where(l=>l&&l.gameObject.activeInHierarchy&&(!l.cook||l.cook==member)).OrderBy(l=>l.index).ToArray();
                if(available.Length>0)return available[index%available.Length].Approach(BurgerAction.Workbench)+Vector3.right*(index/available.Length)*.8f;
                return TicketApproach+Vector3.left*1.2f;
            }
            if(member.role==StaffRole.Cleaning && cleaning.Length>0)
            {
                var spots=cleaning.Where(c=>c&&c.gameObject.activeInHierarchy).ToArray();
                if(spots.Length>0)return spots[index%spots.Length].approach;
            }
            if(member.role==StaffRole.Delivery&&HomeDelivery.Current)return HomeDelivery.Current.CourierStandby+Vector3.right*index*.8f;
            return new Vector3(-7+index*.8f,.15f,11);
        }
        public void EndDay()
        {foreach(var s in staff)if(s)s.CancelWork(false);foreach(var t in tickets.ToArray())if(t){t.state=TicketState.Cancelled;RemoveTicket(t);}foreach(var l in lanes)if(l)l.cook=null;if(MealService.Current)for(int i=0;i<3;i++)MealService.Current.ClearTray(i);}
        public RestaurantTaskSave Capture()=>new RestaurantTaskSave{nextTicket=nextTicket,staff=staff.Where(s=>s).Select(s=>new StaffRecord{id=s.id,name=s.displayName,role=s.role,paused=s.manuallyPaused,position=s.SavePosition}).ToArray(),lanes=lanes.Where(l=>l&&l.gameObject.activeInHierarchy&&l.index>0).Select(l=>new LaneRecord{id=PersistIdentity.Id(l),index=l.index,step=l.workflow.Step,elapsed=l.workflow.Elapsed,cost=l.workflow.batchCost}).ToArray(),cleaning=cleaning.Select(c=>new CleanRecord{id=c.id,dirt=c.dirt}).ToArray()};
        public void Restore(RestaurantTaskSave save)
        {
            EndDay();
            lanes=lanes.Where(l=>l&&l.gameObject.activeInHierarchy).ToArray();
            foreach(var lane in lanes.Where(l=>l.index>0))lane.workflow.Restore(BurgerStep.Empty,0,0,new bool[0],0,new float[0]);
            bool hasStaff=save?.staff!=null&&save.staff.Length>0;
            int count=hasStaff?Mathf.Clamp(save.staff.Length,1,maxStaff):3;
            while(staff.Count>count){var extra=staff[staff.Count-1];staff.RemoveAt(staff.Count-1);extra.CancelWork(false);extra.gameObject.SetActive(false);Destroy(extra.gameObject);}
            while(staff.Count<count)AddEmployee();
            foreach(var member in staff){member.role=hasStaff?StaffRole.None:member.openingRole;member.manuallyPaused=false;}
            if(!hasStaff)return;nextTicket=Mathf.Max(1,save.nextTicket);
            if(save.staff!=null)
            {
                while(staff.Count<save.staff.Length&&staff.Count<maxStaff)AddEmployee();
                for(int i=0;i<staff.Count;i++)
                {var member=staff[i];if(i>=save.staff.Length){member.role=StaffRole.None;member.manuallyPaused=false;continue;}var state=save.staff[i];member.id=state.id;member.displayName=state.name;Configure(member);member.role=state.role;member.manuallyPaused=state.paused;member.transform.position=state.position;if(member.worker.motor.agent.enabled&&member.worker.motor.agent.isOnNavMesh)member.worker.motor.agent.Warp(state.position);}
            }
            if(save.lanes!=null)foreach(var state in save.lanes){var lane=lanes.FirstOrDefault(l=>!string.IsNullOrEmpty(state.id)?PersistIdentity.Id(l)==state.id:l.index==state.index);if(lane)lane.workflow.Restore(state.step,state.elapsed,0,new bool[0],state.cost,new float[0]);}
            if(save.cleaning!=null)foreach(var state in save.cleaning){var spot=cleaning.FirstOrDefault(c=>c.id==state.id);if(spot)spot.dirt=state.dirt;}
        }
    }
}
