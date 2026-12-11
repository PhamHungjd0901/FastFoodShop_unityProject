#if UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace FastFoodPrototype.Editor
{
    [InitializeOnLoad]
    public static class HanIntroChecks
    {
        const string Pending="FastFood.HanIntroChecks";
        public static string Folder=>Path.Combine(Directory.GetParent(Application.dataPath).Parent.Parent.FullName,"output","HanIntro");
        public static string Report=>Path.Combine(Folder,"Checks.txt");
        static double next;
        static HanIntroChecks()
        {
            EditorApplication.update+=()=>
            {
                if(EditorApplication.isPlayingOrWillChangePlaymode||EditorApplication.isCompiling||EditorApplication.isUpdating||EditorApplication.timeSinceStartup<next)return;
                next=EditorApplication.timeSinceStartup+1;
                string request=Path.Combine(Folder,"Validate.request");
                if(!File.Exists(request)||SceneManager.GetActiveScene().name!="Restaurant_District1")return;
                File.Delete(request);Run();
            };
            EditorApplication.playModeStateChanged+=s=>{if(s==PlayModeStateChange.EnteredPlayMode&&SessionState.GetBool(Pending,false)){SessionState.SetBool(Pending,false);new GameObject("Hân intro validation").AddComponent<HanIntroCheckRunner>();}};
        }
        [MenuItem("Fast Food Prototype/Checks/Han Intro and Story Targets")]
        public static void Run()
        {
            Directory.CreateDirectory(Folder);File.WriteAllText(Report,"Han cinematic, daily targets and debt save checks\n");
            SessionState.SetBool("FastFood.HanIntroChecks.Background",Application.runInBackground);Application.runInBackground=true;
            SessionState.SetBool(Pending,true);SessionState.SetBool("FastFood.SkipMenuOnce",true);EditorApplication.isPlaying=true;
        }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Before(){if(SessionState.GetBool(Pending,false))SceneManager.sceneLoaded+=Prepare;}
        static void Prepare(Scene scene,LoadSceneMode mode)
        {
            SceneManager.sceneLoaded-=Prepare;var day=UnityEngine.Object.FindFirstObjectByType<ShopDay>();
            day.saves.loadOnStart=false;day.saves.pathOverride=Path.Combine(Folder,"Fixture.json");day.day=1;day.minutes=600;day.gameMinutesPerSecond=0;
        }
    }

    public sealed class HanIntroCheckRunner:MonoBehaviour
    {
        int failures;
        void Check(bool condition,string text){File.AppendAllText(HanIntroChecks.Report,(condition?"PASS ":"FAIL ")+text+"\n");if(!condition)failures++;}
        IEnumerator Start()
        {
            float began=Time.realtimeSinceStartup;
            while((!ShopDay.Current||!ShopDay.Current.ready)&&Time.realtimeSinceStartup-began<40)yield return null;
            var day=ShopDay.Current;if(!day||!day.ready){Check(false,"District ready");Finish();yield break;}
            day.customers.enabled=false;foreach(var staff in day.tasks.staff){staff.CancelWork();staff.enabled=false;}
            day.shop.SetOpen(false);day.customers.ClearForLoad();
            var rules=day.GetComponent<GameOutcome>();var menu=day.GetComponent<GameMenuUI>();
            Check(day.saves.SavePath.StartsWith(HanIntroChecks.Folder),"Uses isolated save");
            Check(GameBindings.Names.Keys.All(GameBindings.Defaults().ContainsKey),"Every configurable action has a default on subsequent launches");
            GameBindings.Reload();GameBindings.Reload();
            Check(GameBindings.Snapshot().ContainsKey(GameAction.PickupNearby),"Nearby pickup binding survives repeated settings reloads");
            Check(rules.RemainingDebt==100000,"New campaign starts with $100,000 debt");
            Check(Resources.Load<HanStorySettings>("HanStorySettings"),"Story values load from editable settings asset");
            Check(Enumerable.Range(1,5).Select(rules.DailyTargetFor).SequenceEqual(new[]{500,10000,30000,50000,60000}),"Five days have the intended profit, cash and revenue targets");
            int number=day.day;
            Check(!day.Sleep()&&day.day==number,"Cannot finish a day early before reaching profit target");
            day.revenue=640+day.tasks.TotalDailyWages;day.ingredientCost=100;day.shop.RestoreMoney(3140); // cộng lương nhân viên trả cuối ngày: lãi ròng vẫn đúng $500
            Check(rules.DailyTargetMet,"Profit goal reserves end-of-day operating costs");
            Check(!day.Sleep(),"A met goal still requires waiting until night");
            day.Advance(1800);
            Check(day.day==1&&day.Hour==23,"Clock alone cannot end the day");
            Check(day.Sleep(),"Sleeping at night with a completed target advances the day");
            Check(day.day==2&&rules.DailyTarget==10000,"Finishing day advances to the balance target");
            Check(rules.RemainingDebt==100000&&rules.TotalRepaid==0&&rules.LastRepayment==0,"Early profits remain available as working capital");
            Check(rules.Outcome==OutcomeState.None&&rules.DebtStrikes==0,"Story principal is separate from overdue operating bills");
            int money=day.shop.Money;
            day.day=1;rules.Evaluate();day.day=2;
            Check(day.shop.Money==money&&rules.RemainingDebt==100000,"Same day cannot settle twice");
            rules.Restore(null);Check(day.saves.Load(),"Can load real restaurant save");
            Check(rules.RemainingDebt==100000&&rules.TotalRepaid==0&&day.day==2&&day.saves.HasDaySave(2),"Debt and a separate day 2 checkpoint restore correctly");
            var saved=rules.Capture();rules.Restore(new OutcomeSave());Check(rules.RemainingDebt==100000,"Legacy save loads with a valid story principal");rules.Restore(saved);
            day.day=5;
            day.revenue=59999;day.shop.RestoreMoney(100000+day.fixedDailyCost+day.tasks.TotalDailyWages);
            Check(!rules.DailyTargetMet&&rules.CanSettleDebt,"Day 5 requires new sales even when the debt is affordable");
            day.revenue=60000;day.shop.RestoreMoney(99999+day.fixedDailyCost+day.tasks.TotalDailyWages);
            Check(rules.DailyTargetMet&&!rules.CanSettleDebt,"Day 5 sales do not replace the cash requirement");
            day.shop.RestoreMoney(100000);rules.Evaluate();
            Check(rules.RemainingDebt==0&&rules.Outcome==OutcomeState.Won&&day.shop.Money==0,"Day 5 settles the debt after meeting revenue and cash targets");
            day.saves.Load();
            var original=day.burger.carry.transform.position;money=day.shop.Money;
            var source=day.burger.carry.GetComponent<IUHThirdPerson>().visual;
            var enabledRenderers=source.GetComponentsInChildren<Renderer>(true).Where(r=>r.enabled).ToArray();
            menu.StartStoryIntro(true);var intro=day.GetComponent<HanStoryIntro>();
            Check(intro&&intro.Playing&&intro.HasAnimatedActor&&intro.CinematicCamera,"Preview builds camera and disposable Han actor");
            if(!intro||!intro.Playing){Finish();yield break;}
            intro.Paused=true;intro.Seek(1.5f);
            Check(Time.timeScale==0&&ControlsMenu.BlocksGameplay,"Intro pauses shop simulation and gameplay input");
            Check(intro.Subtitle.Contains("khoản nợ"),"Opening subtitles tell Han's debt story");
            ScreenCapture.CaptureScreenshot(Path.Combine(HanIntroChecks.Folder,"01_Debt.png"));yield return new WaitForSecondsRealtime(.5f);
            intro.Seek(19);yield return new WaitForSecondsRealtime(.5f);
            Check(intro.Shot==2&&intro.HasCookingProps,"Kitchen montage uses existing cooking animation and utensils");
            ScreenCapture.CaptureScreenshot(Path.Combine(HanIntroChecks.Folder,"02_Kitchen.png"));yield return new WaitForSecondsRealtime(.5f);
            intro.Seek(33);yield return new WaitForSecondsRealtime(.5f);
            ScreenCapture.CaptureScreenshot(Path.Combine(HanIntroChecks.Folder,"03_Serving.png"));yield return new WaitForSecondsRealtime(.5f);
            intro.Seek(46);yield return new WaitForSecondsRealtime(.5f);
            ScreenCapture.CaptureScreenshot(Path.Combine(HanIntroChecks.Folder,"05_Punk.png"));yield return new WaitForSecondsRealtime(.5f);
            intro.Seek(55);yield return new WaitForSecondsRealtime(.5f);
            ScreenCapture.CaptureScreenshot(Path.Combine(HanIntroChecks.Folder,"04_Title.png"));yield return new WaitForSecondsRealtime(.5f);
            intro.Skip();yield return null;
            Check(GameMenuUI.IsOpen&&!day.GetComponent<HanStoryIntro>(),"Skipping preview returns to main menu");
            var selected=UnityEngine.EventSystems.EventSystem.current?UnityEngine.EventSystems.EventSystem.current.currentSelectedGameObject:null;
            Check(selected&&(selected.name=="Tiếp tục"||selected.name=="Chơi mới"),"Merged menu retains keyboard/gamepad selection");
            Check(menu.GetComponentsInChildren<UnityEngine.UI.Button>(true).Any(b=>b.name=="Giới thiệu · Câu chuyện của Hân"),"Merged menu retains Han story preview button");
            Check(menu.GetComponentsInChildren<UnityEngine.UI.Button>(true).Any(b=>b.name=="Chọn màn chơi"),"Main menu exposes the five stages");
            Check(day.shop.Money==money&&day.burger.carry.transform.position==original,"Preview does not change player position or cash");
            Check(enabledRenderers.All(r=>r.enabled),"Preview restores original character renderers");
            menu.StartStoryIntro(false);intro=day.GetComponent<HanStoryIntro>();intro.Skip();yield return null;
            Check(!GameMenuUI.IsOpen&&Time.timeScale>0&&day.burger.carry.GetComponent<FPSController>().CanControl,"Skipping campaign intro restores gameplay and camera control");
            menu.StartStoryIntro(false);intro=day.GetComponent<HanStoryIntro>();intro.Seek(59.95f);
            began=Time.realtimeSinceStartup;while(intro&&intro.Playing&&Time.realtimeSinceStartup-began<4)yield return null;
            Check(!day.GetComponent<HanStoryIntro>()&&!GameMenuUI.IsOpen,"Natural ending also returns to gameplay");
            Check(!GameObject.Find("INTRO / Temporary actors and camera"),"Temporary cameras, actors, props and music are cleaned up");
            if(failures==0)
            {
                // Exercise the real New Game scene reload, using only the isolated fixture.
                SceneManager.sceneLoaded+=AfterNewGame;
                typeof(GameMenuUI).GetMethod("StartNew",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).Invoke(menu,null);
                yield break;
            }
            Finish();
        }
        static void AfterNewGame(Scene scene,LoadSceneMode mode)
        {
            SceneManager.sceneLoaded-=AfterNewGame;
            new GameObject("New campaign intro validation").AddComponent<HanNewCampaignCheckRunner>();
        }
        void Finish(){File.AppendAllText(HanIntroChecks.Report,failures==0?"DONE: PASS\n":"DONE: "+failures+" FAILURES\n");Application.runInBackground=SessionState.GetBool("FastFood.HanIntroChecks.Background",false);EditorApplication.isPlaying=false;}
    }

    public sealed class HanNewCampaignCheckRunner:MonoBehaviour
    {
        int failures;
        void Check(bool value,string text){File.AppendAllText(HanIntroChecks.Report,(value?"PASS ":"FAIL ")+text+"\n");if(!value)failures++;}
        IEnumerator Start()
        {
            float began=Time.realtimeSinceStartup;
            HanStoryIntro intro=null;
            while(Time.realtimeSinceStartup-began<35)
            {intro=ShopDay.Current?ShopDay.Current.GetComponent<HanStoryIntro>():null;if(intro&&intro.Playing&&intro.CinematicCamera)break;yield return null;}
            var day=ShopDay.Current;
            Check(intro&&intro.Playing&&intro.CinematicCamera,"New Game really reloads District 1 and automatically starts cinematic");
            if(intro&&intro.Playing)
            {
                Check(day.day==1&&day.GetComponent<GameOutcome>().RemainingDebt==100000,"New Game resets day and story principal");
                Check(day.saves.SavePath==Path.Combine(HanIntroChecks.Folder,"Fixture.json"),"New Game keeps isolated save path across reload");
                intro.Paused=true;intro.Seek(1.5f);yield return new WaitForSecondsRealtime(.5f);
                ScreenCapture.CaptureScreenshot(Path.Combine(HanIntroChecks.Folder,"06_NewCampaign.png"));
                File.WriteAllText(Path.Combine(HanIntroChecks.Folder,"ReadyForNativeSkip.txt"),"Click Bỏ qua in Unity Game view");
                began=Time.realtimeSinceStartup;
                while(intro&&intro.Playing&&Time.realtimeSinceStartup-began<300)yield return null;
                Check(!intro||!intro.Playing,"Actual mouse click on Bỏ qua skips new-game cinematic");
                if(intro&&intro.Playing)intro.Skip();
                yield return null;
                Check(!GameMenuUI.IsOpen&&Time.timeScale>0&&day.burger.carry.GetComponent<FPSController>().CanControl,"Native skip restores gameplay control on day 1");
            }
            File.AppendAllText(HanIntroChecks.Report,failures==0?"DONE: PASS\n":"DONE: "+failures+" FAILURES\n");Application.runInBackground=SessionState.GetBool("FastFood.HanIntroChecks.Background",false);EditorApplication.isPlaying=false;
        }
    }
}
#endif
