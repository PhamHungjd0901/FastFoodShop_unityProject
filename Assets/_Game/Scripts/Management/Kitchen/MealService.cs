using System.Collections;
using System.Linq;
using UnityEngine;
namespace FastFoodPrototype
{
    [DefaultExecutionOrder(-170)]
    public sealed class MealService : MonoBehaviour
    {
        public static MealService Current {get;private set;}
        public ShopDay day;
        public GameObject friesPrefab,drinkPrefab;
        public GameObject[] friesTrays,drinkTrays;
        public MealKind Held {get;private set;}
        public float heldCost;
        GameObject heldVisual;
        public GameObject HeldVisual=>heldVisual;
        OrderTrayService orderTrays;
        public void StowPlayer(){Held=MealKind.None;heldCost=0;if(heldVisual)Destroy(heldVisual);heldVisual=null;}
        public void EquipPlayer(MealKind kind,float cost){Held=kind;heldCost=cost;heldVisual=Visual(kind,day.burger.carry.hand);}
        int orderNumber;
        void Awake()
        {
            Current = this;
            if (gameObject.scene.name != "Restaurant_District1") return;
            orderTrays = gameObject.AddComponent<OrderTrayService>();
            orderTrays.Bind(this);
        }
        void OnDestroy(){if(Current==this)Current=null;}
        void Update(){
            if (ControlsMenu.BlocksGameplay) return;
            if(Held==MealKind.Drink&&!StaffTaskUI.IsModal&&GameBindings.Pressed(GameAction.Drink))StartCoroutine(DrinkPlayer());
            if(!StaffTaskUI.IsModal&&UnityEngine.InputSystem.Keyboard.current!=null&&GameBindings.Pressed(GameAction.DropItem))
            {if(Held!=MealKind.None)DropPlayer();else DropBurger();}}
        IEnumerator DrinkPlayer()
        {
            var action=day.burger.carry.GetComponent<CookingPlayerAction>();if(!action||action.IsWorking)yield break;
            action.InitializeAnimation();var clip=action.library?action.library.Find(CookingTestAction.Drinking):null;
            float duration=clip!=null&&clip.clip?clip.clip.length:3;
            if(!action.PlayAt(CookingTestAction.Drinking,day.burger.carry.transform.position+day.burger.carry.transform.forward*.4f+Vector3.up*1.4f,duration))yield break;
            if(heldVisual)heldVisual.SetActive(false);
            while(action.IsWorking)yield return null;
            if(action.Cancelled){if(heldVisual)heldVisual.SetActive(true);yield break;}
            StowPlayer();day.hud.Notify("Đã uống nước.");
        }
        public bool DropPlayer()
        {
            var action = day.burger.carry.GetComponent<CookingPlayerAction>();
            if (action && action.IsWorking) return false;
            if (Held == MealKind.None || !heldVisual) return false;
            var item = heldVisual;
            FoodPlate.Remove(item);
            item.transform.SetParent(null, true);
            var pose = item.GetComponent<PlayerDrinkCarryPose>();
            if (pose) pose.enabled = false;
            DroppedItem.PreparePhysics(item);
            var dropped = item.GetComponent<DroppedItem>();
            if (!dropped) dropped = item.AddComponent<DroppedItem>();
            dropped.stock = null; dropped.meal = Held; dropped.mealCost = heldCost; dropped.enabled = true;
            Held = MealKind.None; heldCost = 0; heldVisual = null;
            day.hud.Notify("Đã thả món ăn.");
            return true;
        }
        bool DropBurger()
        {
            var carry=day.burger.carry;var flow=carry.PlayerBurger;
            var action=carry.GetComponent<CookingPlayerAction>();
            if(!flow||flow.Step!=BurgerStep.CompleteHeld||action&&action.IsWorking)return false;
            var item=CreateDroppedBurger(flow.heldBurgerTray);
            var marker=item.AddComponent<DroppedItem>();marker.meal=MealKind.Burger;marker.mealCost=flow.batchCost;
            flow.StowPrepared();DroppedItem.PreparePhysics(item);return true;
        }
        GameObject CreateDroppedBurger(GameObject tray)
        {
            var item=Instantiate(tray);item.SetActive(true);item.transform.SetParent(null,true);
            // The held tray is a visual support. Only the food remains in the world.
            for(int i=0;i<item.transform.childCount;i++)
            {
                var child=item.transform.GetChild(i);
                if(child.name.StartsWith("Tray_01",System.StringComparison.OrdinalIgnoreCase))child.gameObject.SetActive(false);
            }
            return item;
        }
        public bool PickUpDropped(DroppedItem item)
        {
            if (!item || item.meal == MealKind.None || Held != MealKind.None || !day.burger.carry.HandsFree) return false;
            if(item.meal==MealKind.Burger)
            {
                var flow=day.burger;
                if(flow.Step!=BurgerStep.Empty||flow.EmployeeOwns){day.hud.Notify("Bàn burger đang bận.");return false;}
                flow.EquipPrepared(item.mealCost);item.gameObject.SetActive(false);Destroy(item.gameObject);return true;
            }
            Held = item.meal; heldCost = item.mealCost; heldVisual = item.gameObject;
            var body = heldVisual.GetComponent<Rigidbody>();
            if (body) { body.linearVelocity = Vector3.zero; body.angularVelocity = Vector3.zero; body.isKinematic = true; body.useGravity = false; }
            foreach (var c in heldVisual.GetComponentsInChildren<Collider>(true)) c.enabled = false;
            foreach (var t in heldVisual.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = 2;
            heldVisual.transform.SetParent(day.burger.carry.hand, false);
            heldVisual.transform.localPosition = Vector3.zero; heldVisual.transform.localRotation = Quaternion.identity;
            var pose = heldVisual.GetComponent<PlayerDrinkCarryPose>();
            if (pose) pose.enabled = true;
            if (Held == MealKind.Fries) FoodPlate.Ensure(heldVisual);
            day.hud.Notify("Đã nhặt món ăn.");
            return true;
        }
        public void AssignOrder(CustomerActor actor){actor.order=MenuOrder.Preset(UnityEngine.Random.Range(0,6));orderNumber++;}
        public bool CanPlace(int slot,MealKind kind)
        {
            if (slot < 0 || slot >= day.customers.actors.Length) return false;
            var customer = day.customers.actors[slot];
            return customer && customer.IsWaiting && customer.OrderAccepted && customer.order.Wants(kind) &&
                !Has(slot,kind) && (!orderTrays || orderTrays.EnsureCounterTray(slot));
        }
        public bool Has(int slot,MealKind kind)=>kind==MealKind.Burger?day.burger.orderBurgers[slot].activeSelf:kind==MealKind.Fries?friesTrays[slot].activeSelf:kind==MealKind.Drink&&drinkTrays[slot].activeSelf;
        public bool PutSide(int slot,MealKind kind)
        {if(!CanPlace(slot,kind))return false;(kind==MealKind.Fries?friesTrays[slot]:drinkTrays[slot]).SetActive(true);return true;}
        public bool Collect(CustomerActor actor)
        {
            var o=actor.order;int slot=actor.slot;if(!actor.OrderAccepted||o.burger&&!Has(slot,MealKind.Burger)||o.fries&&!Has(slot,MealKind.Fries)||o.drink&&!Has(slot,MealKind.Drink))return false;
            if (orderTrays) return orderTrays.HandOver(actor);
            ClearTray(slot);return true;
        }
        public void ClearTray(int slot){if(day.burger.orderBurgers[slot].activeSelf)day.burger.TakeOrder(slot);friesTrays[slot].SetActive(false);drinkTrays[slot].SetActive(false);}
        public IngredientKind[] MissingIngredientKinds(MealKind kind)
        {
            var required=kind==MealKind.Fries?new[]{IngredientKind.Potato}:kind==MealKind.Drink?new[]{IngredientKind.Cup,IngredientKind.DrinkBase}:new IngredientKind[0];
            return required.Where(ingredient=>!day.inventory.Available(ingredient)).ToArray();
        }
        public string MissingIngredients(MealKind kind)
        {
            var missing=MissingIngredientKinds(kind);
            return missing.Length==0?null:string.Join(" và ",missing.Select(FoodInventory.Name));
        }
        public bool HasIngredients(MealKind kind)=>MissingIngredients(kind)==null;
        public GameObject Visual(MealKind kind,Transform hand)
        {
            var go=Instantiate(kind==MealKind.Fries?friesPrefab:drinkPrefab,hand);go.transform.localPosition=Vector3.zero;go.transform.localRotation=Quaternion.identity;
            foreach(var c in go.GetComponentsInChildren<Collider>())c.enabled=false;foreach(var t in go.GetComponentsInChildren<Transform>(true))t.gameObject.layer=2;
            var player=hand.GetComponentInParent<IUHThirdPerson>();
            if(kind==MealKind.Drink&&player)go.AddComponent<PlayerDrinkCarryPose>().Bind(player);
            if(kind==MealKind.Fries)FoodPlate.Ensure(go);
            return go;
        }
        public void TakePlayer(SideDishStation station){Held=station.kind;heldCost=station.Take();heldVisual=Visual(Held,day.burger.carry.hand);day.hud.Notify("Đang cầm "+(Held==MealKind.Fries?"khoai chiên":"nước uống")+". E tại đúng mâm để giao.");}
        public bool PlacePlayer(int slot)
        {if(!PutSide(slot,Held)){day.hud.Notify("Mâm này chưa cần món đang cầm hoặc đã có món đó.");return false;}Held=MealKind.None;heldCost=0;if(heldVisual)Destroy(heldVisual);return true;}
        public IEnumerator Prepare(StaffMember member,OrderTicket ticket,MealKind kind)
        {
            member.sideSucceeded=false;var stations=FindObjectsByType<SideDishStation>(FindObjectsSortMode.None);SideDishStation station=null;float wait=0;
            while(!station)
            {if(!Live(ticket))yield break;station=stations.FirstOrDefault(s=>s.kind==kind&&!s.owner);if(station)break;member.activity="Trạm đang bận, chờ trạm trống";if(!member.IsPaused)wait+=Time.deltaTime;if(wait>member.worker.stationWaitSeconds)yield break;yield return null;}
            try
            {
            station.owner=member;member.sideStation=station;
            if(kind==MealKind.Fries&&station.requireCarriedPotato&&!station.busy)
            {
                StockSlot source=null;wait=0;
                while(!(source=member.tasks.IngredientSource(IngredientKind.Potato)))
                {
                    if(!Live(ticket))yield break;
                    member.SetIngredientWait(IngredientKind.Potato);member.activity="Chờ khoai trong tủ bánh / khoai";
                    if(!member.IsPaused)wait+=Time.deltaTime;
                    if(wait>member.worker.resourceWaitSeconds)yield break;
                    yield return null;
                }
                member.ClearIngredientWait();member.activity="Tới tủ lấy khoai";
                yield return member.worker.motor.WalkTo(member.tasks.StockApproach(source),member.GetComponent<CookingNpcAnimation>());
                if(!member.worker.motor.Arrived||!Live(ticket))yield break;
                if(source.fridge){source.fridge.SetOpen(true);yield return new WaitForSeconds(.7f);}
                bool taken=member.worker.TakeCookingIngredient(source,IngredientKind.Potato);
                if(source.fridge)source.fridge.SetOpen(false);
                if(!taken)yield break;
                member.activity="Mang khoai tới giỏ chiên";
            }
            else member.activity="Tới "+(kind==MealKind.Fries?"máy chiên khoai":"máy nước");
            yield return member.worker.motor.WalkTo(station.Approach,member.GetComponent<CookingNpcAnimation>());
            if(!member.worker.motor.Arrived){member.worker.Say(member.worker.motor.BlockedReason);yield break;}
            wait=0;
            while(!station.busy&&!(kind==MealKind.Fries&&station.requireCarriedPotato&&member.worker.Held&&member.worker.Held.IsRaw(IngredientKind.Potato))&&!HasIngredients(kind))
            {if(!Live(ticket))yield break;member.SetIngredientWait(MissingIngredientKinds(kind));member.activity=member.IngredientWaitStatus+" · Bổ sung vào tủ / kệ bếp";if(!member.IsPaused)wait+=Time.deltaTime;if(wait>member.worker.resourceWaitSeconds){member.worker.Say(member.activity);yield break;}yield return null;}
            member.ClearIngredientWait();
            if(!Live(ticket))yield break;
            if(!station.busy&&!station.StartBatch(member))yield break;
            var contact=station.WorkContact;
            var face=contact-member.transform.position;face.y=0;if(face.sqrMagnitude>.01f)member.transform.rotation=Quaternion.LookRotation(face);
            while(!station.ready||member.IsPaused){if(!Live(ticket))yield break;member.worker.SetCookingMotion(kind==MealKind.Fries?CookingTestAction.Pan:CookingTestAction.Pouring,contact);yield return null;}
            if(kind==MealKind.Drink)yield return member.worker.PerformCooking(CookingTestAction.StirringLoop,.8f,contact);
            member.worker.SetCookingMotion(null,contact);
            member.sideCost=station.Take();member.sideKind=kind;station.owner=member;member.sideVisual=Visual(kind,member.worker.hand);
            if(!ticket||!ticket.customer||ticket.customer.leaving)yield break;
            yield return member.worker.motor.WalkTo(new Vector3(day.customers.queues[ticket.slot].x,.15f,18.65f));
            if (member.worker.motor.Arrived && Live(ticket) && orderTrays && orderTrays.CounterContact(ticket.slot, out var servePoint))
                yield return member.worker.PerformCooking(CookingTestAction.Serving, .8f, servePoint);
            if(member.worker.motor.Arrived&&ticket&&PutSide(ticket.slot,kind))
            {member.sideSucceeded=true;member.sideKind=MealKind.None;member.sideCost=0;Destroy(member.sideVisual);member.sideVisual=null;station.owner=null;member.sideStation=null;}
            }
            finally{if(!member.sideSucceeded)CancelSide(member);}
        }
        static bool Live(OrderTicket ticket)=>ticket&&ticket.state!=TicketState.Cancelled&&ticket.state!=TicketState.Paid&&ticket.customer&&!ticket.customer.leaving;
        public void CancelSide(StaffMember member)
        {member.worker.SetCookingMotion(null,Vector3.zero);if(member.worker.Held&&member.worker.Held.ingredient==IngredientKind.Potato)member.worker.ReturnCookingIngredient();if(member.sideStation&&member.sideStation.owner==member){if(member.sideKind!=MealKind.None)member.sideStation.ReturnReady(member.sideCost);member.sideStation.owner=null;}if(member.sideVisual)Destroy(member.sideVisual);member.sideVisual=null;member.sideStation=null;member.sideKind=MealKind.None;member.sideCost=0;}
        public MealSave Capture()=>new MealSave{held=Held,heldCost=heldCost,servingTrays=orderTrays?orderTrays.Capture():null,occupiedCounter=orderTrays?orderTrays.CaptureCounter():null,dropped=FindObjectsByType<DroppedItem>(FindObjectsSortMode.None).Where(d=>!d.stock&&d.meal!=MealKind.None).Select(d=>new DroppedMealSave{kind=d.meal,cost=d.mealCost,position=d.transform.position,rotation=d.transform.rotation}).ToArray(),stations=FindObjectsByType<SideDishStation>(FindObjectsSortMode.None).Select(s=>new SideStationSave{id=s.SaveId,busy=s.busy,ready=s.ready,elapsed=s.elapsed,cost=s.cost}).ToArray()};
        public void Restore(MealSave save)
        {
            if (orderTrays) orderTrays.Restore(save?.servingTrays, save?.occupiedCounter);
            for(int i=0;i<3;i++)ClearTray(i);if(heldVisual)Destroy(heldVisual);Held=MealKind.None;heldCost=0;
            foreach(var item in FindObjectsByType<DroppedItem>(FindObjectsSortMode.None).Where(d=>!d.stock&&d.meal!=MealKind.None)){item.gameObject.SetActive(false);Destroy(item.gameObject);}
            if(save?.dropped!=null)foreach(var state in save.dropped){if(state.kind!=MealKind.Fries&&state.kind!=MealKind.Drink&&state.kind!=MealKind.Burger)continue;var item=state.kind==MealKind.Burger?CreateDroppedBurger(day.burger.heldBurgerTray):Visual(state.kind,day.burger.carry.hand);item.SetActive(true);FoodPlate.Remove(item);var pose=item.GetComponent<PlayerDrinkCarryPose>();if(pose)pose.enabled=false;item.transform.SetParent(null,true);item.transform.SetPositionAndRotation(state.position,state.rotation);DroppedItem.PreparePhysics(item);var marker=item.AddComponent<DroppedItem>();marker.meal=state.kind;marker.mealCost=state.cost;}
            foreach(var station in FindObjectsByType<SideDishStation>(FindObjectsSortMode.None)){station.owner=null;station.busy=station.ready=false;station.elapsed=station.cost=0;var state=save?.stations?.FirstOrDefault(s=>s.id==station.SaveId);if(state!=null){station.busy=state.busy;station.ready=state.ready;station.elapsed=state.elapsed;station.cost=state.cost;}}
            if(save!=null&&save.held!=MealKind.None){Held=save.held;heldCost=save.heldCost;heldVisual=Visual(Held,day.burger.carry.hand);}
        }
    }
}
