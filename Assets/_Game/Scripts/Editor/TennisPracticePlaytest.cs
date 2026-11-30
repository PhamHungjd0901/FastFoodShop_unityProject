using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using System.IO;
namespace FastFoodPrototype.Editor
{
    [InitializeOnLoad]
    public static class TennisPracticePlaytest
    {
        const string Key = "FastFood.Tennis.Playtest";
        static TennisPracticePlaytest()
        {
            EditorApplication.playModeStateChanged += state =>
            {
                if (state == PlayModeStateChange.EnteredPlayMode && SessionState.GetBool(Key, false))
                { SessionState.SetBool(Key, false); new GameObject("Tennis controls playtest").AddComponent<TennisPracticeTestRunner>(); }
            };
        }
        [MenuItem("Fast Food Prototype/Tennis/Run Controls Playtest")]
        public static void Run()
        {
            if (EditorApplication.isPlaying) return;
            SessionState.SetBool(Key, true); EditorApplication.isPlaying = true;
        }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void BeforeSceneLoad()
        {
            if (SessionState.GetBool(Key, false)) SceneManager.sceneLoaded += Prepare;
        }
        static void Prepare(Scene scene, LoadSceneMode mode)
        {
            SceneManager.sceneLoaded -= Prepare;
            var day = Object.FindFirstObjectByType<ShopDay>();
            if (!day) return;
            day.saves.loadOnStart = false; day.saves.pathOverride = Path.GetFullPath("Temp/TennisPlaytest/unused-save.json");
            day.gameMinutesPerSecond = 0; day.customers.enabled = false;
            if (day.customers.town) day.customers.town.enabled = false;
        }
    }
}
