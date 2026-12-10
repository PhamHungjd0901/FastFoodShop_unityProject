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
    [InitializeOnLoad] public static class CityLifePlaytest
    {
        const string Pending="FastFood.CityLifeChecks";
        public static string Folder=>Path.Combine(Directory.GetParent(Application.dataPath).Parent.Parent.FullName,"output","CityLife");
        static CityLifePlaytest(){EditorApplication.playModeStateChanged+=s=>{if(s==PlayModeStateChange.EnteredPlayMode&&SessionState.GetBool(Pending,false)){SessionState.SetBool(Pending,false);new GameObject("City life validation").AddComponent<CityLifeCheckRunner>();}};}
        [MenuItem("Fast Food Prototype/City Life/Run City Life Checks")]
        public static void Run(){if(EditorApplication.isPlaying||SceneManager.GetActiveScene().name!="Restaurant_District1")throw new InvalidOperationException("Open District 1 outside Play");Directory.CreateDirectory(Folder);SessionState.SetBool(Pending,true);SessionState.SetBool("FastFood.SkipMenuOnce", true); EditorApplication.isPlaying=true;}
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]static void Before(){if(SessionState.GetBool(Pending,false))SceneManager.sceneLoaded+=Prepare;}
        static void Prepare(Scene s,LoadSceneMode m){SceneManager.sceneLoaded-=Prepare;var day=Object.FindFirstObjectByType<ShopDay>();day.saves.loadOnStart=false;day.saves.pathOverride=Path.Combine(Folder,"Fixture.json");day.day=1;day.minutes=600;day.gameMinutesPerSecond=0;}
    }
    public sealed class CityLifeCheckRunner:MonoBehaviour
    {
        ShopDay day;CityLifeController city;int failures;
        string Report=>Path.Combine(CityLifePlaytest.Folder,"Checks.txt");
        void Check(bool ok,string value){File.AppendAllText(Report,(ok?"PASS ":"FAIL ")+value+"\n");if(!ok)failures++;}
        IEnumerator Until(Func<bool> condition,float timeout,string text){float start=Time.time;while(!condition()&&Time.time-start<timeout)yield return null;Check(condition(),text);}
        void MovePlayer(Vector3 p){var player=day.burger.carry.GetComponent<FPSController>();var cc=player.GetComponent<CharacterController>();cc.enabled=false;player.transform.position=p;cc.enabled=true;}
        bool CanTarget(KitchenStation station)
        {
            var interaction=day.burger.carry.GetComponent<PlayerInteraction>();
            foreach(var direction in new[]{Vector3.right,Vector3.left,Vector3.forward,Vector3.back})
            {MovePlayer(station.transform.position+direction*1.3f);interaction.fpsCamera.transform.LookAt(station.transform.position+Vector3.up);Physics.SyncTransforms();interaction.RefreshTarget();if(interaction.Target==station)return true;}
            File.AppendAllText(Report,"TARGET DEBUG layer="+station.gameObject.layer+" position="+station.transform.position+" target="+(interaction.Target?interaction.Target.name:"none")+"\n");return false;
        }
        IEnumerator Start()
        {
            File.WriteAllText(Report,"City life, Citizen customers and Punk case checks\n");day=ShopDay.Current;while(!day.ready||!CityLifeController.Current||!CityLifeController.Current.Ready)yield return null;city=CityLifeController.Current;Time.timeScale=4;
            day.customers.enabled=false;foreach(var s in day.tasks.staff){s.CancelWork();s.enabled=false;}
            Check(day.saves.SavePath.StartsWith(CityLifePlaytest.Folder),"Checks use isolated save");
            Check(Enumerable.Range(1,14).Where(CityLifeController.IsVisitDay).SequenceEqual(new[]{2,4,6,9,11,13}),"Punk visits play days 2/4/6 and repeats every seven days");
            var rep=city.reputation;foreach(var spot in day.tasks.cleaning)spot.Clean();rep.Restore(null);for(int n=0;n<8;n++)rep.Review(10,150,1,true);float good=rep.ArrivalMultiplier;
            foreach(var spot in day.tasks.cleaning)spot.Mark(1);for(int n=0;n<10;n++)rep.Review(145,150,0,false);float bad=rep.ArrivalMultiplier;
            Check(good>bad*1.5f,"Fast service and clean shop attract more customers than late dirty service");
            Check(rep.unhappy>=10,"Unserved / impatient customer reviews reduce reputation");foreach(var spot in day.tasks.cleaning)spot.Clean();rep.Restore(null);
            CityDialogueUI.Current.Open(CityDialogueKind.Business);Check(CityDialogueUI.IsOpen&&ControlsMenu.BlocksGameplay,"Business overview opens and pauses gameplay");CityDialogueUI.Current.Close();
            var town=day.customers.town;Check(town.citizenVisualPrefabs.Length==14&&town.citizenVisualPrefabs.All(p=>!p.name.Contains("Cyberpunk")),"Punk is excluded from ordinary customers and street crowd");
            var citizens=town.GetComponentsInChildren<Animator>();var ids=citizens.Select(a=>a.GetInstanceID()).ToArray();day.shop.SetOpen(true);
            Check(town.SendCustomer(),"Recruit an existing NPC walking near the shop");
            yield return Until(()=>day.customers.ActiveCount>0,100,"Recruited pedestrian reaches the restaurant");
            var customer=day.customers.GetComponentInChildren<CustomerActor>();
            if(customer)
            {
                Check(ids.Contains(customer.animationDriver.animator.GetInstanceID()),"Customer keeps the same visual identity from the sidewalk");Check(customer.animationDriver.animator.GetComponent<CitizenAmbientAnimation>(),"Customer uses a new Citizen model");
                yield return Until(()=>customer.IsWaiting,40,"Citizen reaches the order counter");
                if(customer.IsWaiting)day.tasks.ReceiveOrder(customer);
                yield return Until(()=>customer.Phase==CustomerPhase.WaitingSeated||customer.Phase==CustomerPhase.WaitingAtCounter&&!customer.Seat,25,"Citizen uses the waiting / seating flow");
                if(customer.IsSeated)Capture(customer.gameObject,"Citizen_Seated");
                var hips=customer.animationDriver.animator.GetBoneTransform(HumanBodyBones.Hips);Check(Vector3.Distance(hips.position,customer.transform.position)<2,"Humanoid seat retargeting stays near the customer root (hip="+hips.position+", root="+customer.transform.position+")");
                int money=day.shop.Money,sales=day.sales;int price=customer.order.Price;
                if(customer.order.burger)day.burger.orderBurgers[customer.slot].SetActive(true);
                if(customer.order.fries)MealService.Current.PutSide(customer.slot,MealKind.Fries);
                if(customer.order.drink)MealService.Current.PutSide(customer.slot,MealKind.Drink);
                yield return Until(()=>day.sales>sales,50,"Citizen receives full order and actually pays");Check(day.shop.Money==money+price&&day.sales==sales+1,"Order payment is exactly once at the menu price");
                Check(rep.reviews==1,"Paid visit creates exactly one satisfaction review");
            }
            day.customers.EndService();day.shop.SetOpen(false);town.Clear();
            day.day=2;day.shop.SetOpen(true);city.BeginDay(2);
            yield return Until(()=>city.IsDisrupting,35,"Punk arrives inside the shop on day 2");
            Check(CanTarget(city.punk),"Player can target Punk with the real E interaction");city.punk.Interact();Check(NpcChatUI.IsOpen,"Nhấn E mở hội thoại AI của Punk");NpcChatUI.Current.Close();
            Check(!city.WitnessThreat()&&!city.data.arrested,"Không bắt được Punk khi chưa có cảnh sát chứng kiến");
            int beforeMoney=day.shop.Money;Check(city.AcceptProtection(),"Player can accept the protection offer");Check(day.shop.Money==beforeMoney-200&&city.data.lastPaidDay==2,"Protection offer charges exactly $200 today");
            city.AcceptProtection();Check(day.shop.Money==beforeMoney-200,"Repeated interaction cannot charge today's fee twice");yield return Until(()=>city.data.visit==PunkVisitState.Absent,30,"Paid Punk leaves peacefully");
            beforeMoney=day.shop.Money;day.day=3;city.BeginDay(3);city.BeginDay(3);Check(day.shop.Money==beforeMoney-200,"Protection charges once on the next day, including non-visit days");
            day.saves.Save("Protection save test");Check(day.saves.Load(),"Load protection and reputation save");yield return null;city=CityLifeController.Current;
            Check(city.data.protection&&city.data.lastPaidDay==3,"Protection agreement and paid-day ledger persist");
            city.RefuseProtection();day.day=4;day.shop.SetOpen(true);city.BeginDay(4);
            yield return Until(()=>city.IsDisrupting,35,"Punk returns on day 4 after protection is refused");
            city.enabled=false;city.crew.enabled=false;city.RefuseProtection(true);beforeMoney=day.shop.Money;int damage=city.data.vandalismCount;city.actions.Smash();yield return Until(()=>city.data.vandalismCount>damage,40,"Punk thực sự đi tới và phá đồ");Check(day.shop.Money==beforeMoney,"Phá đồ tạo hư hỏng, không tự trừ tiền");city.actions.Cancel();Capture(city.punk.gameObject,"Punk_Disruption");
            Check(city.ContactPolice(),"Player can contact police about the refused extortion");
            yield return Until(()=>day.police.State==PoliceState.Responding,90,"Police drive to the restaurant and come inside");
            city.punk.motor.Place(city.blockade.Gate+Vector3.back*1.1f);day.police.motor.Place(city.blockade.Gate+new Vector3(-1.5f,0,-1.3f));Physics.SyncTransforms();
            Check(CanTarget(day.police.officer.GetComponent<PoliceCaseInteraction>()),"Player can target arriving officer with the real E interaction");
            MovePlayer(city.punk.transform.position+Vector3.right*20);Check(!city.WitnessThreat()&&!city.data.arrested,"Cần có mặt khi cảnh sát chứng kiến");
            MovePlayer(day.police.officer.transform.position+Vector3.right);Check(city.data.policeReported&&!city.data.planned,"Đã trình báo, không cần lập kế hoạch");
            var officerPosition=day.police.officer.transform.position;day.police.officer.transform.position+=Vector3.right*100;Check(!city.WitnessThreat()&&!city.data.arrested,"Không bắt được khi cảnh sát ở ngoài tầm chứng kiến");day.police.motor.Place(officerPosition);
            var wall=GameObject.CreatePrimitive(PrimitiveType.Cube);wall.name="Sting test witness obstruction";wall.transform.position=(officerPosition+city.punk.transform.position)*.5f+Vector3.up*1.4f;wall.transform.localScale=new Vector3(.7f,2,.7f);Physics.SyncTransforms();Check(!city.WitnessThreat()&&!city.data.arrested,"Cannot obtain a witnessed threat through a solid wall");wall.SetActive(false);Destroy(wall);Physics.SyncTransforms();
            MovePlayer(city.punk.transform.position+Vector3.right);Capture(city.punk.gameObject,"Punk_Threat");
            Check(city.WitnessThreat(),"Cảnh sát chứng kiến lời uy hiếp, không cần lập kế hoạch");
            yield return Until(()=>city.data.visit==PunkVisitState.Arrested,50,"Police arrest and escort Punk out of the shop");
            Check(city.data.arrested&&!city.data.protection,"Arrest ends extortion and the protection agreement");beforeMoney=day.shop.Money;day.day=5;city.BeginDay(5);Check(day.shop.Money==beforeMoney,"No daily protection fee is charged after arrest");
            day.saves.Save("Arrest outcome test");day.saves.Load();Check(city.data.arrested&&city.data.policeReported,"Kết quả bắt giữ và trình báo được lưu");
            day.day=6;city.StartVisit();Check(!city.punk.gameObject.activeSelf,"Arrested Punk cannot respawn on a future scheduled day");
            var savedCase=city.Capture();int savedMoney=day.shop.Money;city.Restore(new CityLifeSave{punk=new ProtectionCaseSave{protection=true,lastPaidDay=1,lastAttemptDay=1}});day.day=2;day.shop.RestoreMoney(100);city.BeginDay(2);
            Check(!city.data.protection&&day.shop.Money==100,"Insufficient daily funds stop protection without a partial or duplicate charge");city.Restore(savedCase);day.shop.RestoreMoney(savedMoney);
            Time.timeScale=1;File.AppendAllText(Report,failures==0?"DONE: PASS\n":"DONE: "+failures+" FAILURES\n");EditorApplication.isPlaying=false;
        }
        void Capture(GameObject actor,string name)
        {
            var renderers=actor.GetComponentsInChildren<Renderer>();var layers=renderers.Select(r=>r.gameObject.layer).ToArray();foreach(var renderer in renderers)renderer.gameObject.layer=31;
            var go=new GameObject("City life inspection camera");var camera=go.AddComponent<Camera>();var rt=RenderTexture.GetTemporary(800,800,24);var previous=RenderTexture.active;var image=new Texture2D(800,800,TextureFormat.RGB24,false);
            try{camera.cullingMask=1<<31;camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new Color(.08f,.1f,.13f);camera.nearClipPlane=.05f;camera.fieldOfView=45;var center=actor.transform.position+Vector3.up;go.transform.position=center+actor.transform.forward*3+actor.transform.right*1.3f+Vector3.up*.15f;go.transform.LookAt(center);camera.targetTexture=rt;camera.Render();RenderTexture.active=rt;image.ReadPixels(new Rect(0,0,800,800),0,0);image.Apply();File.WriteAllBytes(Path.Combine(CityLifePlaytest.Folder,name+".png"),image.EncodeToPNG());}
            finally{for(int i=0;i<renderers.Length;i++)if(renderers[i])renderers[i].gameObject.layer=layers[i];RenderTexture.active=previous;camera.targetTexture=null;RenderTexture.ReleaseTemporary(rt);Destroy(image);Destroy(go);}
        }
    }
}
