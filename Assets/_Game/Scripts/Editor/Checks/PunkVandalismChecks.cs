#if UNITY_EDITOR
using System.Collections;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
namespace FastFoodPrototype.Editor
{
    [InitializeOnLoad] public static class PunkVandalismChecks
    {
        const string Pending="FastFood.PunkVandalismChecks";
        static PunkVandalismChecks(){EditorApplication.playModeStateChanged+=s=>{if(s==PlayModeStateChange.EnteredPlayMode&&SessionState.GetBool(Pending,false)){SessionState.SetBool(Pending,false);new GameObject("Kiểm tra Punk phá đồ").AddComponent<PunkVandalismRunner>();}};}
        [MenuItem("Fast Food Prototype/Checks/Punk Vandalism")]
        public static void Run(){SessionState.SetBool(Pending,true);SessionState.SetBool("FastFood.SkipMenuOnce",true);EditorApplication.isPlaying=true;}
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Before(){if(SessionState.GetBool(Pending,false))SceneManager.sceneLoaded+=Prepare;}
        static void Prepare(Scene scene,LoadSceneMode mode){SceneManager.sceneLoaded-=Prepare;var day=Object.FindFirstObjectByType<ShopDay>();day.saves.loadOnStart=false;day.saves.pathOverride=Path.Combine(Path.GetTempPath(),"FastFoodPunkVandalismFixture.json");day.gameMinutesPerSecond=0;}
    }
    public sealed class PunkVandalismRunner:MonoBehaviour
    {
        int failures,errors;string report;
        void Check(bool okay,string words){File.AppendAllText(report,(okay?"ĐẠT ":"LỖI ")+words+"\n");if(!okay)failures++;}
        void Log(string text,string stack,LogType type){if(type==LogType.Error||type==LogType.Exception||type==LogType.Assert)errors++;}
        IEnumerator Start()
        {
            report=Path.Combine(Application.dataPath,"../Temp/PunkVandalismChecks.txt");File.WriteAllText(report,"Kiểm tra phá đồ, sửa, bỏ và lưu tiến trình\n");
            float began=Time.realtimeSinceStartup;while((!ShopDay.Current||!ShopDay.Current.ready||!CityLifeController.Current||!CityLifeController.Current.Ready)&&Time.realtimeSinceStartup-began<45)yield return null;
            var day=ShopDay.Current;var city=CityLifeController.Current;if(!day||!city||!city.Ready){Check(false,"Scene sẵn sàng");Finish();yield break;}
            Application.logMessageReceived+=Log;city.enabled=false;city.crew.enabled=false;day.police.patrol.enabled=false;day.customers.enabled=false;foreach(var staff in day.tasks.staff){staff.CancelWork();staff.enabled=false;}
            city.data.visit=PunkVisitState.Threatening;city.data.refused=true;city.data.escalation=2;city.punk.gameObject.SetActive(true);day.customers.EnsureNavigation();
            Check(city.punk.motor.Place(day.customers.queues[0]),"Đặt Punk trong quán");
            Time.timeScale=3;PunkDamage.Install();var targets=Object.FindObjectsByType<PunkDamage>(FindObjectsSortMode.None);
            foreach(var kind in new[]{PunkDamageKind.Table,PunkDamageKind.Chair})
            {
                var target=targets.Where(t=>t.kind==kind).OrderBy(t=>Vector3.Distance(t.transform.position,city.punk.transform.position)).FirstOrDefault();
                if(!target){Check(false,"Có mục tiêu "+kind);continue;}
                int hits=city.actions.Hits,kicks=city.actions.Kicks;
                Check(city.actions.Smash(target),"Bắt đầu phá "+target.Title);
                float attackStart=Time.realtimeSinceStartup;if(kind==PunkDamageKind.Table){while(!city.punk.Attacking&&city.actions.Busy&&Time.realtimeSinceStartup-attackStart<30)yield return null;yield return new WaitForSeconds(.35f);typeof(PunkCarryRunner).GetMethod("TakePicture",System.Reflection.BindingFlags.Static|System.Reflection.BindingFlags.NonPublic).Invoke(null,new object[]{city.punk.transform.position,"PunkAttack"});}while(city.actions.Busy&&Time.realtimeSinceStartup-attackStart<35)yield return null;
                Check(target.Broken,"Phá hỏng "+target.Title+" / "+city.punk.motor.BlockedReason);
                Check(city.actions.Hits>hits&&city.actions.Kicks>kicks,"Đã đánh và đá "+target.Title);
                {
                    var seat=Object.FindObjectsByType<CustomerSeat>(FindObjectsSortMode.None).FirstOrDefault(s=>kind==PunkDamageKind.Chair?s.GetComponentInParent<PunkDamage>()==target:s.table&&s.table.GetComponentInParent<PunkDamage>()==target);
                    Check(seat&&!seat.TryReserve(null,out var unused),"Đồ hỏng không nhận khách ngồi");
                }
                day.shop.RestoreMoney(0);Check(!target.Repair()&&target.Broken,"Thiếu tiền không sửa");
                day.shop.RestoreMoney(10000);int money=day.shop.Money;Check(target.Repair()&&!target.Broken&&day.shop.Money==money-target.RepairCost,"Sửa đúng giá "+target.RepairCost);
            }
            var table=targets.First(t=>t.kind==PunkDamageKind.Table);var chair=targets.First(t=>t.kind==PunkDamageKind.Chair);var door=targets.First(t=>t.kind==PunkDamageKind.Door);
            door.Break();Check(!door.Broken&&!city.actions.Smash(door),"Punk không phá cửa kể cả khi chọn trực tiếp");
            int legacyMoney=day.shop.Money;door.gameObject.SetActive(false);door.Restore(new PunkDamageSave{broken=true,discarded=true});
            Check(!door.Broken&&!door.Discarded&&door.gameObject.activeSelf&&door.GetComponent<InteractiveDoor>().enabled&&day.shop.Money==legacyMoney,"Cửa bị bỏ trong save cũ được khôi phục miễn phí");
            table.Break();chair.Break();day.saves.Save("Kiểm tra đồ hỏng");table.Repair();chair.Repair();
            Check(day.saves.Load()&&table.Broken&&chair.Broken&&!door.Broken,"Tải lại phục hồi bàn, ghế hỏng và giữ cửa nguyên vẹn");
            city.blockade.Restore(null);city.data.visit=PunkVisitState.Threatening;city.data.refused=true;city.data.escalation=2;city.punk.gameObject.SetActive(true);
            city.punk.motor.Place(city.blockade.Gate+new Vector3(-3,0,-3));
            Check(city.blockade.OrderCrate(),"Punk bắt đầu tới thùng lớn có sẵn để chặn cửa");
            bool sawPush=false;float pushStart=Time.realtimeSinceStartup;
            while(city.blockade.Busy&&Time.realtimeSinceStartup-pushStart<45){sawPush|=city.punk.Pushing;yield return null;}
            Check(sawPush&&!city.blockade.Busy&&city.blockade.CrateBlocking,"Punk dùng hoạt ảnh đẩy thùng vật lý tới cửa");
            Check(!door.Broken&&door.GetComponent<InteractiveDoor>().enabled&&!day.customers.EnsureNavigation(),"Thùng chặn khách, cửa vẫn nguyên vẹn");
            int calls=day.police.AcceptedCalls;Check(city.ContactPolice()&&day.police.AcceptedCalls==calls+1,"Gọi cảnh sát được khi thùng chặn cửa");day.police.ResetResponse();
            var crate=city.blockade.Crate;var cratePosition=crate.transform.position;day.saves.Save("Kiểm tra thùng chặn cửa");
            Check(Vector3.Distance(city.punk.transform.position,cratePosition)>1.2f,"Punk tự đi sang bên sau khi chặn cửa, không đứng ghì thùng");
            var player=day.burger.carry.GetComponent<FPSController>();player.CanControl=true;player.LockCursor();
            var capsule=player.GetComponent<CharacterController>();capsule.enabled=false;player.transform.position=new Vector3(cratePosition.x,city.blockade.Gate.y,cratePosition.z+.9f);player.transform.rotation=Quaternion.LookRotation(Vector3.back);capsule.enabled=true;Physics.SyncTransforms();
            bool playerPushed=false,heldPush=false;string pushRay="trống";float playerPushStart=Time.time;
            var oldKeyboard=Keyboard.current;var oldMouse=Mouse.current;var oldBackground=InputSystem.settings.backgroundBehavior;var oldEditor=InputSystem.settings.editorInputBehaviorInPlayMode;
            var testKeyboard=InputSystem.AddDevice<Keyboard>("Kiểm tra đẩy thùng");var testMouse=InputSystem.AddDevice<Mouse>("Kiểm tra chuột đẩy thùng");
            InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;InputSystem.settings.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            try
            {
                while(Time.time-playerPushStart<3)
                {
                    testKeyboard.MakeCurrent();testMouse.MakeCurrent();InputSystem.QueueStateEvent(testKeyboard,new KeyboardState(Key.LeftShift,Key.W));InputSystem.QueueStateEvent(testMouse,new MouseState().WithButton(MouseButton.Left));yield return null;
                    playerPushed|=player.thirdPerson&&player.thirdPerson.IsPushing;heldPush|=GameBindings.Held(GameAction.Push);if(Physics.Raycast(player.transform.position+Vector3.up*.75f,player.transform.forward,out var contact,1.5f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))pushRay=contact.collider.name;
                }
            }
            finally
            {
                InputSystem.RemoveDevice(testKeyboard);InputSystem.RemoveDevice(testMouse);if(oldKeyboard!=null&&oldKeyboard.added)oldKeyboard.MakeCurrent();if(oldMouse!=null&&oldMouse.added)oldMouse.MakeCurrent();
                InputSystem.settings.backgroundBehavior=oldBackground;InputSystem.settings.editorInputBehaviorInPlayMode=oldEditor;
            }
            yield return null;yield return null;
            bool entranceOpen=day.customers.EnsureNavigation();
            Check(playerPushed&&Vector3.Distance(crate.transform.position,cratePosition)>1&&!city.blockade.CrateBlocking&&entranceOpen,"Shift + W + chuột trái đẩy thùng ra, khách vào lại / đẩy="+playerPushed+" phím="+heldPush+" tia="+pushRay+" tay="+day.burger.carry.HandsFree+" third="+(bool)player.thirdPerson+" từ="+cratePosition+" tới="+crate.transform.position+" người="+player.transform.position+" chặn="+city.blockade.CrateBlocking+" lối="+entranceOpen);
            Check(day.saves.Load()&&Vector3.Distance(crate.transform.position,cratePosition)<.01f&&city.blockade.CrateBlocking,"Tải save khôi phục vị trí thùng chặn cửa");
            city.blockade.Restore(null);Check(!city.blockade.CrateBlocking&&day.customers.EnsureNavigation(),"Lượt thử mới trả thùng về chỗ cũ");
            var fps=day.burger.carry.GetComponent<FPSController>();fps.enabled=false;fps.CanControl=true;
            var third=day.burger.carry.GetComponent<IUHThirdPerson>();if(third)third.enabled=false;
            Cursor.lockState=CursorLockMode.Locked;Cursor.visible=false;
            var controls=day.burger.carry.GetComponent<PunkDamageControls>();
            foreach(var candidate in targets.Where(t=>t.kind==PunkDamageKind.Table))
            {
                candidate.Break();Aim(candidate,day);yield return null;controls.RefreshTarget();
                Check(controls.Target==candidate,"Chọn đúng từng bàn hỏng dù vùng lau bàn che tia: "+candidate.name);
            }
            Aim(table,day);yield return null;controls.RefreshTarget();
            var blocker=GameObject.CreatePrimitive(PrimitiveType.Cube);blocker.name="Vật cản kiểm tra tia ngắm";blocker.transform.position=day.hud.interaction.fpsCamera.transform.position+day.hud.interaction.fpsCamera.transform.forward*.4f;blocker.transform.localScale=Vector3.one*.2f;Physics.SyncTransforms();controls.RefreshTarget();
            Check(!controls.Target,"Vật cản thường vẫn che bàn hỏng");blocker.SetActive(false);Destroy(blocker);yield return null;controls.RefreshTarget();
            var cam=day.hud.interaction.fpsCamera.transform;Physics.Raycast(cam.position,cam.forward,out var hit,3,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
            Check(controls.Target==table,"Nhìn đúng bàn hỏng / tia="+(hit.collider?hit.collider.name:"trống")+" khóa="+Cursor.lockState+" điều khiển="+fps.CanControl+" chặn="+ControlsMenu.BlocksGameplay+" bàn="+table.name);
            int before=day.shop.Money;yield return Press(Key.Y);Check(!table.Broken&&day.shop.Money==before-300,"Phím Y sửa bàn");
            table.Break();Aim(table,day);yield return null;yield return Press(Key.X);
            Check(table.Discarded&&!table.gameObject.activeSelf&&!day.GetComponent<DemolitionTool>().IsActive,"Phím X bỏ đồ, không bật tháo dỡ");
            foreach(var candidate in new[]{chair})
            {
                candidate.Break();AimSide(candidate,day);yield return null;controls.RefreshTarget();Check(controls.Target==candidate,"Ngắm để dùng phím với "+candidate.Title);
                before=day.shop.Money;yield return Press(Key.Y);Check(!candidate.Broken&&day.shop.Money==before-candidate.RepairCost,"Phím Y sửa "+candidate.Title+" đúng giá "+candidate.RepairCost);
                candidate.Break();AimSide(candidate,day);yield return null;yield return Press(Key.X);Check(candidate.Discarded&&!candidate.gameObject.activeSelf&&!day.GetComponent<DemolitionTool>().IsActive,"Phím X bỏ "+candidate.Title);
            }
            day.saves.Save("Kiểm tra đồ đã bỏ");Check(day.saves.Load()&&table.Discarded&&!table.gameObject.activeSelf,"Lưu và tải giữ trạng thái bỏ đồ");
            Check(errors==0,"Không có lỗi trong lúc kiểm tra");Finish();
        }
        static void Aim(PunkDamage target,ShopDay day)
        {
            var collider=target.GetComponentsInChildren<Collider>().First(c=>c.enabled&&!c.isTrigger);var camera=day.hud.interaction.fpsCamera.transform;
            camera.position=collider.bounds.center+Vector3.up*1.3f;camera.LookAt(collider.bounds.center);
        }
        static IEnumerator Press(Key key){InputSystem.QueueStateEvent(Keyboard.current,new KeyboardState(key));yield return null;yield return null;InputSystem.QueueStateEvent(Keyboard.current,new KeyboardState());yield return null;}
        static void AimSide(PunkDamage target,ShopDay day)
        {
            var bounds=target.GetComponentsInChildren<Collider>().First(c=>c.enabled&&!c.isTrigger).bounds;var camera=day.hud.interaction.fpsCamera.transform;var controls=day.burger.carry.GetComponent<PunkDamageControls>();
            foreach(var offset in new[]{Vector3.back*(bounds.extents.z+.8f),Vector3.forward*(bounds.extents.z+.8f),Vector3.left*(bounds.extents.x+.8f),Vector3.right*(bounds.extents.x+.8f),Vector3.up*(bounds.extents.y+.5f)})
            {camera.position=bounds.center+offset;camera.LookAt(bounds.center);Physics.SyncTransforms();controls.RefreshTarget();if(controls.Target==target)return;}
        }
        void Finish(){Application.logMessageReceived-=Log;Time.timeScale=1;File.AppendAllText(report,"Tổng lỗi: "+failures+"\n");Debug.Log("KIỂM TRA PHÁ ĐỒ: "+(failures==0?"ĐẠT":"CÓ LỖI"));EditorApplication.isPlaying=false;}
    }
}
#endif
