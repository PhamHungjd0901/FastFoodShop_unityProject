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
            var police = Object.FindFirstObjectByType<PoliceResponse>(); var truck = Object.FindFirstObjectByType<TruckDelivery>();
            if (!director || !police || !truck) throw new InvalidOperationException("Open Restaurant_Stage4 (needs customers, police and truck).");
            foreach (var old in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None).Where(t => t.name == RootName).ToArray()) Object.DestroyImmediate(old.gameObject);
            var root = new GameObject(RootName);

            var people = root.AddComponent<TownPedestrians>();
            people.director = director; people.visualPrefab = director.visualPrefab;
            people.controller = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(Walk);
            if (!people.controller) throw new InvalidOperationException("Walking animator not found: " + Walk);
            director.town = people;

            var traffic = root.AddComponent<TownTraffic>();
            traffic.templates = new[]
            {
                police.car.transform.Find("Interceptor"),
                truck.truck.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "Truck")
            };
            if (traffic.templates.Any(t => !t)) throw new InvalidOperationException("Vehicle models not found under the police car / truck rig.");

            EditorUtility.SetDirty(director); EditorUtility.SetDirty(root);
            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene()); EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
            Debug.Log("Town life built: " + people.strollers + " strollers, " + traffic.cars + " ring-road cars.");
        }
    }
}
