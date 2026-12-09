#if UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using Object=UnityEngine.Object;

namespace FastFoodPrototype.Editor
{
    [InitializeOnLoad]
    public static class IngredientStockPlaytest
    {
        const string Pending="FastFood.IngredientStockChecks",Backup=Pending+".Bindings";
        public static string Folder=>Path.Combine(Directory.GetParent(Application.dataPath).Parent.Parent.FullName,"output","IngredientStatus");
        static string Request=>Path.Combine(Folder,"Run.request");
        static IngredientStockPlaytest()
        {
            EditorApplication.playModeStateChanged+=state=>
            {
                if(state==PlayModeStateChange.EnteredPlayMode&&SessionState.GetBool(Pending,false))
                {SessionState.SetBool(Pending,false);new GameObject("Ingredient stock validation").AddComponent<IngredientStockRunner>();}
                if(state==PlayModeStateChange.EnteredEditMode&&SessionState.GetBool(Backup,false))
                {
                    if(SessionState.GetBool(Backup+".Has",false))PlayerPrefs.SetString(GameBindings.PreferenceKey,SessionState.GetString(Backup+".Value",""));else PlayerPrefs.DeleteKey(GameBindings.PreferenceKey);
                    PlayerPrefs.Save();GameBindings.Reload();SessionState.SetBool(Backup,false);
                }
            };
            EditorApplication.update+=CheckRequest;
        }
        static void CheckRequest()
        {
            if(EditorApplication.isCompiling||EditorApplication.isUpdating||!File.Exists(Request))return;
            if(EditorApplication.isPlaying){EditorApplication.isPlaying=false;return;}
            if(EditorApplication.isPlayingOrWillChangePlaymode)return;
            File.Delete(Request);
            if(SceneManager.GetActiveScene().name!="Restaurant_District1")
            {File.WriteAllText(Path.Combine(Folder,"Checks.txt"),"FAIL Open District 1 before running checks\n");return;}
            Run();
        }
        [MenuItem("Fast Food Prototype/Staff/Run Ingredient Stock Checks")]
        public static void Run()
        {
            if(EditorApplication.isPlaying||SceneManager.GetActiveScene().name!="Restaurant_District1")throw new InvalidOperationException("Open District 1 outside Play");
            if(!EditorSceneManager.SaveOpenScenes())throw new InvalidOperationException("Save the scene before checks");
            AssetDatabase.SaveAssets();Directory.CreateDirectory(Folder);
            SessionState.SetBool(Backup,true);SessionState.SetBool(Backup+".Has",PlayerPrefs.HasKey(GameBindings.PreferenceKey));SessionState.SetString(Backup+".Value",PlayerPrefs.GetString(GameBindings.PreferenceKey,""));
            SessionState.SetBool(Pending,true);EditorApplication.ExecuteMenuItem("Window/General/Game");SessionState.SetBool("FastFood.SkipMenuOnce", true); EditorApplication.isPlaying=true;
        }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Before(){if(SessionState.GetBool(Pending,false))SceneManager.sceneLoaded+=Prepare;}
        static void Prepare(Scene scene,LoadSceneMode mode)
        {SceneManager.sceneLoaded-=Prepare;var day=Object.FindFirstObjectByType<ShopDay>();day.saves.loadOnStart=false;day.saves.pathOverride=Path.Combine(Folder,"Fixture.json");day.gameMinutesPerSecond=0;day.minutes=600;}
    }
    public sealed class IngredientStockRunner:MonoBehaviour
    {
        ShopDay day;FPSController fps;Keyboard keyboard;Mouse mouse;int failures;
        string Report=>Path.Combine(IngredientStockPlaytest.Folder,"Checks.txt");
        void Check(bool ok,string message){File.AppendAllText(Report,(ok?"PASS ":"FAIL ")+message+"\n");if(!ok)failures++;}
        IEnumerator Frame(){yield return null;yield return null;}
        IEnumerator KeyTap(Key key){keyboard.MakeCurrent();mouse.MakeCurrent();InputSystem.QueueStateEvent(keyboard,new KeyboardState(key));yield return Frame();InputSystem.QueueStateEvent(keyboard,new KeyboardState());yield return Frame();}
        IEnumerator Until(Func<bool> condition,float seconds,string message)
        {float start=Time.realtimeSinceStartup;while(!condition()&&Time.realtimeSinceStartup-start<seconds)yield return null;Check(condition(),message);}
        IngredientStockStatus Row(IngredientKind kind)=>day.inventory.StockSnapshot().First(row=>row.kind==kind);
        string BoardText()=>string.Join("\n",day.GetComponentsInChildren<TMP_Text>(true).Where(text=>text.transform.GetComponentInParent<IngredientStockUI>()).Select(text=>text.text));
        StockItem Item(IngredientKind kind,int units,Transform parent=null)
        {var item=new GameObject("Stock fixture "+kind).AddComponent<StockItem>();item.ingredient=kind;item.units=units;item.displayName=FoodInventory.Name(kind);item.portionCost=2;item.transform.SetParent(parent?parent:transform);return item;}
        StockSlot Slot(StockItem item,bool warehouse=false,bool reserve=false)
        {
            var go=new GameObject("Stock fixture slot");go.transform.SetParent(transform);var slot=go.AddComponent<StockSlot>();slot.carry=day.burger.carry;
            if(warehouse)go.AddComponent<StockArea>().kind=StockAreaKind.Warehouse;
            slot.item=item;if(item)item.transform.SetParent(go.transform);slot.reserved=reserve;return slot;
        }
        void CheckFingerlessProps()
        {
            var citizen=Instantiate(Resources.Load<CityLifeConfig>("CityLifeConfig").citizenPrefabs[0]);
            try
            {
                var animator=citizen.GetComponentInChildren<Animator>();var motion=citizen.AddComponent<CookingNpcAnimation>();motion.enabled=false;motion.animator=animator;motion.Initialize();
                var props=citizen.AddComponent<CookingPropContact>();props.enabled=false;props.npc=motion;props.actor=animator;
                props.bowl=new GameObject("Test bowl").transform;props.bowl.SetParent(citizen.transform);
                props.spoon=new GameObject("Test spoon").transform;props.spoon.SetParent(citizen.transform);
                props.cup=new GameObject("Test cup").transform;props.cup.SetParent(citizen.transform);
                props.chair=new GameObject("Test chair").transform;props.chair.SetParent(citizen.transform);
                props.counter=new GameObject("Test counter").transform;props.counter.SetParent(citizen.transform);
                props.receivingPlate=new GameObject("Test plate").transform;props.receivingPlate.SetParent(citizen.transform);
                props.InitializeRig();
                Check(!animator.GetBoneTransform(HumanBodyBones.RightMiddleProximal),"Prop regression uses an actual Citizen without finger bones");
                var place=typeof(CookingPropContact).GetMethod("PlaceTools",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic);
                bool drink=true,eat=true;
                try{props.Prepare(CookingTestAction.Drinking);place.Invoke(props,new object[]{true});}catch(Exception exception){drink=false;File.AppendAllText(Report,exception.ToString()+"\n");}
                try{props.Prepare(CookingTestAction.EatingLoop);place.Invoke(props,new object[]{false});}catch(Exception exception){eat=false;File.AppendAllText(Report,exception.ToString()+"\n");}
                Check(drink,"Citizen without finger bones can hold a drinking cup without exceptions");
                Check(eat,"Citizen without finger bones can hold bowl and spoon without exceptions");
            }
            finally{citizen.SetActive(false);Destroy(citizen);}
        }
        IEnumerator Start()
        {
            Directory.CreateDirectory(IngredientStockPlaytest.Folder);File.WriteAllText(Report,"Ingredient overview and stock waiting integration checks\n");
            day=ShopDay.Current;while(!day.ready)yield return null;
            fps=Object.FindFirstObjectByType<FPSController>();keyboard=InputSystem.AddDevice<Keyboard>();mouse=InputSystem.AddDevice<Mouse>();
            try
            {
                day.shop.SetOpen(false);day.tasks.EndDay();day.customers.enabled=false;
                foreach(var member in day.tasks.staff){member.SetRole(StaffRole.None);member.enabled=false;}
                GameBindings.Save(GameBindings.Defaults());
                Check(day.saves.SavePath.StartsWith(IngredientStockPlaytest.Folder),"Checks use an isolated save, never the player's slot");
                Check(IngredientStockUI.Current&&GameBindings.Defaults()[GameAction.StockOverview].key==Key.K,"Inventory automatically installs the overview with default K");
                Check((int)GameAction.Drink==40,"Existing serialized control action IDs remain unchanged");
                Check(FoodInventory.Ingredients.Length==9&&!FoodInventory.Ingredients.Contains(IngredientKind.None),"Overview includes every one of the nine ingredient types");
                Check(FoodInventory.Name(IngredientKind.Cheese)=="phô mai"&&FoodInventory.Name(IngredientKind.Tomato)=="cà chua","Cheese and tomato have their own correct names");
                CheckFingerlessProps();
                fps.LockCursor();yield return KeyTap(Key.K);
                Check(IngredientStockUI.IsOpen&&ControlsMenu.BlocksGameplay&&!fps.CanControl&&Time.timeScale==0,"K opens the overview before ever opening settings and pauses gameplay");
                Check(BoardText().Contains("NGUYÊN LIỆU TRONG QUÁN")&&BoardText().Contains("Khoai tây"),"Actual table renders the ingredient names");
                PlayerInventory.Current.Open();if(CityDialogueUI.Current)CityDialogueUI.Current.Open(CityDialogueKind.Business);
                Check(!PlayerInventory.IsOpen&&!CityDialogueUI.IsOpen,"Inventory and city dialogue cannot stack over the stock overview");
                yield return KeyTap(Key.K);Check(!IngredientStockUI.IsOpen&&fps.CanControl&&Time.timeScale==1,"K closes and restores player control and simulation");
                yield return KeyTap(Key.K);yield return KeyTap(Key.Escape);
                Check(!IngredientStockUI.IsOpen&&Cursor.lockState==CursorLockMode.Locked,"Escape closes without leaking into the player's cursor shortcut");
                yield return KeyTap(Key.K);yield return KeyTap(Key.Enter);
                Check(ControlsMenu.IsOpen&&!IngredientStockUI.IsOpen&&Time.timeScale==0,"Enter still opens settings and safely takes over the overview");
                yield return KeyTap(Key.Enter);Check(!ControlsMenu.IsOpen&&Time.timeScale==1&&fps.CanControl,"Closing settings returns to the original gameplay state");
                var bindings=GameBindings.Defaults();bindings[GameAction.StockOverview]=new GameBinding(Key.J);GameBindings.Save(bindings);
                yield return KeyTap(Key.C);Check(!IngredientStockUI.IsOpen,"C remains available for crouch after rebinding stock overview");
                yield return KeyTap(Key.J);Check(IngredientStockUI.IsOpen&&BoardText().Contains("J / Esc"),"Saved replacement key opens the overview and updates its close hint");
                IngredientStockUI.Current.Close();yield return Frame();fps.CanControl=false;Time.timeScale=2;IngredientStockUI.Current.Open();IngredientStockUI.Current.Close();yield return Frame();
                Check(!fps.CanControl&&Time.timeScale==2,"Opening and closing preserve an already restricted player and non-default time scale");fps.CanControl=true;Time.timeScale=1;GameBindings.Save(GameBindings.Defaults());
                var baseline=Row(IngredientKind.Tomato);int beforeTotal=baseline.Total,beforeAvailable=baseline.available,beforeKitchen=baseline.kitchen,beforeWarehouse=baseline.warehouse,beforeOther=baseline.other;
                var kitchen=Slot(Item(IngredientKind.Tomato,5));var reserved=Slot(Item(IngredientKind.Tomato,3),false,true);var warehouse=Slot(Item(IngredientKind.Tomato,7),true);var loose=Item(IngredientKind.Tomato,4);var inBag=Item(IngredientKind.Tomato,6);PlayerInventory.Current.Store(inBag);
                var duplicate=Slot(kitchen.item);kitchen.item.transform.SetParent(kitchen.transform);
                var inactive=Item(IngredientKind.Tomato,100);inactive.gameObject.SetActive(false);Slot(inactive);
                var row=Row(IngredientKind.Tomato);
                Check(row.available==beforeAvailable+5&&row.kitchen==beforeKitchen+8,"Reserved kitchen stock is counted but excluded from usable portions");
                Check(row.warehouse==beforeWarehouse+7&&row.other==beforeOther+10,"Warehouse, loose stock and inactive bag stock are counted separately");
                Check(row.Total==beforeTotal+25,"Stock is not duplicated across stale slots, and inactive depleted items are excluded");
                var receiving=day.delivery.receivingSlots.FirstOrDefault(slot=>slot&&!slot.item);
                if(receiving)
                {
                    var package=CargoDelivery.Current.Create(10,true);receiving.Put(package.stock);var drinkBefore=Row(IngredientKind.DrinkBase);
                    Check(drinkBefore.receiving>=CargoDelivery.Current.catalogue.products[10].ingredient.units,"Sealed deliveries display actual portions inside the box");
                    receiving.item=null;package.gameObject.SetActive(false);Destroy(package.gameObject);
                }
                var advice=new IngredientStockStatus{kind=IngredientKind.Beef,warehouse=8};Check(day.inventory.StockAdvice(advice).Contains("kho sau"),"Existing warehouse stock advises replenishment rather than buying again");
                advice.warehouse=0;Check(day.inventory.StockAdvice(advice).Contains("Mua thêm"),"A genuinely empty ingredient advises purchasing on the PC");
                IngredientStockUI.Current.Open();IngredientStockUI.Current.Refresh();var oldUnits=kitchen.item.units;kitchen.item.units--;yield return new WaitForSecondsRealtime(.3f);
                Check(Row(IngredientKind.Tomato).Total==beforeTotal+24,"Live overview reflects quantity changes while open");kitchen.item.units=oldUnits;
                float cost=day.ingredientCost;int money=day.shop.Money;IngredientStockUI.Current.Refresh();IngredientStockUI.Current.Refresh();
                Check(day.ingredientCost==cost&&day.shop.Money==money,"Reading and refreshing the overview do not consume ingredients or money");IngredientStockUI.Current.Close();yield return Frame();
                PlayerInventory.Current.items.Remove(inBag);Destroy(inBag.gameObject);Destroy(kitchen.gameObject);Destroy(reserved.gameObject);Destroy(warehouse.gameObject);Destroy(duplicate.gameObject);Destroy(loose.gameObject);yield return Frame();
                var lan=day.tasks.staff.First(member=>member.displayName=="Lan");var lane=day.tasks.lanes.First(station=>station.index==1);
                var lettuce=day.inventory.StoredSlots.Where(slot=>slot.item.ingredient==IngredientKind.Lettuce).Select(slot=>slot.item).ToArray();foreach(var item in lettuce)item.gameObject.SetActive(false);
                lane.workflow.Restore(BurgerStep.Bun,0,0,new bool[0],12,new float[0]);lan.worker.workflow=lane.workflow;lan.worker.lane=lane;lan.worker.resourceWaitSeconds=45;
                Check(lan.worker.Assign(EmployeeJob.MakeBurger),"Cook starts a real recipe with lettuce temporarily unavailable");
                yield return Until(()=>lan.worker.WaitingIngredient==IngredientKind.Lettuce,8,"Cook reports the exact missing ingredient as structured state");
                Check(lan.CompactStatus=="Chờ rau xà lách","Compact staff label identifies lettuce instead of generic waiting");
                IngredientStockUI.Current.Open();IngredientStockUI.Current.Refresh();Check(BoardText().Contains("Lan: Chờ rau xà lách"),"C table identifies both waiting employee and missing ingredient");
                ScreenCapture.CaptureScreenshot(Path.Combine(IngredientStockPlaytest.Folder,"Overview.png"));yield return new WaitForSecondsRealtime(.4f);IngredientStockUI.Current.Close();yield return Frame();
                var source=lettuce.FirstOrDefault();if(!source){source=Item(IngredientKind.Lettuce,8);Slot(source);}else foreach(var item in lettuce)item.gameObject.SetActive(true);
                int lettuceBefore=day.inventory.Count(IngredientKind.Lettuce);cost=day.ingredientCost;
                yield return Until(()=>lane.workflow.Step>=BurgerStep.Lettuce,65,"Cook resumes the same recipe automatically after lettuce is replenished");
                Check(day.inventory.Count(IngredientKind.Lettuce)==lettuceBefore-1,"Resumed preparation consumes exactly one lettuce portion");
                Check(lan.WaitingIngredients.Length==0,"Lettuce shortage clears as soon as stock becomes available");lan.worker.EndShift();
                var missingStocks=day.inventory.StoredSlots.Where(slot=>slot.item.ingredient==IngredientKind.Cup||slot.item.ingredient==IngredientKind.DrinkBase).Select(slot=>slot.item).ToArray();foreach(var item in missingStocks)item.gameObject.SetActive(false);
                var actor=new GameObject("Ingredient checks customer").AddComponent<CustomerActor>();actor.enabled=false;actor.director=day.customers;actor.slot=0;actor.arrived=true;actor.order=new MenuOrder{drink=true};day.customers.actors[0]=actor;day.tasks.ReceiveOrder(actor);
                var drinkStation=Object.FindObjectsByType<SideDishStation>(FindObjectsSortMode.None).First(station=>station.kind==MealKind.Drink);drinkStation.Take();drinkStation.seconds=.2f;
                lan.worker.motor.Place(drinkStation.Approach);var prepare=StartCoroutine(MealService.Current.Prepare(lan,actor.ticket,MealKind.Drink));
                yield return Until(()=>lan.WaitingIngredients.Length==2,20,"Drink preparation waits for both missing cup and drink base");
                Check(lan.CompactStatus=="Chờ ly + nước nền","Drink label lists both missing ingredients");
                foreach(var item in missingStocks.Where(item=>item.ingredient==IngredientKind.DrinkBase))item.gameObject.SetActive(true);
                if(!day.inventory.Available(IngredientKind.DrinkBase))Slot(Item(IngredientKind.DrinkBase,8));yield return Frame();
                Check(lan.CompactStatus=="Chờ ly"&&MealService.Current.MissingIngredients(MealKind.Drink)=="ly","Restocking the drink base leaves only cup as the actual shortage");
                foreach(var item in missingStocks.Where(item=>item.ingredient==IngredientKind.Cup))item.gameObject.SetActive(true);
                if(!day.inventory.Available(IngredientKind.Cup))Slot(Item(IngredientKind.Cup,8));int cups=day.inventory.Count(IngredientKind.Cup),water=day.inventory.Count(IngredientKind.DrinkBase);
                yield return Until(()=>lan.sideSucceeded,35,"Employee automatically prepares and delivers the drink after replenishment");
                Check(day.inventory.Count(IngredientKind.Cup)==cups-1&&day.inventory.Count(IngredientKind.DrinkBase)==water-1,"Drink resumption consumes one cup and one base, without duplicate consumption");
                Check(lan.WaitingIngredients.Length==0,"Waiting status clears after successful drink delivery");StopCoroutine(prepare);day.tasks.CancelTicket(actor.ticket);actor.gameObject.SetActive(false);Destroy(actor.gameObject);
                lan.SetIngredientWait(IngredientKind.Potato);lan.CancelWork();Check(lan.WaitingIngredients.Length==0&&lan.worker.WaitingIngredient==IngredientKind.None,"Role changes and cancellation clear stale ingredient waits");
                File.AppendAllText(Report,failures==0?"DONE: PASS\n":"DONE: "+failures+" FAILURES\n");
            }
            finally
            {if(IngredientStockUI.Current)IngredientStockUI.Current.Close();InputSystem.RemoveDevice(keyboard);InputSystem.RemoveDevice(mouse);Time.timeScale=1;EditorApplication.isPlaying=false;}
        }
    }
}
#endif
