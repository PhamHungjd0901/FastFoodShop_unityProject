using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace FastFoodPrototype.Editor
{
    // Car prefabs from the Blender models (ArtSource/Neighborhood/create_cars.py): one model, several paint colours.
    public static class TownCarBuilder
    {
        const string Models = "Assets/_Game/Models/Neighborhood/", Output = "Assets/_Game/Prefabs/Cars/", Materials = "Assets/_Game/Town/Materials/Cars/";

        // Prefab name, model, paint colour. Ordered so the first few cars in traffic are already varied.
        static readonly (string name, string model, Color paint)[] Variants =
        {
            ("Car_Sedan_Red", "SM_Car_Sedan_01", new Color(.70f, .09f, .08f)),
            ("Car_Taxi", "SM_Car_Taxi_01", new Color(.98f, .76f, .08f)),
            ("Car_Hatchback_Green", "SM_Car_Hatchback_01", new Color(.27f, .56f, .27f)),
            ("Car_Pickup_Navy", "SM_Car_Pickup_01", new Color(.12f, .20f, .34f)),
            ("Car_Police", "SM_Car_Police_01", new Color(.06f, .06f, .07f)),
            ("Car_Sedan_White", "SM_Car_Sedan_01", new Color(.92f, .92f, .90f)),
            ("Car_Hatchback_Orange", "SM_Car_Hatchback_01", new Color(.95f, .46f, .10f)),
            ("Car_Pickup_Beige", "SM_Car_Pickup_01", new Color(.80f, .72f, .55f)),
            ("Car_Sedan_Blue", "SM_Car_Sedan_01", new Color(.13f, .30f, .64f)),
            ("Car_Hatchback_Silver", "SM_Car_Hatchback_01", new Color(.63f, .65f, .67f)),
            ("Car_Pickup_Maroon", "SM_Car_Pickup_01", new Color(.45f, .07f, .09f)),
        };

        [MenuItem("Fast Food Prototype/Build Town Cars")]
        public static void BuildMenu() => Debug.Log($"Town cars built: {Build().Length} prefabs in {Output}");

        public static GameObject[] Build()
        {
            Directory.CreateDirectory(Output); Directory.CreateDirectory(Materials); AssetDatabase.Refresh();
            // Everything but the paint is shared by all cars; material names match the Blender slots.
            var shared = new Dictionary<string, Material>
            {
                ["Car_Paint2"] = Lit("Car Paint2 White", new Color(.93f, .93f, .93f), .5f),
                ["Car_Glass"] = Lit("Car Glass", new Color(.10f, .14f, .19f), .85f),
                ["Car_Trim"] = Lit("Car Trim", new Color(.06f, .06f, .07f), .3f),
                ["Car_Tire"] = Lit("Car Tire", new Color(.04f, .04f, .04f), .1f),
                ["Car_Rim"] = Lit("Car Rim", new Color(.68f, .69f, .71f), .6f),
                ["Car_Plate"] = Lit("Car Plate", new Color(.95f, .95f, .9f), .3f),
                ["Car_Headlight"] = Lit("Car Headlight", new Color(1, .97f, .86f), .8f, new Color(1, .95f, .8f) * 1.2f),
                ["Car_Taillight"] = Lit("Car Taillight", new Color(.8f, .05f, .05f), .8f, new Color(.8f, .03f, .03f) * .8f),
                ["Car_LightRed"] = Lit("Car Light Red", new Color(1, .1f, .1f), .8f, new Color(1, .05f, .05f) * 2),
                ["Car_LightBlue"] = Lit("Car Light Blue", new Color(.1f, .3f, 1), .8f, new Color(.05f, .2f, 1) * 2),
                ["Car_SignLight"] = Lit("Car Sign Light", new Color(1, .95f, .7f), .5f, new Color(1, .9f, .55f) * 1.2f),
            };
            var prefabs = new List<GameObject>();
            foreach (var (name, model, paint) in Variants)
            {
                var source = AssetDatabase.LoadAssetAtPath<GameObject>(Models + model + ".fbx");
                if (!source) throw new FileNotFoundException("Run ArtSource/Neighborhood/create_cars.py in Blender first: " + Models + model + ".fbx");
                var go = (GameObject)PrefabUtility.InstantiatePrefab(source); go.name = name;
                var colour = Lit("Car Paint " + name.Substring(name.LastIndexOf('_') + 1), paint, .55f);
                foreach (var r in go.GetComponentsInChildren<Renderer>(true))
                    r.sharedMaterials = r.sharedMaterials.Select(m => m && m.name == "Car_Paint" ? colour : m && shared.TryGetValue(m.name, out var s) ? s : m).ToArray();
                // One box for the whole car, so a parked car blocks the player.
                var bounds = go.GetComponentsInChildren<Renderer>().Select(r => r.bounds).Aggregate((a, b) => { a.Encapsulate(b); return a; });
                var box = go.AddComponent<BoxCollider>(); box.center = bounds.center - go.transform.position; box.size = bounds.size;
                prefabs.Add(PrefabUtility.SaveAsPrefabAsset(go, Output + name + ".prefab"));
                Object.DestroyImmediate(go);
            }
            AssetDatabase.SaveAssets();
            return prefabs.ToArray();
        }

        static Material Lit(string name, Color color, float smoothness, Color emission = default)
        {
            string path = Materials + name + ".mat"; var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!m) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = name }; AssetDatabase.CreateAsset(m, path); }
            m.SetColor("_BaseColor", color); m.SetFloat("_Smoothness", smoothness);
            if (emission.maxColorComponent > 0) { m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", emission); m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive; }
            EditorUtility.SetDirty(m); return m;
        }
    }
}
