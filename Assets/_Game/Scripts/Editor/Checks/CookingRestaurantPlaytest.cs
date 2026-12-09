#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using System.IO;

namespace FastFoodPrototype.Editor
{
    [InitializeOnLoad]
    public static class CookingRestaurantPlaytest
    {
        const string Key="FastFood.Cooking.BusinessPlaytest";
        static CookingRestaurantPlaytest()
        {
            EditorApplication.playModeStateChanged+=state=>
            {
                if(state==PlayModeStateChange.EnteredPlayMode&&SessionState.GetBool(Key,false))
                {SessionState.SetBool(Key,false);new GameObject("Cooking business validation").AddComponent<CookingRestaurantTestRunner>();}
            };
        }
        [MenuItem("Fast Food Prototype/Cooking/Run District 1 Cooking Playtest")]
        public static void Run()
        {
            if(EditorApplication.isPlaying)throw new System.InvalidOperationException("Stop Play first");
            var scene=SceneManager.GetActiveScene();if(scene.isDirty)EditorSceneManager.SaveScene(scene);
            if(scene.path!="Assets/_Game/Scenes/Restaurant_District1.unity")EditorSceneManager.OpenScene("Assets/_Game/Scenes/Restaurant_District1.unity");
            SessionState.SetBool(Key,true);SessionState.SetBool("FastFood.SkipMenuOnce", true); EditorApplication.isPlaying=true;
        }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void PrepareLoad(){if(SessionState.GetBool(Key,false))SceneManager.sceneLoaded+=Prepare;}
        static void Prepare(Scene scene,LoadSceneMode mode)
        {
            SceneManager.sceneLoaded-=Prepare;var day=Object.FindFirstObjectByType<ShopDay>();if(!day)return;
            day.saves.loadOnStart=false;day.saves.pathOverride=Path.GetFullPath("D:/CongNgheMoi/output/CookingPreview/BusinessScratch.json");
            day.gameMinutesPerSecond=0;day.minutes=600;
        }
    }
}
#endif
