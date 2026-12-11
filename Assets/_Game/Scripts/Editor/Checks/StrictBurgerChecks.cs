#if UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using Object = UnityEngine.Object;

namespace FastFoodPrototype.Editor
{
    [InitializeOnLoad]
    public static class StrictBurgerChecks
    {
        const string Pending = "FastFood.StrictBurgerChecks";
        public static string Folder => Path.Combine(Directory.GetParent(Application.dataPath).Parent.Parent.FullName, "output", "StrictBurger");
        public static string Report => Path.Combine(Folder, Migration?"MigrationChecks.txt":"Checks.txt");
        public static bool Migration => SessionState.GetBool(Pending+".Migration",false);

        static StrictBurgerChecks()
        {
            EditorApplication.playModeStateChanged += state =>
            {
                if (state != PlayModeStateChange.EnteredPlayMode || !SessionState.GetBool(Pending, false)) return;
                SessionState.SetBool(Pending, false);
                new GameObject("Strict burger recipe checks").AddComponent<StrictBurgerRunner>();
            };
        }

        [MenuItem("Fast Food Prototype/Checks/Strict Burger Recipe")]
        [MenuItem("Fast Food Prototype/Checks/Kitchen Storage and Ingredient Loading")]
        public static void Run()=>Start(false);

        static void Start(bool migration)
        {
            if (EditorApplication.isPlaying || SceneManager.GetActiveScene().name != "Restaurant_District1")
                throw new InvalidOperationException("Open District 1 outside Play Mode first.");
            Directory.CreateDirectory(Folder);
            SessionState.SetBool(Pending+".Migration",migration);
            File.WriteAllText(Report, "Strict burger: preparation, animation completion, save/load and employee recovery\n");
            SessionState.SetBool(Pending, true);
            SessionState.SetBool("FastFood.SkipMenuOnce", true);
            SessionState.SetBool(Pending + ".Background", Application.runInBackground);
            Application.runInBackground = true;
            EditorApplication.isPlaying = true;
        }

        [MenuItem("Fast Food Prototype/Checks/Existing Save Kitchen Migration")]
        public static void RunMigration()
        {
            string source=Path.Combine(Application.persistentDataPath,"RestaurantStage4","slot1.json");
            if(!File.Exists(source))throw new InvalidOperationException("No existing save to inspect.");
            Directory.CreateDirectory(Folder);
            File.Copy(source,Path.Combine(Folder,"ExistingSaveCopy.json"),true);
            Start(true);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void BeforeLoad()
        {
            if (SessionState.GetBool(Pending, false)) SceneManager.sceneLoaded += Prepare;
        }

        static void Prepare(Scene scene, LoadSceneMode mode)
        {
            SceneManager.sceneLoaded -= Prepare;
            var day = Object.FindFirstObjectByType<ShopDay>();
            if (!day) return;
            day.saves.loadOnStart = Migration;
            day.saves.pathOverride = Path.Combine(Folder, Migration?"ExistingSaveCopy.json":"Fixture.json");
            day.gameMinutesPerSecond = 0;
            day.minutes = 600;
        }

        public static void Finish(int failures)
        {
            File.AppendAllText(Report, failures == 0 ? "DONE: PASS\n" : "DONE: " + failures + " FAILURES\n");
            Application.runInBackground = SessionState.GetBool(Pending + ".Background", false);
            Time.timeScale = 1;
            EditorApplication.isPlaying = false;
        }
    }

    public sealed class StrictBurgerRunner : MonoBehaviour
    {
        ShopDay day;
        BurgerWorkflow flow;
        CookingPlayerAction action;
        int failures;
        float began;
        bool finished;
        bool sideFinished;
        Keyboard testKeyboard;
        bool changedInputSettings;
        InputSettings.BackgroundBehavior previousBackground;
        InputSettings.EditorInputBehaviorInPlayMode previousEditorInput;

        void OnDestroy()
        {
            if(testKeyboard!=null)InputSystem.RemoveDevice(testKeyboard);
            if(!changedInputSettings)return;
            InputSystem.settings.backgroundBehavior=previousBackground;
            InputSystem.settings.editorInputBehaviorInPlayMode=previousEditorInput;
        }

