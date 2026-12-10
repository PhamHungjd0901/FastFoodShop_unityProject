using System;
using System.Collections;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using Object = UnityEngine.Object;

namespace FastFoodPrototype.Editor
{
    [InitializeOnLoad]
    public static class NeighborhoodPlayModeChecks
    {
        private const string Key="Neighborhood.Checks";
        private const string Report="PrototypePreview/Neighborhood_Checks.txt";
        private static IEnumerator routine;
        private static double next,deadline;
        private static Keyboard keyboard;
        private static KitchenCarry carry;
        private static FPSController player;
        private static PlayerInteraction interaction;
        private static Camera camera;
        private static int itemCount;
        static NeighborhoodPlayModeChecks(){if(SessionState.GetBool(Key,false))Schedule();}
        [MenuItem("Fast Food Prototype/Run Neighborhood Checks")]
        public static void Start()
        {
            if(!EditorApplication.isPlaying)throw new InvalidOperationException("Enter Play first.");
            SessionState.SetBool(Key+".PathsOnly",false);
            Directory.CreateDirectory("PrototypePreview");File.WriteAllText(Report,"Neighborhood interaction and traversal checks\n");
            SessionState.SetBool(Key+".Background",Application.runInBackground);Application.runInBackground=true;SessionState.SetBool(Key,true);Schedule();
        }
        public static void StartTraversal(){Start();SessionState.SetBool(Key+".PathsOnly",true);}
        private static void Schedule(){routine=null;next=EditorApplication.timeSinceStartup+1;deadline=next+180;EditorApplication.update-=Tick;EditorApplication.update+=Tick;}
        private static void Tick()
        {
            if(EditorApplication.isCompiling||EditorApplication.timeSinceStartup<next)return;
            if(!EditorApplication.isPlaying){Finish("FAIL: Play stopped");return;}
            if(EditorApplication.timeSinceStartup>deadline){Finish("FAIL: timeout");return;}
            try
            {
                if(routine==null)routine=Run();
                if(!routine.MoveNext()){Finish("PASS: all neighborhood checks complete.");return;}
                next=EditorApplication.timeSinceStartup+(routine.Current is float wait?wait:.12f);
            }
            catch(Exception e){Finish("FAIL: "+e.Message);}
        }
        private static IEnumerator Run()
        {
            carry=Object.FindFirstObjectByType<KitchenCarry>();player=carry.GetComponent<FPSController>();interaction=player.GetComponent<PlayerInteraction>();camera=interaction.fpsCamera;
            Object.FindFirstObjectByType<CameraModeManager>().SetBuildMode(false);player.CanControl=false;player.LockCursor();
            EditorWindow.GetWindow(typeof(EditorWindow).Assembly.GetType("UnityEditor.GameView")).Focus();
            keyboard=InputSystem.AddDevice<Keyboard>("StockChecksKeyboard");itemCount=Object.FindObjectsByType<StockItem>(FindObjectsSortMode.None).Length;
            Check(itemCount>=50,"at least 50 native food and utensil instances");
            if(!SessionState.GetBool(Key+".PathsOnly",false))
            {
            var slots=Object.FindObjectsByType<StockSlot>(FindObjectsSortMode.None);
            var fridges=Object.FindObjectsByType<KitchenFridge>(FindObjectsSortMode.None);
            foreach(var fridge in fridges)
            {
                var first=fridge.GetComponentsInChildren<StockSlot>().First(s=>s.item);
                Check(!carry.Take(first),"closed fridge blocks pickup: "+fridge.name);
                var target=fridge.transform.TransformPoint(new Vector3(-.4f,1.7f,.46f));
                Aim(fridge,target+Vector3.right*1.5f,target);
                Press(UnityEngine.InputSystem.Key.E);yield return .2f;Press();yield return .9f;
                Check(fridge.IsOpen,"E opens native fridge doors: "+fridge.name);
            }
            NeighborhoodPreview.Capture("Fridge",new Vector3(-12.7f,1.65f,19.3f),new Vector3(-15.4f,1.2f,19.3f));
            NeighborhoodPreview.Capture("Pantry",new Vector3(-9,2.8f,11),new Vector3(-13.4f,1.2f,17.3f),70);
            // Verify every item and empty destination can be targeted through real scene geometry.
            foreach(var slot in slots)
            {
                AimSlot(slot);Check(interaction.Target==slot,"ray reaches "+(slot.item?slot.item.displayName:slot.storage+" empty")+" at "+slot.transform.position);
            }
            var meat=slots.First(s=>s.item&&s.item.displayName=="Thịt sống");var original=meat.item;
            AimSlot(meat);Press(UnityEngine.InputSystem.Key.E);yield return .2f;Press();yield return .15f;
            Check(carry.Held==original&&!meat.item,"E picks up actual meat instance");
            Check(!carry.burger.TryAction(BurgerAction.RawPatty)&&carry.burger.Step==BurgerStep.Empty,"burger workflow rejects a second carried item");
            var occupied=slots.First(s=>s.item&&s!=meat);Check(!carry.Place(occupied)&&carry.Held==original,"occupied slot rejects placement without loss");
            var dry=slots.First(s=>s.storage==SlotStorage.DryShelf&&!s.item);Check(!carry.Place(dry)&&carry.Held==original,"raw meat cannot be stored on dry shelf");
            var freezer=slots.First(s=>s.storage==SlotStorage.Freezer&&!s.item);Check(!carry.Place(freezer),"chilled item cannot use ice cream freezer");
            var bench=slots.First(s=>s.storage==SlotStorage.Worktop&&!s.item);
            AimSlot(bench);Press(UnityEngine.InputSystem.Key.E);yield return .2f;Press();yield return .1f;
            Check(bench.item==original&&!carry.Held,"E puts meat on worktable");
            AimSlot(bench);Press(UnityEngine.InputSystem.Key.E);yield return .2f;Press();yield return .1f;
            AimSlot(meat);Press(UnityEngine.InputSystem.Key.E);yield return .2f;Press();yield return .1f;
            Check(meat.item==original&&!carry.Held,"meat can be returned to refrigerator");
            AimSlot(meat);Press(UnityEngine.InputSystem.Key.E);yield return .2f;Press();yield return .1f;
            Press(UnityEngine.InputSystem.Key.Q);yield return .2f;Press();yield return .1f;
            Check(carry.Held==original&&!meat.item,"Q leaves the ingredient in hand");
            Press(UnityEngine.InputSystem.Key.G);yield return .2f;Press();yield return .1f;
            var body=original.GetComponent<Rigidbody>();
            Check(!carry.Held&&!meat.item&&!meat.reserved&&!original.transform.parent&&body&&!body.isKinematic&&body.useGravity,"G releases ingredient with gravity");
            var pickupList=player.GetComponent<DroppedItemProximityUI>();pickupList.RefreshNearby();
            Check(pickupList.Nearby.Contains(original.GetComponent<DroppedItem>()),"Nearby dropped-item list includes released ingredient");
            Press(UnityEngine.InputSystem.Key.F);yield return .2f;Press();yield return .1f;
            Check(PlayerInventory.Current.Contains(original)&&!original.gameObject.activeSelf&&!pickupList.Nearby.Contains(original.GetComponent<DroppedItem>()),"F routes the prioritized dropped item into inventory and refreshes list");
            int bagIndex=PlayerInventory.Current.items.IndexOf(original);
            Check(bagIndex>=0&&PlayerInventory.Current.Equip(bagIndex)&&carry.Held==original&&carry.Place(meat),"Quick-picked ingredient can be equipped and shelved");
            foreach(var process in new[]{KitchenProcess.Heat,KitchenProcess.Fry,KitchenProcess.Cut,KitchenProcess.Wash})
            {
                var source=slots.First(s=>s.item&&(process==KitchenProcess.Heat?s.item.displayName=="Thịt sống":process==KitchenProcess.Fry?s.item.displayName=="Khoai tây":process==KitchenProcess.Cut?s.item.displayName=="Cà chua":s.item.displayName=="Đĩa"));
                var item=source.item;AimSlot(source);Press(UnityEngine.InputSystem.Key.E);yield return .2f;Press();yield return .1f;
                var appliance=Object.FindObjectsByType<KitchenAppliance>(FindObjectsSortMode.None).First(a=>a.process==process);
                AimAppliance(appliance);Press(UnityEngine.InputSystem.Key.E);yield return .2f;Press();yield return .1f;
                Check(appliance.Item==item&&!carry.Held,"E places item at "+process);appliance.Interact();Check(!carry.Held,"cannot retrieve before process completes");
                yield return 3.5f;Check(appliance.Ready,"real-time "+process+" completes");
                AimAppliance(appliance);Press(UnityEngine.InputSystem.Key.E);yield return .2f;Press();yield return .1f;
                Check(carry.Held==item&&!appliance.Item,"E retrieves processed item from "+process);
                Check(process==KitchenProcess.Wash?item.washed:item.processed,"processed state is retained");
                AimSlot(bench);Press(UnityEngine.InputSystem.Key.E);yield return .2f;Press();yield return .1f;
                Check(bench.item==item,"processed item can be placed on worktable");
                carry.Take(bench);source.Put(carry.Release());
            }
            }
            var doors=Object.FindObjectsByType<InteractiveDoor>(FindObjectsSortMode.None);
            foreach(var door in doors.Where(d=>d.stationName.Contains("VĂN PHÒNG")||d.stationName.Contains("NHẬN HÀNG")))
            {
                var b=door.GetComponentInChildren<Collider>().bounds;var center=b.center;
                Move(new Vector3(center.x,.14f,center.z-1.5f));Physics.SyncTransforms();
                player.GetComponent<CharacterController>().Move(Vector3.forward*3);
                Check(player.transform.position.z<center.z,"closed office door blocks walking");
                Aim(door,new Vector3(center.x,.14f,center.z-1.5f),center);Press(UnityEngine.InputSystem.Key.E);yield return .2f;Press();yield return 1;
                Check(door.IsOpen,"E opens "+door.stationName);
                while(!door.IsFullyOpen)yield return .1f;
                File.AppendAllText(Report,"Door pose: "+door.leaf.rotation.eulerAngles+" collider "+door.GetComponentInChildren<Collider>().bounds+"\n");
                Walk(new Vector3(center.x,.14f,center.z-1.5f),new Vector3(center.x,.14f,center.z+1.5f),"walk through "+door.stationName);
            }
            foreach(var door in doors)door.SetOpen(true);
            while(doors.Any(d=>!d.IsFullyOpen))yield return .1f;
            Walk(new Vector3(-5.7f,.14f,19.1f),new Vector3(-7.5f,.14f,19.1f),"burger kitchen to staff corridor");
            Walk(new Vector3(-7.5f,.14f,19.1f),new Vector3(-7.5f,.14f,15.45f),"staff corridor to pantry entrance");
            Walk(new Vector3(-7.5f,.14f,15.45f),new Vector3(-12,.14f,15.45f),"pantry access from restaurant");
            Walk(new Vector3(-7.5f,.14f,23),new Vector3(-2.5f,.14f,27),"empty office interior is traversable");
            Walk(new Vector3(-2.5f,.14f,30),new Vector3(2.3f,.14f,30),"receiving apron clear beside trailer");
            Check(Object.FindObjectsByType<StockItem>(FindObjectsSortMode.None).Length==itemCount,"no stock duplicated or lost during interactions");
            NeighborhoodPreview.Capture("Office",new Vector3(-7.5f,1.8f,23),new Vector3(-2.8f,1.5f,27),65);
            NeighborhoodPreview.Capture("Delivery",new Vector3(9,7,32),new Vector3(-3,1,36),68);
        }
        private static void AimSlot(StockSlot s)
        {
            Vector3 target=s.GetComponent<Collider>().bounds.center;
            foreach(float distance in new[]{1.1f,1.5f,1.9f})foreach(float side in new[]{0f,.3f,-.3f})
            {
                Vector3 stand=target+s.transform.forward*distance+s.transform.right*side;stand.y=.14f;
                if(TryAim(s,stand,target))return;
            }
            throw new Exception("Cannot raycast slot "+s.item?.displayName+" "+s.transform.position+" hit="+interaction.Target?.name);
        }
        private static void AimAppliance(KitchenAppliance a)
        {
            var target=a.workPoint.position-Vector3.up*.12f;
            foreach(var direction in new[]{Vector3.back,Vector3.forward,Vector3.right,Vector3.left})
            {var stand=target+direction*1.2f;stand.y=.14f;if(TryAim(a,stand,target))return;}
            throw new Exception("Cannot raycast appliance "+a.name);
        }
        private static bool TryAim(KitchenStation s,Vector3 stand,Vector3 target)
        {Move(stand);camera.transform.rotation=Quaternion.LookRotation(target-camera.transform.position);player.LockCursor();Physics.SyncTransforms();interaction.RefreshTarget();return interaction.Target==s;}
        private static void Aim(KitchenStation s,Vector3 stand,Vector3 target){stand.y=.14f;Check(TryAim(s,stand,target),"FPS ray reaches "+s.stationName);}
        private static void Move(Vector3 p){var c=player.GetComponent<CharacterController>();c.enabled=false;player.transform.position=p;c.enabled=true;Physics.SyncTransforms();}
        private static void Walk(Vector3 from,Vector3 to,string message){Move(from);var c=player.GetComponent<CharacterController>();var delta=to-from;for(int i=0;i<30;i++)c.Move(delta/30);bool pass=Vector2.Distance(new Vector2(player.transform.position.x,player.transform.position.z),new Vector2(to.x,to.z))<.25f;if(!pass){foreach(var hit in Physics.OverlapCapsule(player.transform.position+Vector3.up*.4f,player.transform.position+Vector3.up*1.4f,.5f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))File.AppendAllText(Report,"Collision: "+hit.name+" "+hit.bounds+"\n");}Check(pass,message+" ended "+player.transform.position);}
        private static void Press(params Key[] keys){keyboard.MakeCurrent();InputSystem.QueueStateEvent(keyboard,new KeyboardState(keys));}
        private static void Check(bool pass,string text){if(!pass)throw new Exception(text);File.AppendAllText(Report,"PASS: "+text+"\n");}
        private static void Finish(string text)
        {
            SessionState.SetBool(Key,false);EditorApplication.update-=Tick;
            if(keyboard!=null&&keyboard.added)InputSystem.RemoveDevice(keyboard);
            if(player)player.CanControl=true;Application.runInBackground=SessionState.GetBool(Key+".Background",false);
            File.AppendAllText(Report,text+"\n");Debug.Log(text);
        }
    }
}
