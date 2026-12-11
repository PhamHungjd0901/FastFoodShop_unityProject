#if UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object=UnityEngine.Object;

namespace FastFoodPrototype.Editor
{
    [InitializeOnLoad]
    public static class PunkDayTwoPreviewChecks
    {
        const string Pending="FastFood.PunkDayTwoPreviewChecks";
        public static string Folder=>Path.Combine(Directory.GetParent(Application.dataPath).Parent.Parent.FullName,"output","PunkDay2Preview");
        static double nextPoll;
        static PunkDayTwoPreviewChecks()
        {
            EditorApplication.update+=()=>
            {
                if(EditorApplication.timeSinceStartup<nextPoll||EditorApplication.isCompiling||EditorApplication.isUpdating)return;
                nextPoll=EditorApplication.timeSinceStartup+1;
                var request=Path.Combine(Folder,"Validate.request");if(!File.Exists(request))return;
                if(EditorApplication.isPlaying){EditorApplication.isPlaying=false;return;}
                if(EditorApplication.isPlayingOrWillChangePlaymode)return;
                File.Delete(request);Run();
            };
            EditorApplication.playModeStateChanged+=state=>
            {if(state==PlayModeStateChange.EnteredPlayMode&&SessionState.GetBool(Pending,false)){SessionState.SetBool(Pending,false);new GameObject("Punk day 2 preview checks").AddComponent<PunkDayTwoPreviewRunner>();}};
        }
        [MenuItem("Fast Food Prototype/City Life/Run Day 2 Preview Checks")]
        public static void Run()
        {
            if(EditorApplication.isPlaying||SceneManager.GetActiveScene().name!="Restaurant_District1")throw new InvalidOperationException("Open District 1 outside Play");
            if(!EditorSceneManager.SaveOpenScenes())throw new InvalidOperationException("Save scene before checks");
            Directory.CreateDirectory(Folder);SessionState.SetBool(Pending,true);EditorApplication.ExecuteMenuItem("Window/General/Game");EditorApplication.isPlaying=true;
        }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Before(){if(SessionState.GetBool(Pending,false))SceneManager.sceneLoaded+=Prepare;}
        static void Prepare(Scene scene,LoadSceneMode mode)
        {SceneManager.sceneLoaded-=Prepare;var day=Object.FindFirstObjectByType<ShopDay>();day.saves.loadOnStart=false;day.saves.pathOverride=Path.Combine(Folder,"Baseline.json");day.gameMinutesPerSecond=0;day.minutes=600;day.day=1;}
    }
    public sealed class PunkDayTwoPreviewRunner:MonoBehaviour
    {
        ShopDay day;CityLifeController city;PunkDayTwoPreview preview;int failures;
        string Report=>Path.Combine(PunkDayTwoPreviewChecks.Folder,"Checks.txt");
        void Check(bool ok,string message){File.AppendAllText(Report,(ok?"PASS ":"FAIL ")+message+"\n");if(!ok)failures++;}
        IEnumerator Until(Func<bool> condition,float seconds,string message)
        {float began=Time.realtimeSinceStartup;while(!condition()&&Time.realtimeSinceStartup-began<seconds)yield return null;Check(condition(),message);}
        IEnumerator Frame(){yield return null;yield return null;yield return null;}
        IEnumerator Start()
        {
            File.WriteAllText(Report,"Punk day 2 preview integration checks\n");day=ShopDay.Current;
            yield return Until(()=>day&&day.ready&&day.GetComponent<CityLifeController>().Ready,20,"District 1 is ready for the preview");
            city=day.GetComponent<CityLifeController>();preview=day.GetComponent<PunkDayTwoPreview>();
            try
            {
                day.customers.enabled=false;foreach(var staff in day.tasks.staff){staff.CancelWork();staff.enabled=false;}
                Check(preview&&preview.CanShowButton&&preview.ButtonLabel.Contains("Tới ngày 2"),"Debug button is installed automatically in the editor");
                Check(day.day==1&&!day.shop.IsOpen&&!city.punk.gameObject.activeSelf,"Fixture starts on day 1 without an active Punk");
                day.saves.Save("Preview baseline");string baseline=day.saves.SavePath,baselineText=File.ReadAllText(baseline);
                int money=day.shop.Money;float ingredientCost=day.ingredientCost;int expenses=day.fixedExpenses;
                ControlsMenu.Current.Open();Check(!preview.CanShowButton&&!preview.TryPreviewDayTwo(),"Settings hide and block the preview without changing state");
                Check(day.day==1&&day.saves.SavePath==baseline,"Blocked preview does not change clock or save destination");ControlsMenu.Current.Close();yield return Frame();
                var player=day.burger.carry.GetComponent<FPSController>();player.UnlockCursor();
                var nativeRequest=Path.Combine(PunkDayTwoPreviewChecks.Folder,"NativeClick.request");
                bool nativeClick=File.Exists(nativeRequest);
                if(nativeClick)
                {
                    File.Delete(nativeRequest);
                    File.WriteAllText(Path.Combine(PunkDayTwoPreviewChecks.Folder,"AwaitingClick.txt"),"READY_FOR_NATIVE_CLICK");
                    yield return Until(()=>preview.PreviewActive,90,"Actual OS mouse click activates the on-screen preview button");
                    Check(Cursor.lockState==CursorLockMode.None,"Clicking preview keeps the cursor unlocked instead of rotating the camera");
                    File.Delete(Path.Combine(PunkDayTwoPreviewChecks.Folder,"AwaitingClick.txt"));
                }
                Check(preview.PreviewActive||preview.TryPreviewDayTwo(),"Preview action starts from an ordinary closed day-1 shop");
                Check(day.day==2&&Math.Abs(day.minutes-600)<.01&&day.shop.IsOpen,"Preview goes to day 2 at 10:00 and opens the shop");
                Check(preview.PreviewActive&&preview.OriginalSavePath==baseline&&day.saves.SavePath==preview.PreviewSavePath&&preview.PreviewSavePath!=baseline,"Preview switches to a separate test save before changing progress");
                Check(day.shop.Money==money&&day.ingredientCost==ingredientCost&&day.fixedExpenses==expenses,"Jump does not charge daily costs or consume ingredients");
                Check(preview.ButtonLabel.Contains("Lại ngày 2"),"Button offers replay after the first use");
                Check(city.data.lastVisitDay==2&&city.data.visit!=PunkVisitState.Absent,"Normal Punk arrival starts immediately");
                Time.timeScale=3;
                yield return Until(()=>city.IsDisrupting,35,"Punk walks into the shop and enters the threatening state");
                Check(city.punk.gameObject.activeInHierarchy&&city.punk.motor.Arrived,"Punk actor reaches his shop position through navigation");
                Check(File.ReadAllText(baseline)==baselineText,"Preview has not overwritten the original session save");
                ScreenCapture.CaptureScreenshot(Path.Combine(PunkDayTwoPreviewChecks.Folder,"PreviewButton.png"));
                int before=city.data.vandalismCount,beforeMoney=day.shop.Money;
                yield return Until(()=>city.data.vandalismCount>before,12,"Punk actually starts vandalizing after arriving");
                Check(day.shop.Money<beforeMoney&&day.tasks.cleaning.Any(spot=>spot&&spot.IsDirty),"Vandalism causes the normal money loss and dirt");
                Check(day.saves.Save("Preview vandalism")&&File.ReadAllText(baseline)==baselineText,"Saving after vandalism still writes only the preview slot");
                var saved=JsonUtility.FromJson<DaySaveData>(File.ReadAllText(preview.PreviewSavePath));
                Check(saved.day==2&&saved.cityLife.punk.vandalismCount>before,"Preview save records day-2 event progress");
                city.data.arrested=true;city.data.protection=true;city.data.planned=true;city.data.refused=true;city.data.lastPaidDay=2;
                day.day=8;day.minutes=1100;money=day.shop.Money;string previewPath=preview.PreviewSavePath;
                Check(preview.TryPreviewDayTwo(),"Preview can replay after an arrest, agreement or later calendar day");
                Check(day.day==2&&!city.data.arrested&&!city.data.protection&&!city.data.planned&&!city.data.refused,"Replay resets only the Punk case to its first encounter");
                Check(day.shop.Money==money&&preview.PreviewSavePath==previewPath,"Replay neither charges protection nor creates another save slot");
                Check(Object.FindObjectsByType<PunkActor>(FindObjectsInactive.Include,FindObjectsSortMode.None).Length==1,"Replaying reuses the existing Punk instead of duplicating the NPC");
                yield return Until(()=>city.IsDisrupting,35,"Replayed Punk arrives and can cause trouble again");
                day.shop.SetOpen(false);
                day.customers.ClearForLoad();
                day.shop.RestoreMoney(10000 + day.fixedDailyCost + day.tasks.TotalDailyWages + day.unpaid);
                day.minutes = 22 * 60;
                yield return null;
                Check(day.Sleep(),"Sleeping after closing advances the preview night");
                Check(day.day==3&&day.saves.SavePath==previewPath&&File.ReadAllText(baseline)==baselineText,"Normal next-day autosave stays isolated during the preview");
                Check(JsonUtility.FromJson<DaySaveData>(File.ReadAllText(previewPath)).day==3,"Next-day autosave remains functional in the test session");
                Time.timeScale=1;
                File.AppendAllText(Report,failures==0?"DONE: PASS\n":"DONE: "+failures+" FAILURES\n");
            }
            finally{Time.timeScale=1;EditorApplication.isPlaying=false;}
        }
    }
}
#endif
