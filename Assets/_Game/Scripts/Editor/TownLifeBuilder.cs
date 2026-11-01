using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace FastFoodPrototype.Editor
{
    // Adds the moving town to the open scene: pedestrians on the sidewalks and cars on the ring road.
    public static class TownLifeBuilder
    {
        public const string RootName = "TOWN / Life (pedestrians and traffic)";
        const string Walk = "Assets/Survivalist/StarterAssets/ThirdPersonController/Character/Animations/StarterAssetsThirdPerson.controller";

        [MenuItem("Fast Food Prototype/Build Town Life")]
        public static void Build()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Stop Play first.");
            var director = Object.FindFirstObjectByType<CustomerDirector>();
            if (!director) throw new InvalidOperationException("Open Restaurant_Stage4 (needs customers).");
            foreach (var old in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None).Where(t => t.name == RootName).ToArray()) Object.DestroyImmediate(old.gameObject);
            var root = new GameObject(RootName);

            var people = root.AddComponent<TownPedestrians>();
            people.director = director; people.visualPrefab = director.visualPrefab;
            people.controller = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(Walk);
            if (!people.controller) throw new InvalidOperationException("Walking animator not found: " + Walk);
            director.town = people;

            // Ring-road traffic uses the Blender cars: one of each colour variant, taxi and patrol car included.
            var traffic = root.AddComponent<TownTraffic>();
            traffic.templates = TownCarBuilder.Build().Select(p => p.transform).ToArray();
            traffic.cars = traffic.templates.Length;

            EditorUtility.SetDirty(director); EditorUtility.SetDirty(root);
            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene()); EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
            Debug.Log("Town life built: " + people.strollers + " strollers, " + traffic.cars + " ring-road cars.");
        }
    }
}
