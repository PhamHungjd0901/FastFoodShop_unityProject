#if UNITY_EDITOR
using System.Collections;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
namespace FastFoodPrototype.Editor
{
    [InitializeOnLoad] public static class PunkScareChecks
    {
        const string Pending="FastFood.PunkScareChecks";
        static PunkScareChecks(){EditorApplication.playModeStateChanged+=s=>{if(s==PlayModeStateChange.EnteredPlayMode&&SessionState.GetBool(Pending,false)){SessionState.SetBool(Pending,false);new GameObject("Kiểm tra Punk đuổi khách").AddComponent<PunkScareRunner>();}};}
        [MenuItem("Fast Food Prototype/Checks/Punk Scare Customers")]
        public static void Run(){SessionState.SetBool(Pending,true);SessionState.SetBool("FastFood.SkipMenuOnce",true);EditorApplication.isPlaying=true;}
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Before(){if(SessionState.GetBool(Pending,false))SceneManager.sceneLoaded+=Prepare;}
        static void Prepare(Scene scene,LoadSceneMode mode){SceneManager.sceneLoaded-=Prepare;var day=Object.FindFirstObjectByType<ShopDay>();day.saves.loadOnStart=false;day.saves.pathOverride=Path.Combine(Path.GetTempPath(),"FastFoodPunkScareFixture.json");day.gameMinutesPerSecond=0;}
    }
    public sealed class PunkScareRunner:MonoBehaviour
    {
        string report;int failures;
        void Check(bool okay,string text){File.AppendAllText(report,(okay?"ĐẠT ":"LỖI ")+text+"\n");if(!okay)failures++;}
        IEnumerator Start()
        {
            report=Path.Combine(Application.dataPath,"../Temp/PunkScareChecks.txt");File.WriteAllText(report,"Kiểm tra khách bị đe dọa\n");
            float began=Time.realtimeSinceStartup;while((!ShopDay.Current||!ShopDay.Current.ready||!CityLifeController.Current||!CityLifeController.Current.Ready)&&Time.realtimeSinceStartup-began<45)yield return null;
            var day=ShopDay.Current;var city=CityLifeController.Current;if(!day||!city||!city.Ready){Check(false,"Scene sẵn sàng");Finish();yield break;}
            city.enabled=false;city.crew.enabled=false;day.police.patrol.enabled=false;day.customers.enabled=false;foreach(var staff in day.tasks.staff){staff.CancelWork();staff.enabled=false;}
            day.shop.SetOpen(true);city.data.visit=PunkVisitState.Threatening;city.data.refused=true;city.data.escalation=2;city.punk.gameObject.SetActive(true);Time.timeScale=3;
            for(int pass=0;pass<2;pass++)
            {
                var customer=day.customers.Spawn(pass);Check(customer,"Tạo khách thật");if(!customer)continue;
                customer.patience=2000;float start=Time.realtimeSinceStartup;while(customer&&!customer.arrived&&Time.realtimeSinceStartup-start<30)yield return null;
                Check(customer&&customer.arrived,"Khách đến quầy");if(!customer)continue;
                if(pass==1)
                {
                    day.tasks.ReceiveOrder(customer);start=Time.realtimeSinceStartup;while(customer&&!customer.IsSeated&&Time.realtimeSinceStartup-start<20)yield return null;
                    Check(customer&&customer.IsSeated,"Khách có phiếu và ngồi ghế");
                }
                if(!customer)continue;
                city.punk.motor.Place(day.customers.queues[pass]+Vector3.back*3);
                int missed=day.missed,reviews=city.reputation.reviews;var ticket=customer.ticket;var seat=customer.Seat;
                var action=city.actions;if(pass==1){city.crew.Spawn();Check(city.crew.actors.Count==2,"Hai đồng bọn xuất hiện");if(city.crew.actors.Count>0)action=city.crew.actors[0].GetComponent<PunkActions>();}var actor=action.actor?action.actor:city.punk;
                Check(action.Scare(customer),"Punk bắt đầu tới cảnh cáo");start=Time.realtimeSinceStartup;
                while(action.Busy&&Time.realtimeSinceStartup-start<35)yield return null;
                Check(customer&&customer.Frightened,"Khách rời đi do bị đe dọa");
                Check(actor.GetComponentsInChildren<TMPro.TextMeshPro>().Any(t=>t.gameObject.activeInHierarchy&&t.text==action.WarningLine),"Hiện lời đe dọa tiếng Việt trên đầu Punk");
                Check(day.missed==missed+1&&city.reputation.reviews==reviews+1,"Mất đơn và thêm đánh giá 0%");
                if(ticket)Check(ticket.state==TicketState.Cancelled,"Hủy phiếu để nhân viên không tiếp tục nấu");
                if(customer)customer.ScaredAway("Tôi đi ngay!");Check(day.missed==missed+1&&city.reputation.reviews==reviews+1,"Không trừ uy tín hoặc mất đơn hai lần");
                start=Time.realtimeSinceStartup;while(customer&&Time.realtimeSinceStartup-start<30)yield return null;
                Check(!customer,"Khách thực sự đi ra khỏi quán");Check(!seat||!seat.Occupant,"Ghế được giải phóng");
            }
            city.crew.Clear();Check(city.data.scaredCustomers==2,"Ghi nhận đủ hai khách bị đuổi");
            day.saves.Save("Kiểm tra Punk đuổi khách");city.data.scaredCustomers=0;Check(day.saves.Load()&&city.data.scaredCustomers==2,"Lưu và tải giữ số khách đã bị đuổi");
            Finish();
        }
        void Finish(){Time.timeScale=1;File.AppendAllText(report,"Tổng lỗi: "+failures+"\n");Debug.Log("KIỂM TRA ĐUỔI KHÁCH: "+(failures==0?"ĐẠT":"CÓ LỖI"));EditorApplication.isPlaying=false;}
    }
}
#endif