        void Check(bool value, string message)
        {
            File.AppendAllText(StrictBurgerChecks.Report, (value ? "PASS " : "FAIL ") + message + "\n");
            if (!value) failures++;
        }

        void Update()
        {
            if (!finished && began > 0 && Time.realtimeSinceStartup - began > 180)
            {
                Check(false, "Playtest timed out; inspect Unity Console for the last action");
                Finish();
            }
        }

        void Finish()
        {
            if (finished) return;
            finished = true;
            StrictBurgerChecks.Finish(failures);
        }

        IEnumerator Until(Func<bool> condition, float seconds, string message)
        {
            float start = Time.time;
            while (!condition() && Time.time - start < seconds) yield return null;
            Check(condition(), message);
        }

        IEnumerator Act(BurgerAction operation, BurgerStep expected)
        {
            var before = flow.Step;
            Check(flow.TryAction(operation), "Starts player action " + operation + " from " + before);
            Check(flow.IsPreparing && flow.Step == before, "Recipe waits for " + operation + " animation");
            Check(!flow.TryAction(operation) && flow.Step == before, "Repeated input cannot duplicate " + operation);
            yield return null;
            var driver = action.GetComponent<CookingNpcAnimation>();
            Check(driver && driver.IsActive, "Player cooking animation is active for " + operation);
            yield return Until(() => !flow.IsPreparing, 10, "Finishes player action " + operation);
            Check(flow.Step == expected, "Correct next recipe step: " + expected);
        }
        IEnumerator PrepareFries(StaffMember member,OrderTicket ticket)
        {
            sideFinished=false;
            yield return MealService.Current.Prepare(member,ticket,MealKind.Fries);
            sideFinished=true;
        }

        StockSlot EnsureIngredient(IngredientKind kind)
        {
            var slot = day.inventory.StoredSlots.FirstOrDefault(s => s.item.ingredient == kind);
            if (!slot)
            {
                var host = new GameObject("Recipe fixture slot " + kind);
                slot = host.AddComponent<StockSlot>();
                slot.carry = day.burger.carry;
                slot.storage = SlotStorage.Worktop;
                slot.anchor = host.transform;
                host.transform.position = new Vector3(-5, .8f, 20);
                PersistIdentity.Ensure(host, "strict-burger/slot/" + kind);
                var item = new GameObject("Recipe fixture " + kind).AddComponent<StockItem>();
                item.ingredient = kind;
                item.displayName = kind.ToString();
                item.portionCost = 2;
                PersistIdentity.Ensure(item.gameObject, "strict-burger/stock/" + kind);
                slot.Put(item);
            }
            slot.item.units = 12;
            slot.reserved = false;
            return slot;
        }

        void MovePlayer(Vector3 position)
        {
            var controller = action.GetComponent<CharacterController>();
            controller.enabled = false;
            action.transform.position = position;
            controller.enabled = true;
        }

