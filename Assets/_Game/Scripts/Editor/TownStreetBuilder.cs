using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace FastFoodPrototype.Editor
{
    // Extends the shop's road loop into a 3×3 street grid; the shop keeps the centre block and its coordinates.
    public static class TownStreetBuilder
    {
        public const string RootName = "TOWN / Street grid";
        const string City = "Assets/Pandazole_Ultimate_Pack/Pandazole City Town Pack/Prefabs/";
        const string Output = "Assets/_Game/Town/";
        // Road centre lines. The inner pair is the existing loop around the shop.
        public static readonly float[] RoadX = { -51.25f, -21.25f, 18.75f, 48.75f };
        public static readonly float[] RoadZ = { -38.75f, -8.75f, 41.25f, 71.25f };
        const float HalfRoad = 5, Setback = 1.5f, Margin = .5f, Gap = 1.5f, Kerb = .1f;
        enum Face { North, East, South, West }
        static Transform root;
        static Material lawn, paving;

        [MenuItem("Fast Food Prototype/Build Town Street Grid")]
        public static void Build()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Stop Play first.");
            var expansion = GameObject.Find("Neighborhood Expansion");
            if (!expansion) throw new InvalidOperationException("Open Restaurant_Stage4 (needs Neighborhood Expansion).");
            var city = expansion.transform.Cast<Transform>().First(t => t.name.StartsWith("NEIGHBORHOOD"));
            // Find() would read the slash in the name as a path.
            foreach (var previous in expansion.transform.Cast<Transform>().Where(t => t.name == RootName).ToArray()) Object.DestroyImmediate(previous.gameObject);
            // The loop's old outer decoration sits on the new roads; the blocks below replace it.
            foreach (var t in city.Cast<Transform>().Where(t => t.name.StartsWith("Env_ResidentBuilding") || t.name.StartsWith("Env_CommercialBuilding") || t.name.StartsWith("Env_CompanyBuilding") || t.name.StartsWith("Prop_Tree")).ToArray())
                Object.DestroyImmediate(t.gameObject);
            Directory.CreateDirectory(Output + "Materials"); AssetDatabase.Refresh();
            lawn = Flat("Town Lawn", new Color(.45f, .62f, .33f)); paving = Flat("Town Paving", new Color(.7f, .68f, .64f));
            root = Child(RootName, expansion.transform);
            Roads(Child("Roads", root), city.Cast<Transform>().Where(t => t.name.StartsWith("Env_Road_")).Select(t => t.position).ToList());
            Blocks(Child("Blocks", root));
            Edge(Child("Map edge", root));
            var ground = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None).First(t => t.name == "Concrete Plane" && t.gameObject.activeSelf);
            ground.position = new Vector3(-1.25f, -.14f, 16.25f); ground.localScale = new Vector3(17, 1, 17);
            AssetDatabase.SaveAssets(); EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene()); EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
            Debug.Log($"Town street grid built: {root.Find("Roads").childCount} road tiles, {root.Find("Blocks").GetComponentsInChildren<MeshCollider>().Length} block colliders.");
        }

        static void Roads(Transform parent, List<Vector3> existing)
        {
            var spots = new HashSet<Vector2Int>();
            foreach (float x in RoadX) for (float z = RoadZ[0]; z <= RoadZ[3] + .1f; z += 10) spots.Add(Key(x, z));
            foreach (float z in RoadZ) for (float x = RoadX[0]; x <= RoadX[3] + .1f; x += 10) spots.Add(Key(x, z));
            foreach (var key in spots)
            {
                var p = new Vector3(key.x / 100f, -.1f, key.y / 100f);
                if (existing.Any(e => Mathf.Abs(e.x - p.x) < 1 && Mathf.Abs(e.z - p.z) < 1)) continue;
                bool onX = RoadX.Any(x => Mathf.Abs(x - p.x) < .1f), onZ = RoadZ.Any(z => Mathf.Abs(z - p.z) < .1f);
                if (!(onX && onZ)) { Place(City + "Env_Road_Straight_01.prefab", parent, p, onX ? 90 : 0); continue; }
                bool west = p.x > RoadX[0] + .1f, east = p.x < RoadX[3] - .1f, south = p.z > RoadZ[0] + .1f, north = p.z < RoadZ[3] - .1f;
                int open = new[] { west, east, south, north }.Count(b => b);
                // Tile yaw: the T piece is closed to -z and the corner opens to +x/+z at 0°.
                if (open == 4) Place(City + "Env_Road_Cross_01.prefab", parent, p);
                else if (open == 3) Place(City + "Env_Road_Side_02.prefab", parent, p, !south ? 0 : !west ? 90 : !north ? 180 : 270);
                else Place(City + "Env_Road_Cornor_01.prefab", parent, p, east && north ? 0 : east && south ? 90 : west && south ? 180 : 270);
            }
        }

        static void Blocks(Transform parent)
        {
            float[] xs = { RoadX[0] + HalfRoad, RoadX[1] - HalfRoad, RoadX[1] + HalfRoad, RoadX[2] - HalfRoad, RoadX[2] + HalfRoad, RoadX[3] - HalfRoad };
            float[] zs = { RoadZ[0] + HalfRoad, RoadZ[1] - HalfRoad, RoadZ[1] + HalfRoad, RoadZ[2] - HalfRoad, RoadZ[2] + HalfRoad, RoadZ[3] - HalfRoad };
            Rect R(int col, int row) => Rect.MinMaxRect(xs[col * 2], zs[row * 2], xs[col * 2 + 1], zs[row * 2 + 1]);
            // Residential to the west, offices to the north, shops across the street and to the east.
            Block(parent, "A1 / Nhà dân phía tây nam", R(0, 0), lawn, Face.North, "Env_ResidentBuilding_01", "Env_ResidentBuilding_03", "Env_ResidentBuilding_02");
            Block(parent, "A2 / Dãy nhà dân phía tây", R(0, 1), lawn, Face.East, "Env_ResidentBuilding_04", "Env_ResidentBuilding_05", "Env_ResidentBuilding_02", "Env_ResidentBuilding_01");
            Block(parent, "A3 / Nhà nghỉ phía tây bắc", R(0, 2), paving, Face.South, "Env_Motel_01", "Env_Motel_03", "Env_Motel_05");
            Block(parent, "B1 / Cửa hàng đối diện quán", R(1, 0), paving, Face.North, "Env_CommercialBuilding_04", "Env_CommercialBuilding_03", "Env_ResidentBuilding_01");
            Block(parent, "B3 / Văn phòng phía bắc", R(1, 2), paving, Face.South, "Env_CompanyBuilding_04", "Env_CompanyBuilding_01", "Env_CompanyBuilding_02");
            Block(parent, "C1 / Cửa hàng phía đông nam", R(2, 0), paving, Face.North, "Env_CommercialBuilding_02", "Env_ResidentBuilding_01");
            Block(parent, "C2 / Dãy cửa hàng phía đông", R(2, 1), paving, Face.West, "Env_CommercialBuilding_01", "Env_CommercialBuilding_03", "Env_ResidentBuilding_01");
            Block(parent, "C3 / Nhà dân phía đông bắc", R(2, 2), lawn, Face.South, "Env_ResidentBuilding_06");
        }

        static void Block(Transform parent, string name, Rect area, Material ground, Face face, params string[] buildings)
        {
            var block = Child("Block " + name, parent);
            var pad = GameObject.CreatePrimitive(PrimitiveType.Cube); pad.name = "Ground"; pad.transform.SetParent(block, false);
            pad.transform.position = new Vector3(area.center.x, Kerb - .05f, area.center.y); pad.transform.localScale = new Vector3(area.width, .1f, area.height);
            pad.GetComponent<Renderer>().sharedMaterial = ground;
            float depth = Row(block, area, face, buildings);
            // Trees line the back of the lot, clear of the deepest building in the row.
            bool alongX = face == Face.North || face == Face.South;
            float back = face switch { Face.North => area.yMin + 2, Face.South => area.yMax - 2, Face.East => area.xMin + 2, _ => area.xMax - 2 };
            float room = (alongX ? area.height : area.width) - Setback - depth;
            if (room > 3.5f)
                for (float a = (alongX ? area.xMin : area.yMin) + 2.5f, i = 0; a < (alongX ? area.xMax : area.yMax) - 2; a += 5, i++)
                    Place(City + "Prop_Tree_0" + ((int)i % 8 + 1) + ".prefab", block, alongX ? new Vector3(a, Kerb, back) : new Vector3(back, Kerb, a));
            var corner = face switch { Face.North => new Vector2(area.xMin + 1, area.yMax - 1), Face.South => new Vector2(area.xMax - 1, area.yMin + 1), Face.East => new Vector2(area.xMax - 1, area.yMax - 1), _ => new Vector2(area.xMin + 1, area.yMin + 1) };
            Place(City + "Prop_CTPTrashCan_01.prefab", block, new Vector3(corner.x, Kerb, corner.y));
        }

        // Packs buildings along the frontage facing the road, centred; returns the deepest footprint.
        static float Row(Transform parent, Rect area, Face face, string[] prefabs)
        {
            bool alongX = face == Face.North || face == Face.South;
            float min = alongX ? area.xMin : area.yMin, max = alongX ? area.xMax : area.yMax, cursor = min + Margin, deepest = 0;
            float front = face switch { Face.North => area.yMax - Setback, Face.South => area.yMin + Setback, Face.East => area.xMax - Setback, _ => area.xMin + Setback };
            var placed = new List<GameObject>();
            foreach (var name in prefabs)
            {
                var go = Place(City + name + ".prefab", parent, Vector3.zero, Yaw(face));
                var b = NeighborhoodSceneBuilder.Bounds(go); float width = alongX ? b.size.x : b.size.z, depth = alongX ? b.size.z : b.size.x;
                if (cursor + width > max - Margin) { Object.DestroyImmediate(go); continue; }
                float across = face == Face.North || face == Face.East ? front - depth / 2 : front + depth / 2, along = cursor + width / 2;
                Move(go, alongX ? new Vector3(along, Kerb, across) : new Vector3(across, Kerb, along));
                placed.Add(go); cursor += width + Gap; deepest = Mathf.Max(deepest, depth);
            }
            float slack = (max - Margin - (cursor - Gap)) / 2;
            foreach (var go in placed) go.transform.position += alongX ? new Vector3(slack, 0, 0) : new Vector3(0, 0, slack);
            return deepest;
        }

        static void Edge(Transform parent)
        {
            float x0 = RoadX[0] - HalfRoad, x1 = RoadX[3] + HalfRoad, z0 = RoadZ[0] - HalfRoad, z1 = RoadZ[3] + HalfRoad;
            // Invisible walls just past the outer sidewalks; Ignore Raycast keeps them out of interaction rays.
            var walls = Child("Invisible walls", parent); walls.gameObject.layer = 2;
            void Wall(Vector3 c, Vector3 s) { var box = walls.gameObject.AddComponent<BoxCollider>(); box.center = c; box.size = s; }
            Wall(new Vector3(x0 - .5f, 4, (z0 + z1) / 2), new Vector3(1, 8, z1 - z0 + 2)); Wall(new Vector3(x1 + .5f, 4, (z0 + z1) / 2), new Vector3(1, 8, z1 - z0 + 2));
            Wall(new Vector3((x0 + x1) / 2, 4, z0 - .5f), new Vector3(x1 - x0 + 2, 8, 1)); Wall(new Vector3((x0 + x1) / 2, 4, z1 + .5f), new Vector3(x1 - x0 + 2, 8, 1));
            // A tree line and a skyline of buildings hide the end of the ground plane.
            var trees = Child("Tree line", parent); int n = 0;
            for (float x = x0 - 3; x <= x1 + 3; x += 5) { Scenery(City + "Prop_Tree_0" + (n++ % 5 + 4) + ".prefab", trees, new Vector3(x, -.14f, z0 - 3)); Scenery(City + "Prop_Tree_0" + (n++ % 5 + 4) + ".prefab", trees, new Vector3(x, -.14f, z1 + 3)); }
            for (float z = z0 + 2; z <= z1 - 2; z += 5) { Scenery(City + "Prop_Tree_0" + (n++ % 5 + 4) + ".prefab", trees, new Vector3(x0 - 3, -.14f, z)); Scenery(City + "Prop_Tree_0" + (n++ % 5 + 4) + ".prefab", trees, new Vector3(x1 + 3, -.14f, z)); }
            var skyline = Child("Skyline", parent);
            string[] tall = { "Env_CompanyBuilding_04", "Env_Motel_01", "Env_CompanyBuilding_03", "Env_Motel_04", "Env_CompanyBuilding_01", "Env_Motel_02" };
            n = 0;
            for (float x = x0; x <= x1; x += 13) { Scenery(City + tall[n++ % tall.Length] + ".prefab", skyline, new Vector3(x, -.14f, z0 - 12), 0); Scenery(City + tall[n++ % tall.Length] + ".prefab", skyline, new Vector3(x, -.14f, z1 + 12), 180); }
            for (float z = z0 + 6; z <= z1 - 6; z += 13) { Scenery(City + tall[n++ % tall.Length] + ".prefab", skyline, new Vector3(x0 - 12, -.14f, z), 90); Scenery(City + tall[n++ % tall.Length] + ".prefab", skyline, new Vector3(x1 + 12, -.14f, z), 270); }
        }

        // Out-of-reach scenery keeps no colliders.
        static void Scenery(string path, Transform parent, Vector3 floor, float yaw = 0)
        {
            foreach (var c in Place(path, parent, floor, yaw).GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);
        }

        static GameObject Place(string path, Transform parent, Vector3 floor, float yaw = 0)
        {
            var source = AssetDatabase.LoadAssetAtPath<GameObject>(path); if (!source) throw new FileNotFoundException(path);
            var go = (GameObject)PrefabUtility.InstantiatePrefab(source); go.transform.SetParent(parent, false); go.transform.rotation = Quaternion.Euler(0, yaw, 0);
            foreach (var r in go.GetComponentsInChildren<Renderer>(true)) { r.sharedMaterials = r.sharedMaterials.Select(NeighborhoodSceneBuilder.ConvertMaterial).ToArray(); r.lightmapIndex = -1; }
            Move(go, floor); return go;
        }
        static void Move(GameObject go, Vector3 floor) { var b = NeighborhoodSceneBuilder.Bounds(go); go.transform.position += floor - new Vector3(b.center.x, b.min.y, b.center.z); }
        static float Yaw(Face face) => face switch { Face.North => 0, Face.East => 90, Face.South => 180, _ => 270 };
        static Vector2Int Key(float x, float z) => new Vector2Int(Mathf.RoundToInt(x * 100), Mathf.RoundToInt(z * 100));
        static Transform Child(string name, Transform parent) { var t = new GameObject(name).transform; t.SetParent(parent, false); return t; }
        static Material Flat(string name, Color color)
        {
            string path = Output + "Materials/" + name + ".mat"; var existing = AssetDatabase.LoadAssetAtPath<Material>(path); if (existing) return existing;
            var m = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = name }; m.SetColor("_BaseColor", color); m.SetFloat("_Smoothness", .1f);
            AssetDatabase.CreateAsset(m, path); return m;
        }
    }
}
