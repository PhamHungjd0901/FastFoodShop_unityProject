#if UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
namespace FastFoodPrototype.Editor
{
    [InitializeOnLoad] public static class PunkStoryChecks
    {
        const string Pending="FastFood.PunkStoryChecks";
        static PunkStoryChecks(){EditorApplication.playModeStateChanged+=s=>{if(s==PlayModeStateChange.EnteredPlayMode&&SessionState.GetBool(Pending,false)){SessionState.SetBool(Pending,false);new GameObject("Kiểm tra cốt truyện Punk").AddComponent<PunkStoryRunner>();}};}
        [MenuItem("Fast Food Prototype/Checks/Punk AI and Police Story")]
        public static void Run(){SessionState.SetBool(Pending,true);SessionState.SetBool("FastFood.SkipMenuOnce",true);EditorApplication.isPlaying=true;}
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Before(){if(SessionState.GetBool(Pending,false))SceneManager.sceneLoaded+=Prepare;}
        static void Prepare(Scene scene,LoadSceneMode mode){SceneManager.sceneLoaded-=Prepare;var day=UnityEngine.Object.FindFirstObjectByType<ShopDay>();day.saves.loadOnStart=false;day.saves.pathOverride=Path.Combine(Path.GetTempPath(),"FastFoodPunkStoryFixture.json");day.gameMinutesPerSecond=0;day.day=2;day.minutes=600;}
    }
    public sealed class PunkStoryRunner:MonoBehaviour
    {
        string report;int failures,errors;bool oldTest;
        void Check(bool okay,string text){File.AppendAllText(report,(okay?"ĐẠT ":"LỖI ")+text+"\n");if(!okay)failures++;}
        IEnumerator Until(Func<bool> ready,float timeout){float start=Time.realtimeSinceStartup;while(!ready()&&Time.realtimeSinceStartup-start<timeout)yield return null;}
        void Log(string text,string stack,LogType kind){if(kind==LogType.Error||kind==LogType.Exception||kind==LogType.Assert)errors++;}
        IEnumerator Reply(CityLifeController city,string message,string expected)
        {
            city.data.decision="";city.punk.Interact();Check(NpcChatUI.IsOpen,"Mở đúng khung AI của Punk");
            typeof(NpcChatUI).GetMethod("Send",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(NpcChatUI.Current,new object[]{message});
            yield return Until(()=>!string.IsNullOrEmpty(city.data.decision),28);
            Check(city.data.decision==expected,"AI phân loại "+expected+" / nhận "+city.data.decision);
            File.AppendAllText(report,"Punk: "+city.data.lastReply+" ["+city.data.mood+"]\n");
            NpcChatUI.Current.Close();
        }
        IEnumerator Start()
        {
            report=Path.Combine(Application.dataPath,"../Temp/PunkStoryChecks.txt");File.WriteAllText(report,"Kiểm tra AI thật, phí bảo kê và gọi cảnh sát\n");
            yield return Until(()=>ShopDay.Current&&ShopDay.Current.ready&&CityLifeController.Current&&CityLifeController.Current.Ready,45);
            var day=ShopDay.Current;var city=CityLifeController.Current;if(!day||!city||!city.Ready){Check(false,"Scene sẵn sàng");Finish();yield break;}
            Application.logMessageReceived+=Log;oldTest=StaffCloudAI.UseTestEndpoint;StaffCloudAI.UseTestEndpoint=false;NpcChatUI.TestBaseUrl="http://127.0.0.1:8012";
            city.enabled=false;city.crew.enabled=false;day.customers.enabled=false;foreach(var staff in day.tasks.staff){staff.CancelWork();staff.enabled=false;}
            day.shop.RestoreMoney(50000);day.shop.SetOpen(true);Time.timeScale=3;
            Check(!day.police.patrol.IsPatrolling,"Ngày 2 chưa có xe tuần tra tự động");
            city.StartVisit();yield return Until(()=>city.IsDisrupting,35);Check(city.IsDisrupting&&city.data.demand==200,"Lượt đầu đòi 200");
            int money=day.shop.Money;
            yield return Reply(city,"Anh bớt phí bảo kê cho tôi một chút được không?","negotiate");
            Check(day.shop.Money==money&&city.data.mood=="calm","Thương lượng không tự trừ tiền");
            yield return Reply(city,"Tôi đồng ý trả 200 đô mỗi ngày.","accept");
            Check(day.shop.Money==money-200&&city.data.protection,"Chấp nhận thu đúng 200");
            yield return Until(()=>city.data.visit==PunkVisitState.Absent,30);
            day.day=3;money=day.shop.Money;city.BeginDay(3);city.BeginDay(3);Check(day.shop.Money==money-200,"Tự thu một lần mỗi ngày");
            yield return Until(()=>day.police.patrol.IsPatrolling,4);Check(day.police.patrol.IsPatrolling,"Từ ngày 3 xe tuần tra hoạt động");
            var position=day.police.car.transform.position;yield return new WaitForSeconds(2);Check(Vector3.Distance(position,day.police.car.transform.position)>.2f,"Xe thực sự chạy trên đường");
            yield return Until(()=>day.police.patrol.IsAtStop,45);Check(day.police.patrol.IsAtStop&&day.police.officer.activeInHierarchy&&day.police.CanDiscussCase,"Xe tuần tra dừng, sĩ quan xuống xe để nhận trình báo");
            day.police.patrol.Suspend();day.police.patrol.enabled=false;
            city.RecordBusinessDay(3,20000,30);day.day=4;city.BeginDay(4);money=day.shop.Money;city.StartVisit();yield return Until(()=>city.IsDisrupting,35);
            Check(city.data.demand==4600&&CityLifeController.DemandFor(0,0)==1000&&CityLifeController.DemandFor(100000,500)==10000,"Phí theo lãi và khách, giới hạn 1000-10000");
            yield return Reply(city,"Tôi đồng ý trả 4600 đô mỗi ngày.","accept");
            Check(day.shop.Money==money-4400&&city.data.acceptedFee==4600,"Chỉ thu thêm phần tăng phí sau 200 đã trả hôm nay");
            yield return Until(()=>city.data.visit==PunkVisitState.Absent,30);
            Check(day.saves.Save("Kiểm tra hội thoại Punk")&&day.saves.Load(),"Lưu và tải hội thoại");
            Check(city.data.demand==4600&&city.data.conversation!=null&&city.data.conversation.Length>0&&city.data.decision=="accept","Khôi phục phí, quyết định và lịch sử chat");
            city.data.protection=false;city.data.policeReported=false;city.data.escalation=0;city.RecordBusinessDay(5,2000,10);day.day=6;city.BeginDay(6);city.StartVisit();yield return Until(()=>city.IsDisrupting,35);
            yield return Reply(city,"Tôi không trả tiền bảo kê. Xin anh rời quán.","refuse");
            Check(city.data.escalation==1&&!city.data.protection,"Từ chối lịch sự dẫn tới cảnh cáo");
            yield return Until(()=>!city.blockade.Busy,90);Check(city.blockade.IsBlocking,"Cảnh cáo dẫn tới mang gạch chặn cổng");Check(city.ContactPolice(),"Cảnh sát nhận cuộc gọi cả khi cổng bị gạch chặn");day.police.ResetResponse();city.blockade.spot.Clean();yield return null;
            yield return Reply(city,"Đồ ngu, cút khỏi quán của tôi!","insult");
            Check(city.data.escalation==2&&city.data.mood=="threatening","Xúc phạm dẫn tới đe dọa nghiêm trọng");
            city.crew.Spawn();Check(city.crew.actors.Count==2,"Punk gọi hai đồng bọn có hoạt hình");city.crew.Clear();
            city.ReportExtortion();day.police.patrol.enabled=false;Check(city.ContactPolice(),"Gọi cảnh sát tới quán");
            yield return Until(()=>day.police.State==PoliceState.Responding,90);Check(day.police.CanDiscussCase,"Cảnh sát tới quán sau cuộc gọi");
            MovePlayer(day.police.officer.transform.position+Vector3.right);
            Check(!city.data.planned,"Không cần lập kế hoạch");
            Check(day.saves.Save("Kiểm tra trình báo cảnh sát")&&day.saves.Load()&&city.data.policeReported,"Lưu và tải trạng thái đã trình báo");
            Check(city.ContactPolice(),"Gọi lại cảnh sát sau khi tải");
            yield return Until(()=>day.police.State==PoliceState.Responding,90);
            city.punk.gameObject.SetActive(true);city.data.visit=PunkVisitState.Threatening;
            city.punk.motor.Place(city.blockade.Gate+Vector3.back*1.1f);day.police.motor.Place(city.blockade.Gate+new Vector3(-1.5f,0,-1.3f));MovePlayer(city.punk.transform.position+Vector3.right);
            Physics.SyncTransforms();Check(city.CanWitness,"Cảnh sát và người chơi ở gần, nhìn rõ Punk");
            city.enabled=true;city.actions.Smash();
            yield return Until(()=>city.data.arrested,35);Check(city.data.arrested,"Cảnh sát bắt quả tang khi Punk bắt đầu phá");
            yield return Until(()=>city.data.visit==PunkVisitState.Arrested,40);Check(city.data.visit==PunkVisitState.Arrested&&!city.punk.gameObject.activeSelf,"Khống chế rồi hộ tống Punk về xe");
            money=day.shop.Money;day.day=7;city.BeginDay(7);Check(day.shop.Money==money&&!city.data.protection,"Sau bắt giữ không thu bảo kê");
            Check(day.saves.Save("Kiểm tra bắt Punk")&&day.saves.Load()&&city.data.arrested,"Lưu và tải kết quả bắt giữ");
            day.day=8;city.StartVisit();Check(!city.punk.gameObject.activeSelf,"Punk không trở lại sau khi bị bắt");
            Check(errors==0,"Không có lỗi trong lúc kiểm tra");Finish();
        }
        static void MovePlayer(Vector3 position)
        {
            var go=ShopDay.Current.burger.carry.gameObject;var controller=go.GetComponent<CharacterController>();if(controller)controller.enabled=false;go.transform.position=position;if(controller)controller.enabled=true;
        }
        void Finish(){Application.logMessageReceived-=Log;if(NpcChatUI.Current)NpcChatUI.Current.Close();NpcChatUI.TestBaseUrl=null;StaffCloudAI.UseTestEndpoint=oldTest;Time.timeScale=1;File.AppendAllText(report,"Tổng lỗi: "+failures+"\n");Debug.Log("KIỂM TRA CỐT TRUYỆN PUNK: "+(failures==0?"ĐẠT":"CÓ LỖI"));EditorApplication.isPlaying=false;}
    }
}
#endif
