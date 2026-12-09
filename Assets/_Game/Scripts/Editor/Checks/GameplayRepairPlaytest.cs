using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using Object=UnityEngine.Object;
namespace FastFoodPrototype.Editor
{
    [InitializeOnLoad] public static class GameplayRepairPlaytest
    {
        const string Pending="FastFood.GameplayRepairChecks";
        public static string Folder=>Path.Combine(Directory.GetParent(Application.dataPath).Parent.Parent.FullName,"output","GameplayRepairs");
        static GameplayRepairPlaytest(){EditorApplication.playModeStateChanged+=state=>{if(state==PlayModeStateChange.EnteredPlayMode&&SessionState.GetBool(Pending,false)){SessionState.SetBool(Pending,false);new GameObject("Gameplay repair checks").AddComponent<GameplayRepairRunner>();}};}
        [MenuItem("Fast Food Prototype/Run Gameplay Repair Checks")]
        public static void Run(){if(EditorApplication.isPlaying||SceneManager.GetActiveScene().name!="Restaurant_District1")throw new InvalidOperationException("Open District 1 outside Play");SessionState.SetBool(Pending,true);SessionState.SetBool("FastFood.SkipMenuOnce", true); EditorApplication.isPlaying=true;}
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]static void Before(){if(SessionState.GetBool(Pending,false))SceneManager.sceneLoaded+=Prepare;}
        static void Prepare(Scene s,LoadSceneMode m){SceneManager.sceneLoaded-=Prepare;var day=Object.FindFirstObjectByType<ShopDay>();day.saves.loadOnStart=false;day.saves.pathOverride=Path.Combine(Folder,"Fixture.json");day.minutes=600;day.gameMinutesPerSecond=0;}
    }
    public sealed class GameplayRepairRunner:MonoBehaviour
    {
        ShopDay day;FPSController fps;PlayerInteraction interaction;IUHThirdPerson third;KitchenCarry carry;CookingPlayerAction action;Keyboard keyboard;Mouse mouse;
        string Report=>Path.Combine(GameplayRepairPlaytest.Folder,"Checks.txt");
        void Check(bool ok,string text){File.AppendAllText(Report,(ok?"PASS ":"FAIL ")+text+"\n");}
        IEnumerator Frame(){yield return null;yield return new WaitForEndOfFrame();}
        void Keys(params Key[] keys){keyboard.MakeCurrent();mouse.MakeCurrent();InputSystem.QueueStateEvent(keyboard,new KeyboardState(keys));InputSystem.QueueStateEvent(mouse,new MouseState());}
        IEnumerator KeyTap(Key key){Keys(key);yield return Frame();Keys();yield return Frame();}
        void Capture(GameObject actor,string name)
        {
            var renderers=actor.GetComponentsInChildren<Renderer>();var layers=renderers.Select(r=>r.gameObject.layer).ToArray();
            var cameraObject=new GameObject("Repair inspection camera");var camera=cameraObject.AddComponent<Camera>();var rt=RenderTexture.GetTemporary(700,800,24);var previous=RenderTexture.active;
            var image=new Texture2D(700,800,TextureFormat.RGB24,false);
            try
            {
                foreach(var renderer in renderers)renderer.gameObject.layer=31;
                camera.cullingMask=1<<31;camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new Color(.08f,.1f,.13f);camera.fieldOfView=42;camera.nearClipPlane=.05f;
                var center=actor.transform.position+Vector3.up*.95f;cameraObject.transform.position=center+actor.transform.forward*2.7f+actor.transform.right*1.15f+Vector3.up*.2f;cameraObject.transform.LookAt(center);
                camera.targetTexture=rt;camera.Render();RenderTexture.active=rt;image.ReadPixels(new Rect(0,0,700,800),0,0);image.Apply();File.WriteAllBytes(Path.Combine(GameplayRepairPlaytest.Folder,name+".png"),image.EncodeToPNG());
            }
            finally{for(int i=0;i<renderers.Length;i++)if(renderers[i])renderers[i].gameObject.layer=layers[i];RenderTexture.active=previous;camera.targetTexture=null;RenderTexture.ReleaseTemporary(rt);Destroy(cameraObject);Destroy(image);}
        }
        void Move(Vector3 p,Vector3 look){var cc=fps.GetComponent<CharacterController>();cc.enabled=false;fps.transform.position=p;cc.enabled=true;var d=look-p;d.y=0;fps.transform.rotation=Quaternion.LookRotation(d);fps.CanControl=true;third.visual.localRotation=Quaternion.identity;}
        IEnumerator Aim(Vector3 point){yield return Frame();var delta=point-interaction.fpsCamera.transform.position;float pitch=-Mathf.Atan2(delta.y,new Vector2(delta.x,delta.z).magnitude)*Mathf.Rad2Deg;float current=Mathf.DeltaAngle(0,interaction.fpsCamera.transform.localEulerAngles.x);mouse.MakeCurrent();InputSystem.QueueStateEvent(mouse,new MouseState{delta=new Vector2(0,(current-pitch)/fps.mouseSensitivity)});yield return Frame();interaction.RefreshTarget();}
        IEnumerator Start()
        {
            Directory.CreateDirectory(GameplayRepairPlaytest.Folder);File.WriteAllText(Report,"Gameplay repairs · District 1\n");
            day=ShopDay.Current;while(!day.ready)yield return null;
            fps=Object.FindFirstObjectByType<FPSController>();interaction=fps.GetComponent<PlayerInteraction>();third=fps.GetComponent<IUHThirdPerson>();carry=fps.GetComponent<KitchenCarry>();action=fps.GetComponent<CookingPlayerAction>();
            keyboard=InputSystem.AddDevice<Keyboard>();mouse=InputSystem.AddDevice<Mouse>();
            try
            {
                day.customers.enabled=false;foreach(var s in day.tasks.staff){s.CancelWork();s.enabled=false;}
                Check(day.saves.SavePath.StartsWith(GameplayRepairPlaytest.Folder),"Uses isolated save");
                var station=Object.FindObjectsByType<SideDishStation>(FindObjectsSortMode.None).First(s=>s.kind==MealKind.Fries);
                Move(station.Approach,station.WorkContact);fps.LockCursor();yield return Aim(station.WorkContact);
                fps.UnlockCursor();yield return Frame();
                Check(interaction.Target==station&&!string.IsNullOrEmpty(fps.GetComponent<ContextInteractionHint>().CurrentHint),"Nearby interaction hint works before opening settings, even with cursor unlocked");
                var defaults=GameBindings.Defaults();
                Check(defaults[GameAction.Interact].key==Key.E&&defaults[GameAction.DropItem].key==Key.G&&defaults[GameAction.PickupNearby].key==Key.F,"E interacts, G drops, and F picks nearby items");
                Check(defaults[GameAction.StowItem].key==Key.Q&&defaults[GameAction.ContextAction].key==Key.Y&&defaults[GameAction.UseBicycle].key==Key.N,"Q stores items; F has no contextual or bicycle binding conflict");
                Check(defaults.Where(pair=>pair.Key!=GameAction.StowItem).All(pair=>!pair.Value.Same(defaults[GameAction.StowItem])),"Q is not shared with another default action");
                Check(defaults[GameAction.Crawl].key==Key.C&&defaults[GameAction.Roll].key==Key.C&&defaults[GameAction.Roll].shift,"C crouches and Shift + C rolls");
                Check(defaults[GameAction.Narrow].key==Key.LeftShift&&defaults[GameAction.Map].key==Key.M&&defaults[GameAction.StaffBoard].key==Key.Tab,"Shift traverses narrow passages, M opens map, and Tab opens assigned tasks");
                Check(defaults[GameAction.RotateHalf].key!=defaults[GameAction.DropItem].key&&defaults[GameAction.BuildView].key==Key.F3,"Drop does not conflict with build rotation; F3 changes camera view");
                Check(GameObject.Find("Settings launcher"),"Visible Settings button exists");
                yield return KeyTap(Key.Enter);Check(ControlsMenu.IsOpen,"Enter still opens settings");yield return KeyTap(Key.Enter);Check(!ControlsMenu.IsOpen,"Enter still closes settings");yield return Frame();
                fps.LockCursor();
                var door=Object.FindFirstObjectByType<InteractiveDoor>();Move(door.transform.position+Vector3.back*1.2f,door.transform.position);yield return Aim(door.transform.position+Vector3.up*.8f);door.SnapOpen(false);
                InputSystem.QueueStateEvent(mouse,new MouseState().WithButton(MouseButton.Right));yield return Frame();InputSystem.QueueStateEvent(mouse,new MouseState());yield return Frame();Check(!door.IsOpen,"Right click does not open doors");
                var item=day.inventory.StoredSlots.First(s=>s.item.canCut&&!s.reserved);if(item.fridge)item.fridge.SetOpen(true);
                Check(carry.Take(item),"Can take real ingredient");var ingredient=carry.Held;int units=ingredient.units;
                yield return KeyTap(Key.Q);Check(!carry.Held&&PlayerInventory.Current.Contains(ingredient),"Q stores stock in inventory and frees hands");
                var snapshot=day.saves.Capture();Check(snapshot.inventory.stocks.Contains(PersistIdentity.Id(ingredient)),"Save captures stored ingredient identity");
                day.saves.Save("Inventory test");Check(day.saves.Load(),"Inventory save reloads");yield return Frame();
                Check(PlayerInventory.Current.items.Count==1&&PlayerInventory.Current.items[0].units==units,"Inventory survives reload with exact quantity");
                Check(PlayerInventory.Current.Equip(0)&&carry.Held&&carry.Held.units==units,"Inventory equips stored item without duplicating units");
                ingredient=carry.Held;var returnSlot=Object.FindObjectsByType<StockSlot>(FindObjectsSortMode.None).First(s=>!s.item&&!s.reserved&&s.storage==SlotStorage.Worktop);returnSlot.Put(carry.Release());
                action.StopWorking();MealService.Current.EquipPlayer(MealKind.Drink,4);fps.LockCursor();yield return KeyTap(Key.U);yield return Frame();
                Check(action.IsWorking&&action.Action==CookingTestAction.Drinking,"U starts player drinking animation");
                Check(!MealService.Current.DropPlayer()&&MealService.Current.Held==MealKind.Drink,"Cannot drop a drink while consuming it");
                Check(MealService.Current.HeldVisual&&!MealService.Current.HeldVisual.activeSelf,"Held cup is hidden while drinking prop animates (no duplicate cup)");
                Capture(fps.gameObject,"Drinking");
                yield return KeyTap(Key.Escape);yield return Frame();Check(MealService.Current.Held==MealKind.Drink&&MealService.Current.HeldVisual.activeSelf,"Cancel drinking keeps the drink and restores carried cup");
                fps.LockCursor();yield return KeyTap(Key.U);float minimumLipDistance=99;bool capturedDrink=false;float drinkStarted=Time.time;
                while(action.IsWorking&&Time.time-drinkStarted<20)
                {
                    var props=fps.GetComponent<CookingNpcAnimation>().props;
                    var lip=props.CupLip();
                    float distance=Vector3.Distance(lip,props.mouth.position);minimumLipDistance=Mathf.Min(minimumLipDistance,distance);
                    if(distance<.07f&&!capturedDrink){Capture(fps.gameObject,"Drinking");capturedDrink=true;}
                    yield return Frame();
                }
                yield return Frame();Check(MealService.Current.Held==MealKind.None&&fps.CanControl,"Drinking completes once and restores player movement");Check(minimumLipDistance<.09f,"Cup lip actually reaches the player's mouth");
                foreach(var kind in new[]{CookingTestAction.Grilling,CookingTestAction.CuttingLoop,CookingTestAction.WashingLoop,CookingTestAction.Pan,CookingTestAction.Pouring})
                {
                    Move(station.Approach,station.WorkContact);action.PlayAt(kind,station.WorkContact,2.5f);yield return new WaitForSeconds(.5f);yield return Frame();
                    var driver=fps.GetComponent<CookingNpcAnimation>();Check(driver.IsActive&&driver.ActiveAction==kind,"Player runs cooking action "+kind);
                    if(kind==CookingTestAction.Grilling){var props=driver.props;Check(Vector3.Distance(props.tools.spatula.position,props.GripPoint(false))<.035f,"Spatula stays at palm grip");}
                    if(kind==CookingTestAction.CuttingLoop){var props=driver.props;Check(Vector3.Distance(props.tools.knife.position,props.GripPoint(false))<.035f,"Knife stays at palm grip");}
                    Capture(fps.gameObject,kind.ToString());
                    action.StopWorking();yield return Frame();
                }
                day.burger.EquipPrepared(12);yield return new WaitForSeconds(.3f);yield return Frame();
                var contact=fps.GetComponent<CookingNpcAnimation>().props;var plate=day.burger.heldBurgerTray.transform;
                Check(Vector3.Distance((contact.GripPoint(true)+contact.GripPoint(false))*.5f,plate.position)<.08f,"Both player hands support the food tray");
                Capture(fps.gameObject,"TwoHandPlate");
                Check(PlayerInventory.Current.Stow()&&day.burger.Step==BurgerStep.Empty,"Can stow prepared burger without blocking the recipe");Check(PlayerInventory.Current.Equip(0)&&day.burger.batchCost==12,"Stored burger restores exact cost");day.burger.StowPrepared();
                var light=Object.FindFirstObjectByType<IUHFlashlight>();third.Equip(light);yield return new WaitForSeconds(.3f);yield return Frame();Check(Vector3.Distance(light.transform.position,contact.GripPoint(false))<.035f,"Flashlight is seated in palm");Capture(fps.gameObject,"Flashlight");PlayerInventory.Current.Stow();
                day.saves.Save("Tool inventory test");Check(PlayerInventory.Current.Equip(0)&&third.HasHandTool,"Inventory equips stored flashlight");day.saves.Load();yield return Frame();
                Check(PlayerInventory.Current.Count==1&&!third.HasHandTool,"Reloading stored flashlight clears previously equipped reference");Check(PlayerInventory.Current.Equip(0)&&third.HasHandTool,"Flashlight remains usable after inventory save reload");PlayerInventory.Current.Stow();
                yield return KeyTap(Key.B);Check(PlayerInventory.IsOpen&&!fps.CanControl,"B opens inventory and blocks movement");yield return KeyTap(Key.B);Check(!PlayerInventory.IsOpen&&fps.CanControl,"B closes inventory and restores movement");
                var cleaning=fps.GetComponent<CleaningMotion>();if(!cleaning)cleaning=fps.gameObject.AddComponent<CleaningMotion>();
                foreach(CleaningKind kind in Enum.GetValues(typeof(CleaningKind)))
                {
                    var target=fps.transform.position+fps.transform.forward*.45f+Vector3.up*(kind==CleaningKind.Table?1.05f:kind==CleaningKind.Glass?1.4f:.08f);
                    cleaning.Begin(kind,target);yield return new WaitForSeconds(.25f);var hand=third.animator.GetBoneTransform(HumanBodyBones.RightHand);var before=hand.position;yield return new WaitForSeconds(.4f);
                    Check(cleaning.IsCleaning&&Vector3.Distance(before,hand.position)>.01f,"Cleaning arm motion runs for "+kind);Capture(fps.gameObject,"Clean_"+kind);cleaning.Stop();
                }
                var floor=GameObject.CreatePrimitive(PrimitiveType.Cube);floor.name="Repair test platform";floor.transform.position=new Vector3(250,-.1f,250);floor.transform.localScale=new Vector3(30,.2f,30);
                var bike=Object.FindFirstObjectByType<BicycleRide>();bike.RestoreParkedPose(new Vector3(250,.12f,250),Quaternion.identity);Move(new Vector3(251.3f,.15f,250),bike.transform.position);fps.LockCursor();yield return Frame();
                Check(bike.TryMount(),"Mount bicycle for driving tests");Keys(Key.W,Key.A);yield return new WaitForSeconds(1.5f);Check(bike.CurrentSpeed>0&&bike.SteeringAngle<-10,"Bicycle drives forward and front wheel steers left");
                Keys(Key.S);yield return new WaitForSeconds(1.5f);Check(bike.CurrentSpeed<-.3f&&bike.contact.IsReversing,"S reverses bicycle using foot motion");
                Capture(bike.gameObject,"BicycleReverse");
                var at=bike.transform.position;yield return new WaitForSeconds(.6f);Check(Vector3.Distance(at,bike.transform.position)>.3f,"Reversing actually moves bicycle away");
                Keys();yield return new WaitForSeconds(.5f);Check(!bike.contact.IsPedaling,"Pedals stop when bicycle stops");
                var wall=GameObject.CreatePrimitive(PrimitiveType.Cube);wall.name="Repair test wall";wall.transform.position=bike.transform.position+bike.transform.forward*1.05f+Vector3.up*.8f;wall.transform.rotation=bike.transform.rotation;wall.transform.localScale=new Vector3(3,2,.2f);Physics.SyncTransforms();
                Keys(Key.W);yield return new WaitForSeconds(1);Check(Mathf.Abs(bike.CurrentSpeed)<.1f,"Bicycle stops before hitting the wall");at=bike.transform.position;Keys(Key.S);yield return new WaitForSeconds(1);Check(Vector3.Dot(bike.transform.position-at,bike.transform.forward)<-.25f,"S backs bicycle out from the wall");Keys();Destroy(wall);yield return new WaitForSeconds(.4f);
                Check(bike.TryDismount(),"Can dismount after reversing");
                Move(new Vector3(254,.15f,250),new Vector3(254,.15f,260));fps.LockCursor();Keys(Key.C,Key.W);yield return new WaitForSeconds(.7f);Keys(Key.C);yield return new WaitForSeconds(.6f);float cameraY=third.followCamera.transform.position.y;yield return new WaitForSeconds(.6f);Check(Mathf.Abs(third.followCamera.transform.position.y-cameraY)<.08f,"Crawl camera stays at stable height when movement stops");Keys();
                var traffic=Object.FindFirstObjectByType<TownMotorbikes>();Check(traffic&&traffic.MaximumWheelSteering>5,"NPC motorbike front wheels visibly steer on route corners");
                day.tasks.Restore(null);Check(day.tasks.staff.All(s=>s.role==s.openingRole),"Missing old staff save restores scene-assigned opening roles");
                var cleaner=day.tasks.staff.First(s=>s.displayName=="Lan");var spot=day.tasks.cleaning.First(s=>s.gameObject.activeInHierarchy);
                foreach(var s in day.tasks.cleaning)s.Clean();spot.Mark();cleaner.worker.motor.Place(spot.approach);cleaner.SetRole(StaffRole.Cleaning);cleaner.enabled=true;
                float began=Time.time;while(spot.IsDirty&&Time.time-began<25)yield return null;
                Check(!spot.IsDirty,"Assigned employee actually completes cleaning task");cleaner.SetRole(StaffRole.None);cleaner.enabled=false;
                Move(spot.approach,spot.transform.position+Vector3.up);spot.Mark();spot.Interact();yield return Frame();Check(spot.playerCleaning&&!fps.CanControl,"Player cleaning starts and holds movement");
                yield return new WaitForSeconds(5.3f);Check(!spot.IsDirty&&!spot.playerCleaning&&fps.CanControl,"Player finishes cleaning and regains movement");
                File.AppendAllText(Report,"DONE\n");
            }
            finally{if(keyboard!=null)InputSystem.RemoveDevice(keyboard);if(mouse!=null)InputSystem.RemoveDevice(mouse);Time.timeScale=1;}
        }
    }
}
