using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace FastFoodPrototype.Editor
{
    // Street lamps (Blender model SM_StreetLamp_01) along the sidewalks of the street grid, outside the generated "TOWN / Street grid".
    public static class TownLampBuilder
    {
        public const string RootName = "TOWN / Props tự làm", GroupName = "Street lamps";
        const string Model = "Assets/_Game/Models/Neighborhood/SM_StreetLamp_01.fbx", Prefab = "Assets/_Game/Prefabs/SM_StreetLamp_01.prefab";
        const string Panda = "Assets/Pandazole_Ultimate_Pack/Pandazole City Town Pack/Textures/PandaMat.png", Materials = "Assets/_Game/Town/Materials/";
        // Pole sits on the outer edge of the sidewalk (pedestrians walk at 4 m), arm reaching over the kerb.
        const float Offset = 4.6f, Spacing = 12, ClearOfCrossing = 7, ClearOfDoor = 3, ClearOfDriveway = 3.5f, Kerb = .1f;

        [MenuItem("Fast Food Prototype/Build Town Street Lamps")]
        public static void Build()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Stop Play first.");
            var director = Object.FindFirstObjectByType<CustomerDirector>();
            var police = Object.FindFirstObjectByType<PoliceResponse>(); var truck = Object.FindFirstObjectByType<TruckDelivery>();
            if (!director || !police || !truck) throw new InvalidOperationException("Open Restaurant_Stage4 (needs customers, police and truck).");
            var lamp = LampPrefab();
            var root = SceneManager.GetActiveScene().GetRootGameObjects().FirstOrDefault(g => g.name == RootName)?.transform ?? new GameObject(RootName).transform;
            // Only the lamp group is rebuilt; other hand-made props in the root stay.
            foreach (var old in root.Cast<Transform>().Where(t => t.name == GroupName).ToArray()) Object.DestroyImmediate(old.gameObject);
            var group = new GameObject(GroupName).transform; group.SetParent(root, false);

            // Driveways across the sidewalk: the police pull-in in front of the shop and the receiving yard behind the truck dock.
            var routes = new List<Vector3>();
            void Route(Vector3 a, Vector3 b) => routes.AddRange(Enumerable.Range(0, 41).Select(s => Vector3.Lerp(a, b, s / 40f)));
            Route(police.roadTurn, police.parking);
            Route(truck.dock, truck.dock + Vector3.back * 8);
            var door = new Vector3(director.entrance.x, 0, -4.75f);

            int placed = 0, skipped = 0;
            void Road(float[] lines, float[] cross, bool alongZ)
            {
                for (int i = 0; i < lines.Length; i++) for (int k = 0; k + 1 < cross.Length; k++)
                {
                    // Lamps alternate sides every 12 m; the outermost roads keep to their inner side (the far side is off the map).
                    float from = cross[k] + ClearOfCrossing, to = cross[k + 1] - ClearOfCrossing; int count = Mathf.FloorToInt((to - from) / Spacing) + 1;
                    float start = (from + to) / 2 - (count - 1) * Spacing / 2;
                    for (int n = 0; n < count; n++)
                    {
                        int side = i == 0 ? 1 : i == lines.Length - 1 ? -1 : n % 2 == 0 ? 1 : -1;
                        float along = start + n * Spacing, across = lines[i] + side * Offset;
                        var at = alongZ ? new Vector3(across, Kerb, along) : new Vector3(along, Kerb, across);
                        // The lamp head faces the road centre line.
                        var facing = alongZ ? new Vector3(-side, 0, 0) : new Vector3(0, 0, -side);
                        if (Blocked(at, routes, door)) { skipped++; continue; }
                        var go = (GameObject)PrefabUtility.InstantiatePrefab(lamp, group);
                        go.name = $"Đèn đường {placed + 1:00}"; go.transform.SetPositionAndRotation(at, Quaternion.LookRotation(facing));
                        placed++;
                    }
                }
            }
            Road(TownGrid.RoadX, TownGrid.RoadZ, true);
            Road(TownGrid.RoadZ, TownGrid.RoadX, false);

            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene()); EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
            Debug.Log($"Town street lamps built: {placed} lamps, {skipped} spots skipped (buildings, shop door, driveways).");
        }

        // Spots under a building, at the shop door or across a driveway get no lamp.
        static bool Blocked(Vector3 at, List<Vector3> routes, Vector3 door)
        {
            var flat = new Vector3(at.x, 0, at.z);
            if (Vector3.Distance(flat, door) < ClearOfDoor) return true;
            if (routes.Any(p => Vector3.Distance(flat, new Vector3(p.x, 0, p.z)) < ClearOfDriveway)) return true;
            // Up to roof height, so the pole never stands under an overhang. Road tiles and block grounds do not count;
            // the default layers already leave out the map's invisible walls (Ignore Raycast).
            return Physics.OverlapBox(at + Vector3.up * 2.9f, new Vector3(.35f, 2.6f, .35f), Quaternion.identity, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
                .Any(c => !c.name.StartsWith("Env_Road_") && c.name != "Ground" && c.name != "Concrete Plane");
        }

        static GameObject LampPrefab()
        {
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(Model); if (!model) throw new InvalidOperationException("Export the lamp from Blender first: " + Model);
            var go = (GameObject)PrefabUtility.InstantiatePrefab(model); go.name = "SM_StreetLamp_01";
            var body = Lit("Town Lamp Body", Color.white, AssetDatabase.LoadAssetAtPath<Texture2D>(Panda), Color.black);
            var glow = Lit("Town Lamp Glow", new Color(1, .97f, .8f), null, new Color(1, .9f, .6f) * 2);
            go.GetComponentInChildren<MeshRenderer>().sharedMaterials = new[] { body, glow };
            var pole = go.AddComponent<CapsuleCollider>(); pole.center = new Vector3(0, 2.05f, 0); pole.height = 4.1f; pole.radius = .16f;
            // Small warm light under the lamp head; switching it with day and night belongs to the motion step.
            var light = new GameObject("Point Light").AddComponent<Light>(); light.transform.SetParent(go.transform, false);
            light.transform.localPosition = new Vector3(0, 3.6f, 1); light.type = LightType.Point;
            light.color = new Color(1, .85f, .6f); light.range = 9; light.intensity = 2; light.shadows = LightShadows.None;
            var prefab = PrefabUtility.SaveAsPrefabAsset(go, Prefab); Object.DestroyImmediate(go);
            return prefab;
        }

        static Material Lit(string name, Color color, Texture2D map, Color emission)
        {
            string path = Materials + name + ".mat"; var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!m) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = name }; AssetDatabase.CreateAsset(m, path); }
            m.SetColor("_BaseColor", color); m.SetTexture("_BaseMap", map); m.SetFloat("_Smoothness", .2f);
            if (emission.maxColorComponent > 0) { m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", emission); m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive; }
            EditorUtility.SetDirty(m); return m;
        }
    }
}
