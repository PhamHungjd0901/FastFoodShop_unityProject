using System;
using System.Collections;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.EventSystems;
using Object = UnityEngine.Object;

namespace FastFoodPrototype.Editor
{
    [InitializeOnLoad]
    public static class Stage3PlayModeChecks
    {
        private const string State="FastFood.Stage3.Checks";
        private const string Report="PrototypePreview/Stage3_Checks.txt";
        private static IEnumerator routine;
        private static double next, deadline;
        private static Keyboard keyboard;
        private static Mouse mouse;
        private static readonly System.Collections.Generic.List<InputDevice> disabledDevices=new System.Collections.Generic.List<InputDevice>();
        private static ShopManagement shop;
        private static GridPlacement grid;
        private static PurchasingComputer pc;
        private static TruckDelivery delivery;
        private static FPSController player;
        private static Camera camera;
        static Stage3PlayModeChecks(){if(SessionState.GetBool(State,false))Schedule();}
        [MenuItem("Fast Food Prototype/Run Stage 3 Checks")]
        public static void Start()
        {
            if(!EditorApplication.isPlaying)throw new InvalidOperationException("Enter Play in Stage 3 first.");
            Directory.CreateDirectory("PrototypePreview");File.WriteAllText(Report,"Stage 3 — input, purchasing, truck delivery and grid placement\n");
            SessionState.SetBool(State+".Background",Application.runInBackground);Application.runInBackground=true;SessionState.SetBool(State,true);Schedule();
        }
        private static void Schedule(){routine=null;next=EditorApplication.timeSinceStartup+1;deadline=next+180;EditorApplication.update-=Tick;EditorApplication.update+=Tick;}
        private static void Tick()
        {
            if(EditorApplication.isCompiling||EditorApplication.timeSinceStartup<next)return;
            if(!EditorApplication.isPlaying){Finish("FAIL: Play stopped");return;}
            if(EditorApplication.timeSinceStartup>deadline){Finish("FAIL: timeout");return;}
            try{if(routine==null)routine=Run();if(!routine.MoveNext()){Finish("PASS: all stage 3 checks completed.");return;}next=EditorApplication.timeSinceStartup+(routine.Current is float f?f:.1f);}catch(Exception e){Finish("FAIL: "+e.Message);}
        }
        private static IEnumerator Run()
        {
            shop=Object.FindFirstObjectByType<ShopManagement>();grid=shop.placement;pc=shop.computer;delivery=pc.delivery;player=pc.modes.playerController;camera=pc.modes.fpsCamera;
            pc.modes.SetBuildMode(false);player.CanControl=false;player.enabled=false;player.LockCursor();
            EditorWindow.GetWindow(typeof(EditorWindow).Assembly.GetType("UnityEditor.GameView")).Focus();keyboard=InputSystem.AddDevice<Keyboard>("Stage3Keys");mouse=InputSystem.AddDevice<Mouse>("Stage3Mouse");
            disabledDevices.Clear();foreach(var device in InputSystem.devices.Where(d=>(d is Keyboard||d is Mouse)&&d!=keyboard&&d!=mouse&&d.enabled).ToArray()){disabledDevices.Add(device);InputSystem.DisableDevice(device);}
            Check(!shop.IsOpen&&shop.Money==2500,"shop starts closed with $2500");Check(pc.catalogue.products.Length==9,"six ingredients and three equipment products available");
            Check(Object.FindObjectsByType<EventSystem>(FindObjectsSortMode.None).Length==1,"one EventSystem for interactive PC UI");
            var griller=Object.FindObjectsByType<MovableEquipment>(FindObjectsSortMode.None).First(u=>u.GetComponentsInChildren<KitchenAppliance>().Any(a=>a.process==KitchenProcess.Heat));
            var body=griller.GetComponentInChildren<KitchenAppliance>();var target=body.workPoint.position-Vector3.up*.2f;
            Aim(new Vector3(-10.1f,.14f,11),target);grid.RefreshTarget();Check(grid.Target==griller,"reticle targets a movable kitchen appliance");
            shop.ToggleOpen();Check(!grid.Begin(griller),"open shop prevents moving equipment");shop.ToggleOpen();
            Press(UnityEngine.InputSystem.Key.Y);float started=Time.time;while(Time.time-started<1.1f)yield return .1f;Press();yield return .2f;Check(!grid.IsPlacing,"releasing Y before three seconds does not move equipment");
            Aim(new Vector3(-10.1f,.14f,11),target);Press(UnityEngine.InputSystem.Key.Y);started=Time.time;while(!grid.IsPlacing&&Time.time-started<4.5f){yield return .1f;Press(UnityEngine.InputSystem.Key.Y);}Press();yield return .2f;Check(grid.Selected==griller,"holding Y three seconds enters grid placement / "+grid.Hint);
            Check(!shop.ToggleOpen()&&!shop.IsOpen,"cannot open shop while moving equipment");
            var before=griller.transform.position;grid.SetCandidate(new Vector3(30,.1f,30),0);Check(!grid.IsValid&&!grid.Confirm(),"out-of-bounds position is red and cannot be placed");
            grid.SetCandidate(new Vector3(-2.5f,.1f,10),0);Check(!grid.IsValid&&grid.Reason.Contains("lối"),"reserved customer aisle is red and protected");
            var fridge=Object.FindObjectsByType<MovableEquipment>(FindObjectsSortMode.None).First(u=>u.GetComponentInChildren<KitchenFridge>());grid.SetCandidate(fridge.transform.position,0);Check(!grid.IsValid,"occupied equipment cells are red");
            grid.SetCandidate(new Vector3(-4.5f,.1f,10),0);Check(grid.IsValid,"free interior grid position turns green");
            ScreenCapture.CaptureScreenshot("PrototypePreview/Stage3_Placement.png");
            grid.Cancel();Check(!grid.IsPlacing&&griller.transform.position==before,"cancel preserves original equipment pose");
            Aim(new Vector3(-4.5f,.14f,7.3f),new Vector3(-4.5f,.1f,10));Check(grid.Begin(griller),"equipment can be selected again");
            Press(UnityEngine.InputSystem.Key.R);yield return .2f;Press();yield return .15f;Check(Mathf.Abs(Mathf.DeltaAngle(grid.CandidateRotation.eulerAngles.y,90))<1,"R rotates preview ninety degrees");
            Press(UnityEngine.InputSystem.Key.T);yield return .2f;Press();yield return .15f;Check(Mathf.Abs(Mathf.DeltaAngle(grid.CandidateRotation.eulerAngles.y,0))<1,"T rotates in the opposite direction");
            Press(UnityEngine.InputSystem.Key.Y);yield return .2f;Press();yield return .2f;Check(!grid.IsPlacing&&Vector3.Distance(griller.transform.position,new Vector3(-4.5f,.1f,10))<.06f,"second Y places equipment on the snapped green grid");
            // Return the original appliance before food/burger regressions.
            griller.transform.position=before;griller.transform.rotation=Quaternion.identity;Physics.SyncTransforms();
            var money=shop.Money;var tooMuch=new int[9];tooMuch[6]=3;tooMuch[8]=3;
            Check(!delivery.TryOrder(tooMuch,out _)&&shop.Money==money&&!delivery.IsBusy,"insufficient funds reject order without charging");
            var empty=new int[9];Check(!delivery.TryOrder(empty,out _)&&shop.Money==money,"empty order is rejected without charging");
            var previous=delivery.receivingSlots[0].reserved;foreach(var s in delivery.receivingSlots)s.reserved=true;var blocked=new int[9];blocked[0]=1;
            Check(!delivery.TryOrder(blocked,out _)&&shop.Money==money,"full receiving area rejects purchase before charging");foreach(var s in delivery.receivingSlots)s.reserved=previous;
            Aim(new Vector3(-2,.14f,26.4f),pc.GetComponent<Collider>().bounds.center);player.GetComponent<PlayerInteraction>().RefreshTarget();Check(player.GetComponent<PlayerInteraction>().Target==pc,"E ray reaches imported office computer");
            Press(UnityEngine.InputSystem.Key.E);yield return .2f;Press();yield return .3f;Check(pc.IsVisible&&!player.CanControl&&Cursor.lockState==CursorLockMode.None,"E opens PC and unlocks the mouse");
            Click(pc.addButtons[0]);yield return .2f;Check(pc.Cart[0]==1,"uGUI pointer-click on plus adds one beef item");
            pc.addButtons[6].onClick.Invoke();pc.addButtons[7].onClick.Invoke();Check(pc.Cart.Sum()==3,"cart contains food, refrigerator and worktable");
            ScreenCapture.CaptureScreenshot("PrototypePreview/Stage3_Computer.png");
            Click(pc.checkoutButton);yield return .3f;
            Check(delivery.IsBusy&&shop.Money==money-930&&pc.Cart.Sum()==0,"checkout charges exact $930 and dispatches one truck");
            var duplicate=new int[9];duplicate[0]=1;Check(!delivery.TryOrder(duplicate,out _)&&shop.Money==money-930,"pending delivery cannot be double-ordered or double-charged");
            pc.Close();player.CanControl=false;var truckStart=delivery.truck.position;yield return .6f;Check(Vector3.Distance(delivery.truck.position,truckStart)>.05f,"delivery truck moves along the rear road");
            while(delivery.DeliveredItems<3)yield return .15f;
            Check(delivery.CompletedDeliveries==1&&delivery.DeliveredItems==3,"truck unloads each ordered item exactly once");
            var foodSlot=delivery.receivingSlots.First(s=>s.item);Check(foodSlot.item.displayName=="Thịt bò","ordered native beef appears in a receiving slot");
            var received=Object.FindObjectsByType<MovableEquipment>(FindObjectsSortMode.None).Where(u=>u.transform.position.z>30).ToArray();Check(received.Length==2,"purchased equipment appears in receiving bays");
            NeighborhoodPreview.Capture("Stage3Delivery",new Vector3(6,6,30),new Vector3(-5,1.5f,34),70);
            Aim(new Vector3(foodSlot.transform.position.x,.14f,29),foodSlot.GetComponent<Collider>().bounds.center);Press(UnityEngine.InputSystem.Key.E);yield return .2f;Press();yield return .15f;Check(pc.carry.Held&&pc.carry.Held.displayName=="Thịt bò","delivered ingredient can be picked up with E");
            Press(UnityEngine.InputSystem.Key.G);yield return .2f;Press();yield return .1f;Check(!pc.carry.Held&&!foodSlot.item,"delivered ingredient drops without returning to receiving slot");
            var boughtFridge=received.First(u=>u.GetComponentInChildren<KitchenFridge>());Check(boughtFridge.GetComponentsInChildren<StockSlot>().All(s=>s.carry==pc.carry&&!s.item),"new refrigerator slots are empty and wired for food interaction");
            Check(grid.Begin(boughtFridge),"received refrigerator can enter placement while shop is closed");grid.SetCandidate(new Vector3(-4.5f,.1f,10),0);Check(grid.IsValid&&grid.Confirm(),"purchased refrigerator can be moved from receiving yard into shop");
            while(delivery.IsBusy)yield return .15f;Check(delivery.DeliveredItems==3&&delivery.CompletedDeliveries==1,"delivery completes without spawning duplicate items");
            foreach(var d in Object.FindObjectsByType<InteractiveDoor>(FindObjectsSortMode.None))d.SetOpen(true);
            while(Object.FindObjectsByType<InteractiveDoor>(FindObjectsSortMode.None).Any(d=>!d.IsFullyOpen))yield return .1f;
            Walk(new Vector3(-2.5f,.14f,5.3f),new Vector3(-2.5f,.14f,15.4f),"customer route remains clear after furniture placement");
            Walk(new Vector3(-5.7f,.14f,19.1f),new Vector3(-7.5f,.14f,19.1f),"kitchen to staff corridor remains clear");
            Walk(new Vector3(-7.5f,.14f,19),new Vector3(-7.5f,.14f,23),"restaurant connects to office through open doorway");
            Walk(new Vector3(-2.5f,.14f,27),new Vector3(-2.5f,.14f,30),"office connects to receiving apron");
            shop.ToggleOpen();Check(shop.IsOpen&&!grid.Begin(boughtFridge),"opening shop locks customization again");shop.ToggleOpen();
        }
        private static void Click(UnityEngine.UI.Button button)
        {
            Canvas.ForceUpdateCanvases();
            var rect=(RectTransform)button.transform;var point=RectTransformUtility.WorldToScreenPoint(null,rect.TransformPoint(rect.rect.center));
            var hits=new System.Collections.Generic.List<RaycastResult>();EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current){position=point},hits);
            Check(hits.Any(h=>h.gameObject==button.gameObject||h.gameObject.transform.IsChildOf(button.transform)),"UI pointer reaches "+button.name);
            var data=new PointerEventData(EventSystem.current){position=point,button=PointerEventData.InputButton.Left};
            ExecuteEvents.Execute(button.gameObject,data,ExecuteEvents.pointerDownHandler);ExecuteEvents.Execute(button.gameObject,data,ExecuteEvents.pointerUpHandler);ExecuteEvents.Execute(button.gameObject,data,ExecuteEvents.pointerClickHandler);
        }
        private static void Hover(UnityEngine.UI.Button button)
        {
            Canvas.ForceUpdateCanvases();var rect=(RectTransform)button.transform;var point=RectTransformUtility.WorldToScreenPoint(null,rect.TransformPoint(rect.rect.center));mouse.MakeCurrent();InputSystem.QueueStateEvent(mouse,new MouseState{position=point});
        }
        private static void ReleaseMouse(){InputSystem.QueueStateEvent(mouse,new MouseState{position=mouse.position.ReadValue()});}
        private static void Aim(Vector3 stand,Vector3 target){var c=player.GetComponent<CharacterController>();c.enabled=false;player.transform.position=stand;c.enabled=true;camera.transform.rotation=Quaternion.LookRotation(target-camera.transform.position);player.CanControl=false;player.LockCursor();Physics.SyncTransforms();}
        private static void Walk(Vector3 from,Vector3 to,string text){Aim(from,to+Vector3.up);var c=player.GetComponent<CharacterController>();for(int i=0;i<60;i++)c.Move((to-from)/60);Check(Vector2.Distance(new Vector2(to.x,to.z),new Vector2(player.transform.position.x,player.transform.position.z))<.3f,text+" / ended "+player.transform.position);}
        private static void Press(params UnityEngine.InputSystem.Key[] keys){keyboard.MakeCurrent();InputSystem.QueueStateEvent(keyboard,new KeyboardState(keys));}
        private static void Check(bool pass,string text){if(!pass)throw new Exception(text);File.AppendAllText(Report,"PASS: "+text+"\n");}
        private static void Finish(string text){SessionState.SetBool(State,false);EditorApplication.update-=Tick;if(keyboard!=null&&keyboard.added)InputSystem.RemoveDevice(keyboard);if(mouse!=null&&mouse.added)InputSystem.RemoveDevice(mouse);foreach(var device in disabledDevices)if(device.added)InputSystem.EnableDevice(device);disabledDevices.Clear();if(player){player.enabled=true;player.CanControl=true;}Application.runInBackground=SessionState.GetBool(State+".Background",false);File.AppendAllText(Report,text+"\n");Debug.Log(text);}
    }
}
