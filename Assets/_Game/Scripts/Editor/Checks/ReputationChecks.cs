#if UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object=UnityEngine.Object;

namespace FastFoodPrototype.Editor
{
    [InitializeOnLoad]
    public static class ReputationChecks
    {
        const string Pending="FastFood.ReputationChecks";
        public static string Folder=>Path.Combine(Directory.GetParent(Application.dataPath).Parent.Parent.FullName,"output","Reputation");
        public static string Report=>Path.Combine(Folder,"Checks.txt");
        static int failures;static double next;
        static ReputationChecks()
        {
            EditorApplication.update+=()=>
            {
                if(EditorApplication.isCompiling||EditorApplication.isUpdating||EditorApplication.isPlayingOrWillChangePlaymode||EditorApplication.timeSinceStartup<next)return;
                next=EditorApplication.timeSinceStartup+1;
                var request=Path.Combine(Folder,"Validate.request");if(!File.Exists(request)||SceneManager.GetActiveScene().name!="Restaurant_District1")return;File.Delete(request);Run();
            };
            EditorApplication.playModeStateChanged+=s=>{if(s==PlayModeStateChange.EnteredPlayMode&&SessionState.GetBool(Pending,false)){SessionState.SetBool(Pending,false);new GameObject("Reputation validation").AddComponent<ReputationCheckRunner>();}};
        }
        public static void Check(bool ok,string text){File.AppendAllText(Report,(ok?"PASS ":"FAIL ")+text+"\n");if(!ok)failures++;}
        static void Near(float value,float expected,string text)=>Check(Mathf.Abs(value-expected)<.0001f,text+" ("+value+")");
        [MenuItem("Fast Food Prototype/Checks/Customer Reputation")]
        public static void Run()
        {
            if(EditorApplication.isPlaying||SceneManager.GetActiveScene().name!="Restaurant_District1")throw new InvalidOperationException("Open District 1 outside Play");
            Directory.CreateDirectory(Folder);File.WriteAllText(Report,"Waiting-time reviews, overall reputation, arrivals and HUD\n");failures=0;
            Near(CustomerReputation.RatingForWait(0,90),1,"Immediate meal gets 100%");
            Near(CustomerReputation.RatingForWait(30,90),1,"One-third deadline gets 100%");
            Near(CustomerReputation.RatingForWait(45,90),.75f,"Half deadline gets 75%");
            Near(CustomerReputation.RatingForWait(60,90),.5f,"Two-thirds deadline gets 50%");
            Near(CustomerReputation.RatingForWait(75,90),.25f,"Last third falls toward 0%");
            Near(CustomerReputation.RatingForWait(90,90),0,"Full deadline gets 0%");
            Near(CustomerReputation.RatingForWait(0,90,false),0,"Unserved customer always gets 0%");
            float last=1;for(int i=0;i<=90;i++){float rating=CustomerReputation.RatingForWait(i,90);if(rating>last+.00001f){Check(false,"Ratings must never increase with wait");break;}last=rating;}Check(last==0,"Ratings decrease monotonically to zero");
            var go=new GameObject("Temporary reputation arithmetic");
            try
            {
                var rep=go.AddComponent<CustomerReputation>();rep.Restore(null);
                rep.Review(10,90,0,true);Near(rep.satisfaction,1,"Fast service gets 100% independent of cleanliness");
                rep.Review(60,90,1,true);Near(rep.satisfaction,.75f,"Two reviews average to 75%");
                rep.Review(90,90,1,false);Near(rep.satisfaction,.5f,"A lost customer lowers overall average to 50%");
                Check(rep.reviews==3&&rep.happy==1&&rep.unhappy==2,"All reviews counted exactly once in totals");
                var saved=JsonUtility.FromJson<ReputationSave>(JsonUtility.ToJson(rep.Capture()));rep.Restore(saved);rep.Review(10,90,1,true);
                Near(rep.satisfaction,.625f,"Save/load retains total so next rating has equal weight");
                rep.Restore(new ReputationSave{satisfaction=.8f,reviews=10,happy=8,unhappy=2});Near(rep.satisfaction,.8f,"Legacy save keeps its historical reputation");
                rep.Review(90,90,1,false);Near(rep.satisfaction,8f/11,"Legacy migration gives new review one-customer weight");
                rep.Restore(null);Check(rep.reviews==0,"New game has no invented reviews");
                rep.Review(10,90,1,true);float fast=rep.ArrivalMultiplier;rep.Review(90,90,1,false);Check(fast>rep.ArrivalMultiplier,"Lower reputation reduces arrivals at equal cleanliness");
                float low=rep.ArrivalMultiplier;for(int i=0;i<20;i++)rep.Review(10,90,1,true);Check(rep.ArrivalMultiplier>low,"Good reviews recover reputation and customer frequency");
            }
            finally{Object.DestroyImmediate(go);}
            SessionState.SetBool(Pending,true);SessionState.SetBool("FastFood.SkipMenuOnce",true);EditorApplication.isPlaying=true;
        }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Before(){if(SessionState.GetBool(Pending,false))SceneManager.sceneLoaded+=Prepare;}
        static void Prepare(Scene scene,LoadSceneMode mode)
        {
            SceneManager.sceneLoaded-=Prepare;var day=Object.FindFirstObjectByType<ShopDay>();
            day.saves.loadOnStart=false;day.saves.pathOverride=Path.Combine(Folder,"Fixture.json");day.day=1;day.minutes=600;day.gameMinutesPerSecond=0;
        }
        public static void Finish(){File.AppendAllText(Report,failures==0?"DONE: PASS\n":"DONE: "+failures+" FAILURES\n");EditorApplication.isPlaying=false;}
    }

