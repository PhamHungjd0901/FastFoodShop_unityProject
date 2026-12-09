#if UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object=UnityEngine.Object;

namespace FastFoodPrototype.Editor
{
    [InitializeOnLoad]
    public static class NpcRecoveryPlaytest
    {
        const string Pending="FastFood.NpcRecoveryChecks";
        public static string Folder=>Path.Combine(Directory.GetParent(Application.dataPath).Parent.Parent.FullName,"output","NpcRecovery");
        static NpcRecoveryPlaytest()
        {
            EditorApplication.playModeStateChanged+=state=>{if(state==PlayModeStateChange.EnteredPlayMode&&SessionState.GetBool(Pending,false)){SessionState.SetBool(Pending,false);new GameObject("NPC recovery validation").AddComponent<NpcRecoveryRunner>();}};
        }
        [MenuItem("Fast Food Prototype/Staff/Run NPC Recovery Checks")]
        public static void Run()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Stop Play first");
            if(SceneManager.GetActiveScene().name!="Restaurant_District1")throw new InvalidOperationException("Open District 1 first");
            Directory.CreateDirectory(Folder);SessionState.SetBool(Pending,true);SessionState.SetBool("FastFood.SkipMenuOnce", true); EditorApplication.isPlaying=true;
        }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void BeforeLoad(){if(SessionState.GetBool(Pending,false))SceneManager.sceneLoaded+=Prepare;}
        static void Prepare(Scene scene,LoadSceneMode mode)
        {
            SceneManager.sceneLoaded-=Prepare;var day=Object.FindFirstObjectByType<ShopDay>();
            day.saves.loadOnStart=false;day.saves.pathOverride=Path.Combine(Folder,"Fixture.json");day.gameMinutesPerSecond=0;day.minutes=600;
        }
    }
    public sealed class NpcRecoveryRunner:MonoBehaviour
    {
        ShopDay day;StaffMember first,second;CookingLane lane;int failures;
        string Report=>Path.Combine(NpcRecoveryPlaytest.Folder,"Checks.txt");
        void Check(bool ok,string message){File.AppendAllText(Report,(ok?"PASS ":"FAIL ")+message+"\n");if(!ok){failures++;if(day)foreach(var s in day.tasks.staff)File.AppendAllText(Report,"  STATE "+s.displayName+" "+s.worker.Job+" "+s.worker.workflow.Step+" "+s.worker.Status+"\n");}}
        IEnumerator Until(Func<bool> condition,float seconds,string message)
        {
            float start=Time.time;while(!condition()&&Time.time-start<seconds)yield return null;
            Check(condition(),message);
        }
        IEnumerator ResetFixture()
        {
            day.shop.SetOpen(false);day.tasks.EndDay();day.saves.Load();yield return null;yield return null;
            day.customers.enabled=false;
            foreach(var s in day.tasks.staff){s.SetRole(StaffRole.None);s.enabled=false;s.worker.resourceWaitSeconds=8;s.worker.stationWaitSeconds=1.5f;}
            first=day.tasks.staff.First(s=>s.displayName=="Lan");second=day.tasks.staff.First(s=>s.displayName=="Phong");
            lane=day.tasks.lanes.First(l=>l.index==1);first.worker.workflow=lane.workflow;first.worker.lane=lane;
            Check(day.customers.EnsureNavigation(),"Fixture has complete restaurant navigation");
        }
        OrderTicket Ticket(bool burger=true,bool drink=false)
        {
            var go=new GameObject("Recovery fixture customer");go.transform.SetParent(day.customers.transform);
            var customer=go.AddComponent<CustomerActor>();customer.enabled=false;customer.director=day.customers;customer.slot=0;customer.arrived=true;customer.order=new MenuOrder{burger=burger,drink=drink};day.customers.actors[0]=customer;
            day.tasks.ReceiveOrder(customer);customer.ticket.laneIndex=lane.index;return customer.ticket;
        }
        void Claim(StaffMember member,OrderTicket ticket)
        {
            Check(day.tasks.ClaimKitchen(member,out var picked,out var chosen)&&picked==ticket,"Employee claims existing ticket and recipe lane");
            member.currentTicket=picked;member.currentLane=chosen;member.worker.workflow=chosen.workflow;member.worker.lane=chosen;
        }
        void ContinueBurger(BurgerStep step)
        {lane.workflow.Restore(step,0,0,new bool[0],12,new float[0]);first.worker.workflow=lane.workflow;first.worker.lane=lane;}
        IEnumerator Start()
        {
            File.WriteAllText(Report,"NPC recovery integration checks\n");day=Object.FindFirstObjectByType<ShopDay>();while(!day.ready)yield return null;
            Check(day.saves.SavePath.StartsWith(NpcRecoveryPlaytest.Folder,StringComparison.OrdinalIgnoreCase),"All scenarios use an isolated save file");
            if(day.inventory.Count(IngredientKind.Bun)==0)
            {
                var target=Object.FindObjectsByType<StockSlot>(FindObjectsSortMode.None).First(s=>!s.item&&!s.fridge&&s.storage==SlotStorage.DryShelf&&!StockArea.IsWarehouse(s));
                var go=Instantiate(day.delivery.catalogue.products[2].ingredient.gameObject);day.saves.Register(go,2);var item=go.GetComponent<StockItem>();item.ingredient=IngredientKind.Bun;item.units=24;target.Put(item);
            }
            day.saves.Save("Recovery baseline");Time.timeScale=4;
            yield return ResetFixture();
            var site=lane.prepSite;var player=Object.FindFirstObjectByType<CookingPlayerAction>();
            Check(site.TryClaim(first.worker)&&!site.TryClaim(second.worker),"Preparation reservation excludes a second cook");
            var board=site.GetComponentInParent<KitchenAppliance>();
            Check(board.NpcUsing,"Player interaction recognizes a reserved preparation board before cooking starts");
            Check(!player.CanBegin(board,out var why)&&why.Contains("giữ chỗ"),"Player cannot take an NPC-reserved chopping board");
            site.Release(first.worker);Check(site.TryClaim(player),"Player can reserve board once NPC releases it");site.Release(player);

            yield return ResetFixture();ContinueBurger(BurgerStep.Bun);
            var source=day.tasks.IngredientSource(IngredientKind.Lettuce);var lettuce=source.item;int lettuceUnits=lettuce.units;source.item=null;lettuce.gameObject.SetActive(false);
            foreach(var extra in day.inventory.StoredSlots.Where(s=>s.item.ingredient==IngredientKind.Lettuce).ToArray()){extra.item.gameObject.SetActive(false);extra.item=null;}
            int beefBefore=day.inventory.Count(IngredientKind.Beef);
            Check(first.worker.Assign(EmployeeJob.MakeBurger),"Cook accepts partially completed burger while ingredient missing");
            yield return Until(()=>first.worker.Status.Contains("Chờ tiếp"),3,"Cook reports missing ingredient and waits without resetting recipe");
            Check(lane.workflow.Step==BurgerStep.Bun&&day.inventory.Count(IngredientKind.Beef)==beefBefore,"Waiting preserves partial recipe and meat count");
            lettuce.gameObject.SetActive(true);source.Put(lettuce);
            yield return Until(()=>!first.worker.IsBusy,180,"Cook resumes after lettuce is replenished");
            Check(first.worker.LastJobSucceeded&&lane.workflow.Step==BurgerStep.CompleteOnTable,"Replenished ingredient finishes the same burger");
            Check(day.inventory.Count(IngredientKind.Beef)==beefBefore&&day.inventory.Count(IngredientKind.Lettuce)==lettuceUnits-1,"Resuming consumes one lettuce portion and no additional meat");
            Check(!site.Occupant&&!first.worker.PreparationSite,"Completion releases prep reservation");

            yield return ResetFixture();ContinueBurger(BurgerStep.Bun);
            var raw=day.inventory.StoredSlots.First(s=>s.item.canCut&&s.item.ingredient!=IngredientKind.Lettuce);var rawItem=raw.item;raw.item=null;board.Restore(rawItem,false,0);
            int lettuceBefore=day.inventory.Count(IngredientKind.Lettuce);
            Check(first.worker.Assign(EmployeeJob.MakeBurger),"Cook starts with player's ingredient occupying assigned board");
            yield return Until(()=>!first.worker.IsBusy,180,"Busy board wait ends at configured timeout");
            Check(!first.worker.LastJobSucceeded&&lane.workflow.Step==BurgerStep.Bun&&day.inventory.Count(IngredientKind.Lettuce)==lettuceBefore,"Busy board preserves recipe and does not consume lettuce");
            Check(first.worker.Status.Contains("Thớt đang bận")&&!site.Occupant,"Busy board gives a reason and leaves no reservation");
            board.Restore(null,false,0);raw.Put(rawItem);
            Check(first.worker.Assign(EmployeeJob.MakeBurger),"Cook retries after player clears the board");
            yield return Until(()=>!first.worker.IsBusy,180,"Cook finishes after board becomes available");
            Check(first.worker.LastJobSucceeded,"Cleared board is usable again");

            yield return ResetFixture();var ticket=Ticket();Claim(first,ticket);beefBefore=day.inventory.Count(IngredientKind.Beef);
            Check(first.worker.Assign(EmployeeJob.MakeBurger),"First cook starts actual ticket");
            yield return Until(()=>lane.workflow.Step==BurgerStep.FirstSide,180,"First cook consumes meat and starts grilling");
            first.SetRole(StaffRole.Stock);
            Check(ticket.state==TicketState.Printed&&!ticket.owner&&!lane.cook&&!lane.workflow.EmployeeOwns,"Role change requeues ticket and releases station ownership");
            Check(!first.worker.IsBusy&&!first.worker.LastJobSucceeded&&!first.worker.WorkAnimation.HasValue&&!site.Occupant,"Interrupted worker releases animation and preparation locks");
            Claim(second,ticket);Check(second.worker.Assign(EmployeeJob.MakeBurger),"Replacement cook accepts existing in-progress recipe");
            yield return Until(()=>!second.worker.IsBusy,240,"Replacement cook finishes existing meat");
            Check(second.worker.LastJobSucceeded&&lane.workflow.Step==BurgerStep.CompleteOnTable&&day.inventory.Count(IngredientKind.Beef)==beefBefore-1,"Role handoff cooks exactly one meat portion");

            yield return ResetFixture();ticket=Ticket(false,true);Claim(first,ticket);
            var drink=Object.FindObjectsByType<SideDishStation>(FindObjectsSortMode.None).First(s=>s.kind==MealKind.Drink);drink.ReturnReady(7.5f);
            var prepare=StartCoroutine(MealService.Current.Prepare(first,ticket,MealKind.Drink));
            yield return Until(()=>first.sideKind==MealKind.Drink,60,"Cook carries prepared drink for a real ticket");
            day.tasks.CancelTicket(ticket);yield return null;
            Check(!first.currentTicket&&!lane.cook&&!drink.owner&&!first.sideVisual,"Customer cancellation releases ticket, side station and held prop");
            Check(drink.ready&&Mathf.Abs(drink.cost-7.5f)<.001f,"Cancelled prepared drink returns to station without charging again");StopCoroutine(prepare);

            yield return ResetFixture();site=lane.prepSite;
            var blocker=GameObject.CreatePrimitive(PrimitiveType.Cube);blocker.name="Recovery fixture blocked stance";blocker.transform.position=site.StandPosition+Vector3.up;blocker.transform.localScale=new Vector3(3,2,3);
            Physics.SyncTransforms();day.customers.InvalidateNavigation();yield return first.worker.motor.WalkTo(site.StandPosition,true);
            Check(!first.worker.motor.Arrived&&!string.IsNullOrEmpty(first.worker.motor.BlockedReason)&&first.worker.motor.agent.isStopped,"Blocked destination fails safely with a reason and no stale path");
            blocker.SetActive(false);Destroy(blocker);Physics.SyncTransforms();day.customers.InvalidateNavigation();yield return first.worker.motor.WalkTo(site.StandPosition,true);
            Check(first.worker.motor.Arrived,"NPC reaches workstation after obstacle is removed");
            source=day.tasks.IngredientSource(IngredientKind.Beef);source.reserved=true;beefBefore=day.inventory.Count(IngredientKind.Beef);float cost=day.ingredientCost;
            Check(!day.inventory.Consume(IngredientKind.Beef,source)&&day.inventory.Count(IngredientKind.Beef)==beefBefore&&day.ingredientCost==cost,"Preferred ingredient cannot consume another employee's reserved stock");source.reserved=false;

            yield return ResetFixture();foreach(var member in day.tasks.staff){member.enabled=true;member.SetRole(member.openingRole);member.worker.resourceWaitSeconds=45;member.worker.stationWaitSeconds=20;}
            day.customers.enabled=true;day.customers.spawnInterval=6;day.customers.patienceRange=new Vector2(600,600);
            int paid=0,paidTotal=0;Action<int> payment=amount=>{paid++;paidTotal+=amount;};day.SalePaid+=payment;
            Check(day.shop.ToggleOpen(),"Shop opens normally after all recovery scenarios");
            yield return Until(()=>day.sales>=3,420,"Real NPCs still complete at least three customer orders");
            Check(paid==day.sales&&paidTotal==day.revenue,"Customer payments remain exactly once after NPC recovery changes");day.SalePaid-=payment;
            Time.timeScale=1;File.AppendAllText(Report,failures==0?"DONE: PASS\n":"DONE: "+failures+" FAILURES\n");
        }
    }
}
#endif
