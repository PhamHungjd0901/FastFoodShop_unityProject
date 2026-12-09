#if UNITY_EDITOR
using System;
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
    public static class TennisRemovalChecks
    {
        const string Pending="FastFood.TennisRemovalChecks";
        public static string Folder=>Path.Combine(Directory.GetParent(Application.dataPath).Parent.Parent.FullName,"output","TennisRemoval");
        public static string Report=>Path.Combine(Folder,"Checks.txt");
        static int failures;
        static double nextPoll;
        static TennisRemovalChecks()
        {
            EditorApplication.update+=()=>
            {
                if(EditorApplication.timeSinceStartup<nextPoll||EditorApplication.isCompiling||EditorApplication.isUpdating)return;
                nextPoll=EditorApplication.timeSinceStartup+1;
                var request=Path.Combine(Folder,"Validate.request");if(!File.Exists(request)||EditorApplication.isPlayingOrWillChangePlaymode)return;
                File.Delete(request);Run();
            };
            EditorApplication.playModeStateChanged+=state=>
            {
                if(state==PlayModeStateChange.EnteredPlayMode&&SessionState.GetBool(Pending,false))
                {SessionState.SetBool(Pending,false);new GameObject("Tennis removal smoke checks").AddComponent<TennisRemovalSmoke>();}
            };
        }
        public static void Check(bool ok,string text)
        {File.AppendAllText(Report,(ok?"PASS ":"FAIL ")+text+"\n");if(!ok)failures++;}
        [MenuItem("Fast Food Prototype/Checks/Verify Tennis Removal")]
        public static void Run()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Stop Play before validation");
            var scene=SceneManager.GetActiveScene();if(scene.name!="Restaurant_District1")throw new InvalidOperationException("Open District 1 first");
            // Reload disk changes only for this explicit cleanup verification request.
            EditorSceneManager.OpenScene(scene.path,OpenSceneMode.Single);
            Directory.CreateDirectory(Folder);File.WriteAllText(Report,"Tennis removal: retained court, controls and scene integrity\n");failures=0;
            Verify(false);SessionState.SetBool(Pending,true);EditorApplication.isPlaying=true;
        }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Before(){if(SessionState.GetBool(Pending,false))SceneManager.sceneLoaded+=Prepare;}
        static void Prepare(Scene scene,LoadSceneMode mode)
        {SceneManager.sceneLoaded-=Prepare;var day=Object.FindFirstObjectByType<ShopDay>();day.saves.loadOnStart=false;day.saves.pathOverride=Path.Combine(Folder,"Fixture.json");day.gameMinutesPerSecond=0;day.minutes=600;}
        public static void Verify(bool runtime)
        {
            var scene=SceneManager.GetActiveScene();var all=scene.GetRootGameObjects().SelectMany(go=>go.GetComponentsInChildren<Transform>(true)).ToArray();
            string context=runtime?"Runtime: ":"Editor: ";
            Check(!all.Any(t=>t.name=="TENNIS / Animation practice"||t.name=="Tennis player / Right-handed"||t.name=="RacketSocket_RightHand"),context+"Practice root, avatar and racket socket removed");
            var court=all.FirstOrDefault(t=>t.name=="Sân tennis");Check(court,context+"Decorative tennis court remains");
            Check(court&&court.GetComponentsInChildren<Renderer>(true).Length>0,context+"Court renderers remain");
            Check(court&&court.GetComponentsInChildren<Collider>(true).Length>0,context+"Court collision remains");
            Check(court&&court.GetComponentsInChildren<KitchenStation>(true).Length==0,context+"Tennis court is scenery without interactive gameplay");
            Check(all.Sum(t=>GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject))==0,context+"No missing scripts anywhere in scene");
            Check(Object.FindFirstObjectByType<ShopDay>()&&Object.FindFirstObjectByType<RestaurantTasks>()&&Object.FindFirstObjectByType<MealService>(),context+"Restaurant systems retained");
            Check(Object.FindFirstObjectByType<BicycleRide>()&&Object.FindFirstObjectByType<ControlsMenu>(),context+"Bicycle and settings retained");
            Check(!GameBindings.Names.Values.Any(text=>text.ToLowerInvariant().Contains("tennis")),context+"Control descriptions contain no removed tennis actions");
        }
        public static void Finish(){int count=File.ReadAllLines(Report).Count(line=>line.StartsWith("FAIL "));File.AppendAllText(Report,count==0?"DONE: PASS\n":"DONE: "+count+" FAILURES\n");EditorApplication.isPlaying=false;}
    }
    public sealed class TennisRemovalSmoke:MonoBehaviour
    {
        System.Collections.IEnumerator Start()
        {
            float began=Time.realtimeSinceStartup;
            while((!ShopDay.Current||!ShopDay.Current.ready)&&Time.realtimeSinceStartup-began<15)yield return null;
            for(int i=0;i<15;i++)yield return null;
            TennisRemovalChecks.Check(ShopDay.Current&&ShopDay.Current.ready,"Runtime: District 1 starts normally");
            TennisRemovalChecks.Check(ShopDay.Current&&ShopDay.Current.saves.SavePath.StartsWith(TennisRemovalChecks.Folder),"Runtime: Smoke check uses an isolated save");
            TennisRemovalChecks.Verify(true);TennisRemovalChecks.Finish();
        }
    }
}
#endif
