#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace FastFoodPrototype.Editor
{
    // An opt-in Play Mode integration check. It uses the real navigation,
    // order/ticket/tray service and coroutine flow; only the timeout is shortened.
    [InitializeOnLoad]
    public static class CustomerExperiencePlaytest
    {
        const string Key = "FastFood.CustomerExperience.Playtest";
        static CustomerExperiencePlaytest()
        {
            EditorApplication.playModeStateChanged += state =>
            {
                if (state == PlayModeStateChange.EnteredPlayMode && SessionState.GetBool(Key, false))
                {
                    SessionState.SetBool(Key, false);
                    new GameObject("Customer experience playtest").AddComponent<CustomerExperienceTestRunner>();
                }
            };
        }
        [MenuItem("Fast Food Prototype/Customers/Run Customer Experience Playtest")]
        public static void Run()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Stop Play Mode first.");
            SessionState.SetBool(Key, true);
            EditorApplication.isPlaying = true;
        }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void BeforeSceneLoad()
        {
            if (!SessionState.GetBool(Key, false)) return;
            SceneManager.sceneLoaded += Prepare;
        }
        static void Prepare(Scene scene, LoadSceneMode mode)
        {
            SceneManager.sceneLoaded -= Prepare;
            var day = UnityEngine.Object.FindFirstObjectByType<ShopDay>();
            if (!day) return;
            day.saves.loadOnStart = false;
            day.saves.pathOverride = Path.GetFullPath("Temp/CustomerExperiencePlaytest/unused-save.json");
            day.gameMinutesPerSecond = 0;
            day.customers.enabled = false;
            if (day.customers.town) day.customers.town.enabled = false;
            foreach (var staff in UnityEngine.Object.FindObjectsByType<StaffMember>(FindObjectsSortMode.None)) staff.manuallyPaused = true;
        }
    }

}
#endif
