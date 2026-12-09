#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using Object=UnityEngine.Object;

namespace FastFoodPrototype.Editor
{
    [InitializeOnLoad]
    public static class HudFeedbackPlaytest
    {
        const string Pending="FastFood.HudFeedbackChecks";
        const string Backup="FastFood.HudFeedbackBindingsBackup";
        public static string Folder=>Path.Combine(Directory.GetParent(Application.dataPath).Parent.Parent.FullName,"output","HudFeedback");
        static HudFeedbackPlaytest()
        {
            EditorApplication.playModeStateChanged+=state=>{if(state==PlayModeStateChange.EnteredPlayMode&&SessionState.GetBool(Pending,false)){SessionState.SetBool(Pending,false);new GameObject("HUD feedback validation").AddComponent<HudFeedbackRunner>();}};
            EditorApplication.playModeStateChanged+=state=>{if(state==PlayModeStateChange.EnteredEditMode&&SessionState.GetBool(Backup,false)){if(SessionState.GetBool(Backup+"Has",false))PlayerPrefs.SetString(GameBindings.PreferenceKey,SessionState.GetString(Backup+"Value",""));else PlayerPrefs.DeleteKey(GameBindings.PreferenceKey);PlayerPrefs.Save();GameBindings.Reload();SessionState.SetBool(Backup,false);}};
        }
        [MenuItem("Fast Food Prototype/Run HUD Feedback Checks")]
        public static void Run()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Stop Play first");
            if(SceneManager.GetActiveScene().name!="Restaurant_District1")throw new InvalidOperationException("Open District 1 first");
            SessionState.SetBool(Backup,true);SessionState.SetBool(Backup+"Has",PlayerPrefs.HasKey(GameBindings.PreferenceKey));SessionState.SetString(Backup+"Value",PlayerPrefs.GetString(GameBindings.PreferenceKey,""));
            Directory.CreateDirectory(Folder);SessionState.SetBool(Pending,true);SessionState.SetBool("FastFood.SkipMenuOnce", true); EditorApplication.isPlaying=true;
        }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void BeforeLoad(){if(SessionState.GetBool(Pending,false))SceneManager.sceneLoaded+=Prepare;}
        static void Prepare(Scene scene,LoadSceneMode mode)
        {
            SceneManager.sceneLoaded-=Prepare;var day=Object.FindFirstObjectByType<ShopDay>();day.saves.loadOnStart=false;day.saves.pathOverride=Path.Combine(Folder,"Fixture.json");day.gameMinutesPerSecond=0;day.minutes=600;
        }
    }
    public sealed class HudFeedbackRunner:MonoBehaviour
    {
        ShopDay day;FPSController fps;PlayerInteraction pi;IUHThirdPerson third;ContextInteractionHint hint;Keyboard keyboard;Mouse mouse;int failures;
        string Folder=>HudFeedbackPlaytest.Folder;
        void Check(bool ok,string text){File.AppendAllText(Path.Combine(Folder,"Checks.txt"),(ok?"PASS ":"FAIL ")+text+"\n");if(!ok)failures++;}
        IEnumerator Frame(){yield return null;yield return new WaitForEndOfFrame();}
        void Press(GameAction action,bool down)
        {
            var b=GameBindings.Snapshot()[action];var keys=new List<Key>();if(down){if(b.key!=Key.None)keys.Add(b.key);if(b.ctrl)keys.Add(Key.LeftCtrl);if(b.shift)keys.Add(Key.LeftShift);if(b.alt)keys.Add(Key.LeftAlt);}
            keyboard.MakeCurrent();mouse.MakeCurrent();InputSystem.QueueStateEvent(keyboard,new KeyboardState(keys.ToArray()));var state=new MouseState();if(down&&b.mouse!=0)state=state.WithButton(b.mouse==1?MouseButton.Left:MouseButton.Right);InputSystem.QueueStateEvent(mouse,state);
        }
        IEnumerator SendKey(GameAction action){Press(action,true);yield return Frame();Press(action,false);yield return Frame();}
        void Move(Vector3 position,Vector3 look)
        {
            var cc=fps.GetComponent<CharacterController>();cc.enabled=false;fps.transform.position=position;var face=look-position;face.y=0;fps.transform.rotation=Quaternion.LookRotation(face);cc.enabled=true;fps.CanControl=true;fps.LockCursor();third.visual.localRotation=Quaternion.identity;
        }
        IEnumerator Aim(Vector3 point)
        {
            yield return null;yield return null;yield return null;var delta=point-pi.fpsCamera.transform.position;float desired=-Mathf.Atan2(delta.y,new Vector2(delta.x,delta.z).magnitude)*Mathf.Rad2Deg;float current=Mathf.DeltaAngle(0,pi.fpsCamera.transform.localEulerAngles.x);
            mouse.MakeCurrent();InputSystem.QueueStateEvent(mouse,new MouseState{delta=new Vector2(0,(current-desired)/fps.mouseSensitivity)});yield return Frame();pi.RefreshTarget();
        }
        IEnumerator Screenshot(string file){ScreenCapture.CaptureScreenshot(Path.Combine(Folder,file));yield return Frame();yield return Frame();}
        IEnumerator Start()
        {
            File.WriteAllText(Path.Combine(Folder,"Checks.txt"),"H04 context feedback and compact staff nameplates\n");day=ShopDay.Current;while(!day.ready)yield return null;
            pi=Object.FindFirstObjectByType<PlayerInteraction>();fps=pi.GetComponent<FPSController>();third=pi.GetComponent<IUHThirdPerson>();hint=pi.GetComponent<ContextInteractionHint>();
            var bindings=GameBindings.Snapshot();bool had=PlayerPrefs.HasKey(GameBindings.PreferenceKey);string saved=PlayerPrefs.GetString(GameBindings.PreferenceKey,"");
            keyboard=InputSystem.AddDevice<Keyboard>();mouse=InputSystem.AddDevice<Mouse>();float scale=Time.timeScale;Time.timeScale=1;
            try
            {
                Check(day.saves.SavePath.StartsWith(Folder,StringComparison.OrdinalIgnoreCase),"Checks use an isolated save file");
                var changed=GameBindings.Snapshot();changed[GameAction.Interact]=new GameBinding(Key.G);changed[GameAction.DropItem]=new GameBinding(Key.R);changed[GameAction.RotateHalf]=new GameBinding(Key.J);changed[GameAction.ContextAction]=new GameBinding(Key.H);GameBindings.Save(changed);GameBindings.Reload();
                Check(GameBindings.Label(GameAction.Interact)=="G","Saved interact remapping reloads correctly");
                var fryer=Object.FindObjectsByType<SideDishStation>(FindObjectsSortMode.None).First(s=>s.kind==MealKind.Fries);
                Move(fryer.Approach,fryer.WorkContact);yield return Aim(fryer.WorkContact);Check(pi.Target==fryer,"Visible hint and actual interaction select physical fryer");
                Check(hint.CurrentHint!=null&&hint.CurrentHint.Contains("G")&&!hint.CurrentHint.Contains("J ·"),"Interact hint uses G once without reinterpreting it as rotate key");
                var potato=day.inventory.StoredSlots.First(s=>s.item.ingredient==IngredientKind.Potato);var item=potato.item;potato.item=null;yield return Frame();
                Check(hint.CurrentHint.Contains("Thiếu khoai tây")&&!hint.CurrentHint.Contains("G ·"),"Missing-stock hint explains why no action is available");
                int money=day.shop.Money;float cost=day.ingredientCost;yield return SendKey(GameAction.Interact);
                Check(hint.CurrentFeedback!=null&&hint.CurrentFeedback.Contains("Thiếu khoai tây"),"Failed interaction has visible short feedback despite hidden legacy HUD");
                Check(!hint.FeedbackNeedsSeparateRow,"Identical failure and context hint use one visible row without duplication");
                Check(!fryer.busy&&day.shop.Money==money&&day.ingredientCost==cost,"Failed action leaves money and ingredients unchanged");
                yield return Screenshot("Missing_Ingredient.png");potato.item=item;
                day.hud.Notify("Nhấn E để đặt · F để dùng");yield return Frame();
                Check(hint.CurrentFeedback.Contains("G")&&hint.CurrentFeedback.Contains("H")&&!hint.CurrentFeedback.Contains("Nhấn E"),"Feedback uses saved G and H controls");
                var foreground=hint.CurrentFeedback;day.tasks.staff[0].worker.Say("Đang đi lấy nguyên liệu");yield return Frame();
                Check(hint.CurrentFeedback==foreground,"Background NPC chatter does not replace player feedback");
                var raw=day.inventory.StoredSlots.First(s=>s.item.canCut&&s.item.ingredient!=IngredientKind.Potato);if(raw.fridge)raw.fridge.SetOpen(true);Check(day.burger.carry.Take(raw),"Fixture puts a real ingredient in player hand");yield return Frame();
                Check(fryer.Prompt.Contains("Tay đang bận")&&!fryer.Prompt.Contains("[E]"),"Busy hands show a reason before pressing interact");yield return SendKey(GameAction.Interact);
                Check(hint.CurrentFeedback!=null&&hint.CurrentFeedback.Contains("Tay đang bận"),"Busy-hands failure gives visible feedback");yield return Screenshot("Hands_Busy.png");
                Check(raw.Prompt.Contains("[E]")&&!raw.Prompt.Contains("nhân viên"),"Player's own reserved origin offers return instead of a false NPC-busy warning");raw.Interact();Check(!day.burger.carry.Held&&raw.item,"Player can place ingredient back into own origin with interact");
                fryer.owner=day.tasks.staff[0];yield return Frame();Check(hint.CurrentHint.Contains("Trạm đang bận"),"NPC-owned station shows busy message");yield return SendKey(GameAction.Interact);Check(hint.CurrentFeedback.Contains("Trạm đang bận"),"Busy-station click explains refusal");yield return Screenshot("Station_Busy.png");fryer.owner=null;
                yield return SendKey(GameAction.Interact);Check(fryer.busy,"Remapped G actually starts the fryer");yield return Frame();Check(hint.CurrentHint.Contains("Đang chiên"),"Processing state displays a short countdown");
                float began=Time.realtimeSinceStartup;while(!fryer.ready&&Time.realtimeSinceStartup-began<8)yield return null;yield return Frame();Check(fryer.ready&&hint.CurrentHint.Contains("G"),"Ready station shows remapped collection key");yield return SendKey(GameAction.Interact);Check(MealService.Current.Held==MealKind.Fries,"Remapped G collects prepared food");yield return SendKey(GameAction.DropItem);Check(MealService.Current.Held==MealKind.None&&!fryer.ready,"Remapped R drops held food");
                day.hud.Notify("Thông báo thử tự ẩn");yield return Frame();Check(hint.CurrentFeedback!=null,"Short feedback appears");yield return new WaitForSecondsRealtime(3.7f);yield return Frame();Check(hint.CurrentFeedback==null,"Feedback automatically disappears");
                day.hud.Notify("Không hiện sau menu");ControlsMenu.Current.Open();yield return Frame();Check(hint.CurrentHint==null&&hint.CurrentFeedback==null,"Controls menu hides context and feedback");ControlsMenu.Current.Close();yield return Frame();yield return Frame();
                StaffTaskUI.Current.OpenBoard();yield return Frame();Check(hint.CurrentHint==null&&hint.CurrentFeedback==null,"Staff board hides context and feedback");StaffTaskUI.Current.Close();yield return Frame();
                var gate=Object.FindFirstObjectByType<TennisGate>();Check(gate&&GameBindings.FormatHint(gate.Prompt).Contains("[G]"),"Tennis prompt is also remapped exactly once");
                var slots=Object.FindObjectsByType<StockSlot>(FindObjectsSortMode.None);var slot=slots.First(s=>s.item&&!s.fridge);slot.reserved=true;Check(!slot.Prompt.Contains("[E]")&&slot.Prompt.Contains("nhân viên"),"Reserved shelf does not promise a usable key");slot.reserved=false;
                var board=Object.FindObjectsByType<KitchenAppliance>(FindObjectsSortMode.None).First(a=>a.process==KitchenProcess.Cut);Check(!board.Prompt.Contains("[E]"),"Empty chopping board explains need to carry raw vegetables first");
                var staff=day.tasks.staff.First(s=>s.displayName=="Lan");staff.activity="Chờ tiếp rau trong tủ bếp để tiếp tục phiếu đang làm";
                Move(staff.transform.position+new Vector3(0,0,-2.5f),staff.transform.position+Vector3.up*1.8f);yield return Aim(staff.transform.position+Vector3.up*1.8f);yield return Frame();
                var label=staff.worker.motor.label;label.ForceMeshUpdate();Check(label.text==staff.displayName+"\nChờ nguyên liệu"&&label.text.Length<55,"World nameplate shows only name and short status");Check(label.fontSize==11&&label.transform.localScale.x<.1f,"World nameplate uses reduced font and world size");Check(label.enabled,"Nearby visible staff has a readable nameplate");
                day.hud.DismissFeedback();yield return Frame();yield return Screenshot("Compact_Staff_Labels.png");
                var blocker=GameObject.CreatePrimitive(PrimitiveType.Cube);blocker.name="HUD fixture occluding wall";blocker.transform.position=Vector3.Lerp(third.followCamera.transform.position,label.transform.position,.78f);blocker.transform.localScale=Vector3.one*.8f;Physics.SyncTransforms();yield return Frame();Check(!label.enabled,"Nameplate is hidden behind an obstacle");blocker.SetActive(false);Destroy(blocker);yield return Frame();
                Move(staff.transform.position+new Vector3(12,0,-12),staff.transform.position);yield return Frame();Check(!label.enabled,"Distant staff labels are hidden");
                var minimal=Object.FindFirstObjectByType<MinimalGameHUD>();minimal.Apply();Check(minimal.businessUI.dayText.text.Contains("NGÀY")&&minimal.businessUI.dayText.text.Contains("TIỀN"),"Top-right HUD keeps day and money");Check(!minimal.businessUI.voiceText.transform.parent.gameObject.activeSelf,"Voice volume panel remains hidden");Check(!day.hud.promptText.transform.parent.gameObject.activeSelf,"Large legacy instruction panel remains hidden");
                File.AppendAllText(Path.Combine(Folder,"Checks.txt"),failures==0?"DONE: PASS\n":"DONE: "+failures+" FAILURES\n");
            }
            finally
            {
                GameBindings.Save(bindings);if(had)PlayerPrefs.SetString(GameBindings.PreferenceKey,saved);else PlayerPrefs.DeleteKey(GameBindings.PreferenceKey);PlayerPrefs.Save();GameBindings.Reload();
                InputSystem.RemoveDevice(keyboard);InputSystem.RemoveDevice(mouse);Time.timeScale=scale;
            }
        }
    }
}
#endif
