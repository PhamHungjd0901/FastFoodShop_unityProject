#if UNITY_EDITOR
using System;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace FastFoodPrototype.Editor
{
    [InitializeOnLoad]
    public static class SavedKitchenLayoutChecks
    {
        const string Key="FastFood.TestSavedKitchenLayout";
        public const string Folder="D:/CongNgheMoi/output/SavedKitchenLayout/";
        static SavedKitchenLayoutChecks()
        {
            EditorApplication.playModeStateChanged+=state=>
            {
                if(state==PlayModeStateChange.EnteredPlayMode&&SessionState.GetBool(Key,false))SessionState.SetBool(Key,false);
            };
        }
        public static void Run()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Stop Play first");
            Directory.CreateDirectory(Folder);
            File.Copy(Folder+"OriginalSlot1.json",Folder+"TestSlot1.json",true);
            SessionState.SetBool(Key,true);EditorApplication.isPlaying=true;
        }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void PrepareLoad(){if(SessionState.GetBool(Key,false))SceneManager.sceneLoaded+=Prepare;}
        static void Prepare(Scene scene,LoadSceneMode mode)
        {
            SceneManager.sceneLoaded-=Prepare;
            var day=UnityEngine.Object.FindFirstObjectByType<ShopDay>();
            if(!day)return;
            day.saves.pathOverride=Folder+"TestSlot1.json";day.saves.loadOnStart=true;day.gameMinutesPerSecond=0;
        }
    }
}
#endif