    public sealed class ReputationCheckRunner:MonoBehaviour
    {
        IEnumerator Until(Func<bool> condition,float timeout,string text)
        {float started=Time.realtimeSinceStartup;while(!condition()&&Time.realtimeSinceStartup-started<timeout)yield return null;ReputationChecks.Check(condition(),text);}
        IEnumerator Start()
        {
            yield return Until(()=>ShopDay.Current&&ShopDay.Current.ready&&CityLifeController.Current&&CityLifeController.Current.Ready,30,"District 1 ready");
            var day=ShopDay.Current;if(!day||!day.ready){ReputationChecks.Finish();yield break;}
            day.customers.enabled=false;foreach(var staff in day.tasks.staff){staff.CancelWork();staff.enabled=false;}
            var rep=day.GetComponent<CustomerReputation>();rep.Restore(null);rep.Review(10,90,1,true);rep.Review(60,90,1,true);
            yield return null;
            var ui=day.GetComponent<ReputationHUD>();ReputationChecks.Check(ui&&Mathf.Abs(ui.DisplayedValue-.75f)<.0001f&&ui.DisplayedTitle.Contains("75%"),"HUD shows overall 75% without opening settings");
            ReputationChecks.Check(day.saves.SavePath.StartsWith(ReputationChecks.Folder),"Play checks use isolated save");
            File.WriteAllText(Path.Combine(ReputationChecks.Folder,"ReadyForScreenshot.txt"),"Reputation HUD 75%");
            yield return new WaitForSecondsRealtime(8);
            day.shop.SetOpen(true);var customer=day.customers.Spawn();
            ReputationChecks.Check(customer,"Can create real customer");
            if(customer)
            {
                yield return Until(()=>customer&&customer.TimerRunning,60,"Real customer's wait timer starts");
                if(customer)
                {
                    int reviews=rep.reviews;customer.Expire();customer.Expire();customer.RecordUnservedReview();
                    ReputationChecks.Check(rep.reviews==reviews+1,"Timeout and repeated cleanup create exactly one review");
                    ReputationChecks.Check(Mathf.Abs(rep.satisfaction-.5f)<.0001f&&customer.ReviewText.Contains("0%"),"Actual timeout records slow service and lowers overall to 50%");
                }
            }
            day.customers.ClearForLoad();day.shop.SetOpen(false);
            var saved=rep.Capture();day.saves.Save("Reputation validation");rep.Restore(null);
            ReputationChecks.Check(day.saves.Load(),"Restaurant save reload succeeds");
            ReputationChecks.Check(rep.reviews==saved.reviews&&Mathf.Abs(rep.satisfaction-saved.satisfaction)<.0001f,"Overall reputation survives real restaurant save/load");
            ReputationChecks.Finish();
        }
    }
}
#endif
