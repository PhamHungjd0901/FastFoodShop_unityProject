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
        public void StowPlayer(){Held=MealKind.None;heldCost=0;if(heldVisual)Destroy(heldVisual);heldVisual=null;}
        public void EquipPlayer(MealKind kind,float cost){Held=kind;heldCost=cost;heldVisual=Visual(kind,day.burger.carry.hand);}
        int orderNumber;
        void Awake(){Current=this;}
        void OnDestroy(){if(Current==this)Current=null;}
        void Update(){
            if (ControlsMenu.BlocksGameplay) return;
            if(Held==MealKind.Drink&&!StaffTaskUI.IsModal&&GameBindings.Pressed(GameAction.Drink))StartCoroutine(DrinkPlayer());
            if(Held!=MealKind.None&&!StaffTaskUI.IsModal&&UnityEngine.InputSystem.Keyboard.current!=null&&GameBindings.Pressed(GameAction.PickupReturn))ReturnPlayer();}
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
        public bool ReturnPlayer()
        {var action=day.burger.carry.GetComponent<CookingPlayerAction>();if(action&&action.IsWorking){day.hud.Notify("Dừng thao tác đang làm trước khi trả món.");return false;}var station=FindObjectsByType<SideDishStation>(FindObjectsSortMode.None).FirstOrDefault(s=>s.kind==Held&&!s.busy&&!s.owner);if(!station){day.hud.Notify("Cần một trạm trống để trả lại món.");return false;}station.ReturnReady(heldCost);Held=MealKind.None;heldCost=0;if(heldVisual)Destroy(heldVisual);day.hud.Notify("Đã trả món về trạm; không trừ thêm nguyên liệu.");return true;}
        public void AssignOrder(CustomerActor actor){actor.order=MenuOrder.Preset(UnityEngine.Random.Range(0,6));orderNumber++;}
        public bool CanPlace(int slot,MealKind kind)
        {
            if(slot<0||slot>=3)return false;var customer=day.customers.actors[slot];return customer&&customer.IsWaiting&&customer.OrderAccepted&&customer.order.Wants(kind)&&!Has(slot,kind);
        }
        public bool Has(int slot,MealKind kind)=>kind==MealKind.Burger?day.burger.orderBurgers[slot].activeSelf:kind==MealKind.Fries?friesTrays[slot].activeSelf:kind==MealKind.Drink&&drinkTrays[slot].activeSelf;
        public bool PutSide(int slot,MealKind kind)
        {if(!CanPlace(slot,kind))return false;(kind==MealKind.Fries?friesTrays[slot]:drinkTrays[slot]).SetActive(true);return true;}
        public bool Collect(CustomerActor actor)
        {
            var o=actor.order;int slot=actor.slot;if(!actor.OrderAccepted||o.burger&&!Has(slot,MealKind.Burger)||o.fries&&!Has(slot,MealKind.Fries)||o.drink&&!Has(slot,MealKind.Drink))return false;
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
            foreach(var c in go.GetComponentsInChildren<Collider>())Destroy(c);foreach(var t in go.GetComponentsInChildren<Transform>(true))t.gameObject.layer=2;
            var player=hand.GetComponentInParent<IUHThirdPerson>();
            if(kind==MealKind.Drink&&player)go.AddComponent<PlayerDrinkCarryPose>().Bind(player);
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
            station.owner=member;member.sideStation=station;member.activity="Tới "+(kind==MealKind.Fries?"máy chiên khoai":"máy nước");yield return member.worker.motor.WalkTo(station.Approach,member.GetComponent<CookingNpcAnimation>());
            if(!member.worker.motor.Arrived){member.worker.Say(member.worker.motor.BlockedReason);yield break;}
            wait=0;
            while(!station.busy&&!HasIngredients(kind))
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
            if(member.worker.motor.Arrived&&ticket&&PutSide(ticket.slot,kind))
            {member.sideSucceeded=true;member.sideKind=MealKind.None;member.sideCost=0;Destroy(member.sideVisual);member.sideVisual=null;station.owner=null;member.sideStation=null;}
            }
            finally{if(!member.sideSucceeded)CancelSide(member);}
        }
        static bool Live(OrderTicket ticket)=>ticket&&ticket.state!=TicketState.Cancelled&&ticket.state!=TicketState.Paid&&ticket.customer&&!ticket.customer.leaving;
        public void CancelSide(StaffMember member)
        {member.worker.SetCookingMotion(null,Vector3.zero);if(member.sideStation&&member.sideStation.owner==member){if(member.sideKind!=MealKind.None)member.sideStation.ReturnReady(member.sideCost);member.sideStation.owner=null;}if(member.sideVisual)Destroy(member.sideVisual);member.sideVisual=null;member.sideStation=null;member.sideKind=MealKind.None;member.sideCost=0;}
        public MealSave Capture()=>new MealSave{held=Held,heldCost=heldCost,stations=FindObjectsByType<SideDishStation>(FindObjectsSortMode.None).Select(s=>new SideStationSave{id=s.SaveId,busy=s.busy,ready=s.ready,elapsed=s.elapsed,cost=s.cost}).ToArray()};
        public void Restore(MealSave save)
        {
            for(int i=0;i<3;i++)ClearTray(i);if(heldVisual)Destroy(heldVisual);Held=MealKind.None;heldCost=0;
            foreach(var station in FindObjectsByType<SideDishStation>(FindObjectsSortMode.None)){station.owner=null;station.busy=station.ready=false;station.elapsed=station.cost=0;var state=save?.stations?.FirstOrDefault(s=>s.id==station.SaveId);if(state!=null){station.busy=state.busy;station.ready=state.ready;station.elapsed=state.elapsed;station.cost=state.cost;}}
            if(save!=null&&save.held!=MealKind.None){Held=save.held;heldCost=save.heldCost;heldVisual=Visual(Held,day.burger.carry.hand);}
        }
    }
}