        IEnumerator Start()
        {
            began = Time.realtimeSinceStartup;
            while (!ShopDay.Current || !ShopDay.Current.ready || !CityLifeController.Current || !CityLifeController.Current.Ready)
                yield return null;
            yield return null;
            day = ShopDay.Current;
            if(StrictBurgerChecks.Migration)
            {
                var data=JsonUtility.FromJson<DaySaveData>(File.ReadAllText(day.saves.SavePath));
                Check(day.saves.LoadedOnStart&&day.day==data.day&&day.shop.Money==data.money,"Existing save loads from a copy and preserves day and money");
                foreach(var fridge in Object.FindObjectsByType<KitchenFridge>(FindObjectsSortMode.None))
                    Check(fridge.GetComponentsInChildren<StockSlot>().Where(s=>s.item).All(s=>s.Fits(s.item)),"Legacy inventory respects the new profile: "+fridge.stationName);
                foreach(var savedLane in day.tasks.lanes)
                    Check(savedLane.grillSite.gameObject.activeInHierarchy&&savedLane.grillSite.transform.position.x<-9&&Vector3.Distance(savedLane.grillSite.transform.position,savedLane.workflow.grillPatty.transform.position)<.2f,
                        "Saved layout keeps lane "+savedLane.index+" attached to the relocated oven");
                foreach (var savedLane in day.tasks.lanes)
                    Check(savedLane.pickupSite.transform.parent.name == "Prop_KitchenTable_01" &&
                        savedLane.workflow.pickupTray && savedLane.workflow.pickupTray.transform.IsChildOf(savedLane.pickupSite.transform),
                        "Loaded save keeps the whole pickup tray on the prep table for lane " + savedLane.index);
                Check(!Object.FindObjectsByType<StockItem>(FindObjectsSortMode.None).Any(s=>s.GetComponent<PersistIdentity>()&&s.GetComponent<PersistIdentity>().id.StartsWith("district-kitchen/stock/")&&!s.GetComponentInParent<StockSlot>()),
                    "Old save does not gain visible or usable phantom starter piles");
                data.burgerStep=BurgerStep.RawHeld;data.batchCost=7;
                foreach(var stock in data.stock)stock.held=false;
                File.WriteAllText(day.saves.SavePath,JsonUtility.ToJson(data));
                Check(day.saves.Load(),"Legacy carried-meat recipe loads from a temporary copy");
                Check(day.burger.Step==BurgerStep.Empty&&day.burger.carry.Held&&day.burger.carry.Held.IsRaw(IngredientKind.Beef)&&day.burger.carry.Held.portionCost==0,
                    "Old carried meat becomes a real prepaid portion instead of blocking the new recipe");
                float previousCost=day.ingredientCost;
                Time.timeScale=4;
                Check(day.burger.TryAction(BurgerAction.Grill),"Migrated meat can be placed into the real oven");
                yield return Until(()=>!day.burger.IsPreparing,8,"Migrated meat placement animation finishes");
                Check(day.burger.Step==BurgerStep.FirstSide&&Mathf.Approximately(day.ingredientCost,previousCost)&&day.burger.batchCost==7,
                    "Migration preserves the original recipe cost without charging for meat twice");
                Finish();yield break;
            }
            day.shop.SetOpen(false);
            day.customers.enabled = false;
            day.customers.ClearForLoad();
            foreach (var member in day.tasks.staff)
            {
                member.CancelWork();
                member.enabled = false;
                member.gameObject.SetActive(false);
            }
            flow = day.burger;
            action = flow.carry.GetComponent<CookingPlayerAction>();
            action.InitializeAnimation();
            Time.timeScale = 4;
            Check(day.saves.SavePath == Path.Combine(StrictBurgerChecks.Folder, "Fixture.json"), "Uses isolated save, never the player's slot");
            Check(!GameMenuUI.IsOpen, "Main menu does not block recipe checks");
            foreach (var kind in new[] { IngredientKind.Beef, IngredientKind.Bun, IngredientKind.Lettuce, IngredientKind.Sauce }) EnsureIngredient(kind);
            var vegetables = day.inventory.StoredSlots.First(s => s.item.ingredient == IngredientKind.Lettuce);
            var lettuce = vegetables.item;
            lettuce.washed = lettuce.processed = false;
            lettuce.visualState = 0;
            flow.Restore(BurgerStep.Empty, 0, 0, new bool[0], 0, new float[0]);
            Check(!flow.TryAction(BurgerAction.Sauce) && !flow.TryAction(BurgerAction.Order), "Cannot season or deliver an empty burger");

            int beef = day.inventory.Count(IngredientKind.Beef);
            float cost = day.ingredientCost;
            previousBackground=InputSystem.settings.backgroundBehavior;
            previousEditorInput=InputSystem.settings.editorInputBehaviorInPlayMode;
            changedInputSettings=true;
            InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
            InputSystem.settings.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            testKeyboard=InputSystem.AddDevice<Keyboard>("StrictRecipeKeys");
            testKeyboard.MakeCurrent();
            yield return null;
            var firstAction=flow.requireCarriedMeat?BurgerAction.Grill:BurgerAction.RawPatty;
            if(flow.requireCarriedMeat)
            {
                Check(!flow.TryAction(BurgerAction.RawPatty)&&!flow.TryAction(BurgerAction.Grill),"Cannot cook meat without physically taking it from its fridge");
                var meatSource=day.inventory.StoredSlots.First(s=>s.item.ingredient==IngredientKind.Beef);
                if(meatSource.fridge)meatSource.fridge.SetOpen(true);
                Check(flow.carry.Take(meatSource)&&flow.carry.Held.units==1,"Taking meat dispenses one physical portion and leaves bulk stock in the fridge");
                beef=day.inventory.Count(IngredientKind.Beef);
            }
            if (flow.requireCarriedMeat)
            {
                var playerLane = day.tasks.lanes.Single(l => l.workflow == flow);
                var eye = playerLane.grillSite.StandPosition + Vector3.up * 1.61f;
                Physics.SyncTransforms();
                var hitGrill = Physics.Raycast(eye, playerLane.grillSite.transform.position - eye, out var hit, 3,
                    Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
                var target = hitGrill ? hit.collider.GetComponentInParent<BurgerStation>() : null;
                Check(target && target.workflow == flow && target.Prompt.Contains("Đặt phần thịt"),
                    "Aiming at the actual grill surface offers to load the meat");
                if (target) target.Interact();
                Check(flow.IsPreparing, "Using the grill hit by the ray starts loading the meat");
            }
            else Check(flow.TryAction(firstAction), "Can start loading raw meat");
            if(GameBindings.Snapshot()[GameAction.Cancel].key==Key.Escape)
            {
                InputSystem.QueueStateEvent(testKeyboard,new KeyboardState(Key.Escape));
                yield return null;
                yield return null;
                InputSystem.QueueStateEvent(testKeyboard,new KeyboardState());
                yield return null;
                Check(action.Cancelled&&!GameMenuUI.IsOpen,"Esc cancels cooking without opening the pause menu");
            }
            else action.Cancel();
            InputSystem.RemoveDevice(testKeyboard);testKeyboard=null;
            Check(!flow.IsPreparing && flow.Step == BurgerStep.Empty && day.inventory.Count(IngredientKind.Beef) == beef && day.ingredientCost == cost,
                "Cancelling before completion consumes no meat and advances no recipe step");
            yield return Act(firstAction,flow.requireCarriedMeat?BurgerStep.FirstSide:BurgerStep.RawHeld);
            if(!flow.requireCarriedMeat)yield return Act(BurgerAction.Grill, BurgerStep.FirstSide);
            Check(!flow.TryAction(BurgerAction.Grill) && !flow.TryAction(BurgerAction.PickupTray), "Cannot flip early or remove partly cooked meat");
            yield return Until(() => flow.Step == BurgerStep.FlipRequired, 8, "First side finishes before flipping is allowed");
            yield return Act(BurgerAction.Grill, BurgerStep.SecondSide);
            Check(!flow.TryAction(BurgerAction.PickupTray), "Cannot take meat before the second side finishes");
            yield return Until(() => flow.Step == BurgerStep.Cooked, 8, "Second side finishes before meat is ready");
            yield return Act(BurgerAction.Grill, BurgerStep.TrayAtGrill);
            yield return Act(BurgerAction.PickupTray, BurgerStep.TrayHeld);
            if (flow.pickupTray)
            {
                Check(!flow.pickupTray.activeInHierarchy && flow.heldPattyTray.activeInHierarchy,
                    "Taking the meat tray removes the whole tray from the table and shows the carried tray");
                var carriedTray = flow.heldPattyTray.GetComponentsInChildren<Renderer>().First(r => r.name == "Tray_01");
                yield return null;
                var beforeTray = carriedTray.bounds.center;
                var beforePlayer = action.transform.position;
                MovePlayer(beforePlayer + Vector3.right * .4f);
                yield return null;
                yield return null;
                Check(Vector3.Distance(carriedTray.bounds.center - beforeTray, Vector3.right * .4f) < .15f,
                    "The visible carried tray follows the player away from the table");
                MovePlayer(beforePlayer);
            }
            yield return Act(BurgerAction.Workbench, BurgerStep.TrayOnTable);
            if (flow.pickupTray)
                Check(!flow.pickupTray.activeInHierarchy && !flow.heldPattyTray.activeInHierarchy && flow.assemblyTray.activeInHierarchy,
                    "Putting down the whole tray shows it only at the assembly table");
            Check(!flow.TryAction(BurgerAction.Patty), "Cannot skip the bottom bun and vegetables");
            yield return Act(BurgerAction.Bun, BurgerStep.Bun);
            int portions = lettuce.units;
            cost = day.ingredientCost;
            Check(!flow.TryAction(BurgerAction.Lettuce) && lettuce.units == portions && day.ingredientCost == cost,
                "Raw lettuce is rejected without charging ingredients");
            Check(!flow.TryAction(BurgerAction.Sauce), "Cannot skip prepared lettuce and cooked patty");

            var sink = Object.FindObjectsByType<KitchenAppliance>(FindObjectsSortMode.None).First(a => a.process == KitchenProcess.Wash);
            var board = Object.FindObjectsByType<KitchenAppliance>(FindObjectsSortMode.None).First(a => a.process == KitchenProcess.Cut && a.GetComponentInChildren<KitchenWorkPoint>());
            sink.duration = board.duration = 1;
            if(vegetables.fridge)vegetables.fridge.SetOpen(true);
            Check(flow.carry.Take(vegetables), "Player takes lettuce for preparation");
            lettuce=flow.carry.Held;
            portions=lettuce.units;
            board.Interact();
            Check(!board.Item && flow.carry.Held == lettuce && !lettuce.processed, "Cutting before washing is blocked");
            sink.Interact();
            Check(sink.Item == lettuce && !lettuce.washed, "Starting a wash does not immediately clean lettuce");
            action.Cancel();
            float washing = sink.Elapsed;
            yield return new WaitForSeconds(.4f);
            Check(!lettuce.washed && Mathf.Approximately(sink.Elapsed, washing), "Cancelled washing does not finish unattended");
            sink.Interact();
            yield return Until(() => sink.Ready, 4, "Washing resumes and completes with the player");
            yield return null;
            sink.Interact();
            Check(flow.carry.Held == lettuce && lettuce.washed && !lettuce.ReadyForBurger, "Washed but uncut lettuce is still not a burger ingredient");
            MovePlayer(board.GetComponentInChildren<KitchenWorkPoint>().StandPosition);
            board.Interact();
            yield return Until(() => board.Ready, 4, "Washed lettuce can be cut at the actual board");
            yield return null;
            board.Interact();
            Check(flow.carry.Held == lettuce && lettuce.ReadyForBurger, "Only washed and cut lettuce becomes usable");
            if(vegetables.item)vegetables=Object.FindObjectsByType<StockSlot>(FindObjectsSortMode.None).First(s=>s!=vegetables&&!s.item&&!s.reserved&&s.fridge&&s.HasRoomFor(lettuce));
            Check(flow.carry.Place(vegetables), "Prepared lettuce returns to a kitchen slot");

            Check(flow.TryAction(BurgerAction.Lettuce), "Starts adding prepared lettuce");
            Check(day.saves.Save("Strict burger pending animation"), "Save captures a recipe during an unfinished action");
            action.Cancel();
            lettuce.washed = false;
            Check(day.saves.Load(), "Pending-action save reloads successfully");
            yield return null;
            lettuce=vegetables.item;
            Check(flow.Step == BurgerStep.Bun && !flow.IsPreparing && lettuce.ReadyForBurger && lettuce.units == portions,
                "Load restores prep flags and the last completed step without consuming twice");
            yield return Act(BurgerAction.Lettuce, BurgerStep.Lettuce);
            Check(lettuce.units == portions - 1, "Adding prepared lettuce consumes exactly one portion");
            yield return Act(BurgerAction.Patty, BurgerStep.Patty);
            yield return Act(BurgerAction.Sauce, BurgerStep.Sauce);
            Check(!flow.TryAction(BurgerAction.Order), "A burger without its top bun cannot be delivered");
            yield return Act(BurgerAction.Workbench, BurgerStep.CompleteOnTable);
            yield return Act(BurgerAction.Workbench, BurgerStep.CompleteHeld);
            var customer = new GameObject("Strict burger customer").AddComponent<CustomerActor>();
            customer.enabled = false;
            customer.director = day.customers;
            customer.slot = 0;
            customer.arrived = customer.OrderAccepted = true;
            customer.order = new MenuOrder { burger = true };
            day.customers.actors[0] = customer;
            yield return Act(BurgerAction.Order, BurgerStep.Empty);
            Check(flow.DeliveredCount == 1 && flow.orderBurgers[0].activeSelf && !flow.TryAction(BurgerAction.Order), "Exactly one complete burger reaches the customer's tray");
            Check(MealService.Current.Collect(customer), "Customer can collect the completed burger");
            day.customers.ClearForLoad();

            // Exercise the NPC path with actual navigation and animations, including cancellation during washing.
            var cook = day.tasks.staff.First();
            cook.gameObject.SetActive(true);
            cook.enabled = false;
            var lane = day.tasks.lanes.First(l => l.index > 0);
            cook.worker.workflow = lane.workflow;
            cook.worker.lane = lane;
            lane.workflow.Restore(BurgerStep.Bun, 0, 0, new bool[0], 12, new float[0]);
            vegetables=day.inventory.StoredSlots.First(s=>s.item.ingredient==IngredientKind.Lettuce);
            lettuce=vegetables.item;
            lettuce.washed = lettuce.processed = false;
            lettuce.visualState = 0;
            portions = lettuce.units;
            Check(cook.worker.Assign(EmployeeJob.MakeBurger), "Employee accepts a partial recipe");
            yield return Until(() => cook.worker.WorkAnimation == CookingTestAction.WashingLoop || !cook.worker.IsBusy, 80, "Employee reaches vegetable preparation");
            Check(cook.worker.WorkAnimation == CookingTestAction.WashingLoop, "Employee washes raw lettuce first");
            cook.worker.EndShift();
            Check(!vegetables.reserved && !cook.worker.PreparationSite && lettuce.units == portions && lane.workflow.Step == BurgerStep.Bun,
                "Interrupted employee releases stock and board without skipping or consuming lettuce");
            Check(cook.worker.Assign(EmployeeJob.MakeBurger), "Another attempt can resume the same partial burger");
            yield return Until(() => !cook.worker.IsBusy, 100, "Employee completes washing, cutting and assembly");
            Check(cook.worker.LastJobSucceeded && lane.workflow.Step == BurgerStep.CompleteOnTable && lettuce.ReadyForBurger && lettuce.units == portions - 1,
                "Employee produces a burger only after real preparation and consumes one portion");

            var fridges=Object.FindObjectsByType<KitchenFridge>(FindObjectsSortMode.None);
            Check(fridges.Length==3,"Kitchen has exactly three dedicated fridges");
            foreach(var fridge in fridges)
            {
                var slots=fridge.GetComponentsInChildren<StockSlot>();
                Check(slots.All(s=>s.dispenseOne&&s.maxUnits==64&&s.allowedIngredients.Length>0),"Dedicated storage profile and large stack capacity: "+fridge.stationName);
                Check(slots.Where(s=>s.item).All(s=>s.Fits(s.item)),"Every stored ingredient matches its fridge: "+fridge.stationName);
            }
            foreach(var kitchenLane in day.tasks.lanes)
            {
                Check(kitchenLane.workflow.requireCarriedMeat&&kitchenLane.grillSite.transform.GetComponentInParent<BurgerStation>()&&kitchenLane.grillSite.transform.position.x<-9,
                    "Cooking lane "+kitchenLane.index+" uses the actual oven, not the old counter");
                Check(kitchenLane.pickupSite.transform.parent.name == "Prop_KitchenTable_01" && kitchenLane.workflow.pickupTray &&
                    Vector3.Distance(kitchenLane.workflow.pickupTray.GetComponent<Renderer>().bounds.center, kitchenLane.pickupSite.transform.position) < .2f,
                    "Cooked meat and tray use the empty prep table for lane " + kitchenLane.index);
            }
            Check(!Object.FindObjectsByType<BurgerStation>(FindObjectsSortMode.None).Any(s=>s.action==BurgerAction.RawPatty),"Old counter meat supply has no active interaction");

            var fryer=Object.FindObjectsByType<SideDishStation>(FindObjectsSortMode.None).First(s=>s.kind==MealKind.Fries);
            Check(fryer.requireCarriedPotato&&!fryer.StartBatch(),"Fryer refuses to create fries from stock elsewhere without carrying potatoes");
            var potatoes=day.inventory.StoredSlots.First(s=>s.fridge&&s.item.ingredient==IngredientKind.Potato); // kho khô cũng có khoai: chọn đúng tủ đang kiểm tra
            potatoes.fridge.SetOpen(true);
            int potatoTotal=day.inventory.Count(IngredientKind.Potato);
            Check(flow.carry.Take(potatoes)&&flow.carry.Held.units==1&&day.inventory.Count(IngredientKind.Potato)==potatoTotal-1,"Player physically takes one potato portion from the bread/potato fridge");
            var wrongSlot=fridges.SelectMany(f=>f.GetComponentsInChildren<StockSlot>()).First(s=>s.allowedIngredients.SequenceEqual(new[]{IngredientKind.Beef})&&!s.item);
            Check(!wrongSlot.CanAccept(flow.carry.Held),"Meat-only fridge refuses potatoes");
            Check(flow.carry.Place(potatoes)&&day.inventory.Count(IngredientKind.Potato)==potatoTotal,"Returning a portion stacks it without losing or duplicating stock");
            Check(flow.carry.Take(potatoes),"Player takes potatoes again for frying");
            cost=day.ingredientCost;
            float potatoCost=flow.carry.Held.portionCost;
            fryer.Interact();
            Check(fryer.busy&&!flow.carry.Held&&Mathf.Approximately(day.ingredientCost,cost+potatoCost),"Loading actual potatoes starts frying and charges one portion only");
            Check(!fryer.StartBatch(),"Repeated input cannot start another batch in an occupied fryer");
            yield return Until(()=>fryer.ready,12,"Frying timer completes at the actual fryer");
            yield return null;
            fryer.Interact();
            Check(MealService.Current.Held==MealKind.Fries,"Player collects the fried potato portion");
            MealService.Current.StowPlayer();

            lane.workflow.Restore(BurgerStep.Empty,0,0,new bool[0],0,new float[0]);
            Check(cook.worker.Assign(EmployeeJob.MakeBurger),"Employee begins a complete recipe using physical meat loading");
            yield return Until(()=>cook.worker.Held&&cook.worker.Held.ingredient==IngredientKind.Beef||!cook.worker.IsBusy,80,"Employee walks to the meat fridge and picks up a real portion");
            Check(cook.worker.Held&&cook.worker.Held.IsRaw(IngredientKind.Beef),"Employee carries a meat asset to the oven");
            yield return Until(()=>lane.workflow.Step==BurgerStep.FirstSide||!cook.worker.IsBusy,50,"Employee loads its carried meat into the actual oven");
            Check(lane.workflow.Step==BurgerStep.FirstSide&&Mathf.Abs(cook.transform.position.x-lane.grillSite.StandPosition.x)<1&&lane.grillSite.transform.position.x<-9,"Employee cooks at the new oven coordinates");
            Check(!lane.grillSite.GetComponentInParent<MovableEquipment>().CanMove(out _),"Cannot move the real oven while a cooking lane is using it");
            yield return Until(()=>!cook.worker.IsBusy,180,"Employee completes the full recipe through the new grill route"); // tuyến mới gần 120 giây, cần biên cho tránh nhau và hoạt ảnh
            Check(cook.worker.LastJobSucceeded&&lane.workflow.Step==BurgerStep.CompleteOnTable,"Complete employee burger succeeds after the kitchen move");
            var fryCustomer=new GameObject("Fries route customer").AddComponent<CustomerActor>();
            fryCustomer.enabled=false;fryCustomer.director=day.customers;fryCustomer.slot=0;fryCustomer.arrived=fryCustomer.OrderAccepted=true;
            fryCustomer.order=new MenuOrder{burger=false,fries=true,drink=false};day.customers.actors[0]=fryCustomer;
            var fryTicket=new GameObject("Fries route ticket").AddComponent<OrderTicket>();
            fryTicket.customer=fryCustomer;fryTicket.slot=0;fryTicket.state=TicketState.Printed;
            potatoTotal=day.inventory.Count(IngredientKind.Potato);
            StartCoroutine(PrepareFries(cook,fryTicket));
            yield return Until(()=>cook.worker.Held&&cook.worker.Held.ingredient==IngredientKind.Potato||sideFinished,80,"Employee collects potatoes before travelling to the fryer");
            Check(cook.worker.Held&&cook.worker.Held.IsRaw(IngredientKind.Potato),"Employee carries a real potato asset from the dedicated fridge");
            yield return Until(()=>sideFinished,100,"Employee completes the fridge-to-fryer-to-order-tray route");
            Check(cook.sideSucceeded&&MealService.Current.Has(0,MealKind.Fries)&&day.inventory.Count(IngredientKind.Potato)==potatoTotal-1,
                "Employee serves fries using exactly one physical potato portion");
            Finish();
        }
    }
}
#endif
