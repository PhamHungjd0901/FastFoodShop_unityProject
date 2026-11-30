using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace FastFoodPrototype.Editor
{
    // Rebuilds the town around the shop as a small corner of District 1 (Quận 1, TP.HCM), following the user's sketch.
    // This scene uses its own street grid (TownLayout). The middle row has no inner roads, so it is one large block:
    //   north row:  trees · the shop · street food, casino and tennis court
    //   middle row: Bitexco and the cathedral | the big park (~58 × 70 m) with its fountain | Independence Palace
    //   south row:  clothes and food shops · clothes and food shops · apartment tower
    // The Stage 4 town around the map (US-style blocks, tree line, skyline) is removed.
    //   Street lights line every road and switch on at night (StreetLightNight).
    // Roads, traffic, pedestrians, truck and police routes are kept; motorbike riders loop the streets.
    // Each landmark/prop uses the Sketchfab model in Assets/_Game/District1/Models/<key>/ when present,
    // otherwise a simple placeholder, so the scene can be rebuilt as models arrive.
    public static class District1Builder
    {
        public const string RootName = "DISTRICT 1 / Quận 1";
        const string SourceScene = "Assets/_Game/Scenes/Restaurant_Stage4.unity";
        public const string ScenePath = "Assets/_Game/Scenes/Restaurant_District1.unity";
        public const string ModelDir = "Assets/_Game/District1/Models/";
        const string MatDir = "Assets/_Game/District1/Materials/";
        const string City = "Assets/Pandazole_Ultimate_Pack/Pandazole City Town Pack/Prefabs/";
        const string FontPath = "Assets/_Game/UI/Fonts/PrototypeVietnamese.asset";
        const float HalfRoad = 5, Kerb = .1f, Storey = 3.2f, Forecourt = 3f, HouseDepth = 7f;

        enum Fit { Height, Footprint, Native }
        sealed class Slot { public string key, title; public Fit fit; public float size, yaw; public bool variant; public string[] hide; }

        // size: target height or longest horizontal side in metres.
        // yaw: extra turn so the model's front faces +z; change it here if a downloaded model arrives facing the wrong way.
        // variant: the model is a pack, keep only the first item. hide: parts of the model to switch off (backdrops, ground discs).
        static readonly Dictionary<string, Slot> Slots = new[]
        {
            S("bitexco", "Bitexco Financial Tower", Fit.Height, 55),
            S("nha-tho", "Nhà thờ Đức Bà", Fit.Footprint, 22),
            // Its sky backdrop, 158 m roundabout garden and ground discs are hidden so only the palace is placed.
            S("dinh-doc-lap", "Dinh Độc Lập", Fit.Footprint, 32, hide: new[] { "Object_33", "Object_9", "Object_10", "Object_11" }),
            S("water-tank", "Bồn nước inox", Fit.Height, 1.4f),
            // The Sketchfab "Vietnam Electric Pole" is a street-side electrical cabinet (tủ RMU); poles are built from primitives.
            S("electric-pole", "Tủ điện", Fit.Height, 2.2f),
            S("pole", "Cột điện", Fit.Height, 8.5f),
            S("street-light", "Đèn đường", Fit.Height, 6, variant: true),
            S("plastic-chairs", "Bàn ghế nhựa", Fit.Height, .95f),
            S("drink-cart", "Xe bán nước", Fit.Footprint, 1.8f),
            S("banh-mi-cart", "Xe bánh mì", Fit.Footprint, 1.8f),
            S("meat-stall", "Sạp thịt", Fit.Footprint, 3f),
            S("vietnamese-bed", "Phản gỗ", Fit.Footprint, 1.9f),
            S("chalkboard-sign", "Bảng menu", Fit.Height, 1.1f, variant: true),
            S("paper-cup", "Ly giấy", Fit.Height, .12f),
            S("phone", "Điện thoại", Fit.Height, .15f),
            // No bench model yet: drop one into Models/bench and rebuild.
            S("bench", "Ghế công viên", Fit.Footprint, 1.3f),
            // Honda Vario scooter (1.9 m, front at +z: handlebar and front wheel) and VinFast VF3 (3.1 m, hood at +z).
            S("vario", "Xe tay ga Vario", Fit.Footprint, 1.9f),
            // Built from simple shapes by D:\DuAnUnity\DoVat\dung_cho_ben_thanh.py (Blender), 29 m wide; its facade faces +z.
            S("cho-ben-thanh", "Chợ Bến Thành", Fit.Footprint, 28),
            // Park trees (a pack of two trees, used alternately), cypresses beside the shop, the park fountain.
            S("park-tree", "Cây công viên", Fit.Height, 7, variant: true),
            S("cypress", "Cây bách", Fit.Height, 5),
            S("fountain", "Đài phun nước", Fit.Footprint, 11),
            S("vinfast-vf3", "VinFast VF3", Fit.Footprint, 3.1f),
            // Houses already modelled in metres keep their own size; their shopfronts face +z.
            S("house-2", "Nhà phố low-poly A", Fit.Native, 1),
            S("house-3", "Nhà phố low-poly B", Fit.Native, 1),
            S("house-4", "Nhà phố low-poly C", Fit.Native, 1),
            S("house-5", "Nhà phố low-poly D", Fit.Native, 1),
            // A whole cluster of tube houses (~48 m wide) and the Bàu Cát 2 apartment: background scenery beyond the map edge.
            S("house-1", "Cụm nhà phố", Fit.Height, 10),
            S("apartment", "Chung cư Bàu Cát 2", Fit.Height, 32),
        }.ToDictionary(s => s.key);
        static Slot S(string key, string title, Fit fit, float size, float yaw = 0, bool variant = false, string[] hide = null) => new Slot { key = key, title = title, fit = fit, size = size, yaw = yaw, variant = variant, hide = hide };

        // Heavy models (water tank ~220k faces) are only used this many times; the rest get the placeholder.
        static readonly Dictionary<string, int> Budget = new Dictionary<string, int> { { "water-tank", 4 } };

        static readonly string[] Shops =
        {
            // Clothes and food shops alternate along the southern streets.
            "THỜI TRANG NỮ", "PHỞ HÀ NỘI", "SHOP QUẦN ÁO", "CƠM TẤM SÀI GÒN", "GIÀY DÉP", "BÁNH MÌ CÔ BA",
            "ÁO DÀI MAY SẴN", "BÚN BÒ HUẾ", "ĐỒ JEAN", "TRÀ SỮA", "THỜI TRANG NAM", "HỦ TIẾU NAM VANG",
            "TÚI XÁCH - BALO", "BÁNH CANH CUA", "ĐỒ THỂ THAO", "XÔI GÀ", "ĐỒ TRẺ EM", "CHÈ BA MIỀN",
            "SHOP ĐỒ SI", "BÚN THỊT NƯỚNG", "PHỤ KIỆN", "ỐC ĐÊM", "ĐỒ NGỦ", "LẨU DÊ",
        };

        static Transform root;
        static TMP_FontAsset font;
        static System.Random rng;
        static readonly Dictionary<string, Material> mats = new Dictionary<string, Material>();
        static readonly Dictionary<string, int> used = new Dictionary<string, int>();
        static int shopIndex;

        [MenuItem("Fast Food Prototype/Build District 1 (Quận 1)")]
        public static void Build()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Stop Play first.");
            var active = SceneManager.GetActiveScene();
            if (active.path != ScenePath)
            {
                if (active.isDirty && !string.IsNullOrEmpty(active.path)) throw new InvalidOperationException("Save the open scene first (" + active.path + ").");
                if (!File.Exists(ScenePath) && !AssetDatabase.CopyAsset(SourceScene, ScenePath)) throw new IOException("Could not copy " + SourceScene);
                EditorSceneManager.OpenScene(ScenePath);
            }
            var expansion = GameObject.Find("Neighborhood Expansion");
            if (!expansion) throw new InvalidOperationException("Scene has no Neighborhood Expansion.");
            // The scene's own grid: a 70 m deep middle row without inner roads, so the park can be large.
            TownGrid.Use(GridX, GridZ, NoRoadX);
            try { BuildOnGrid(expansion); }
            finally { TownGrid.Reset(); }
        }

        public static readonly float[] GridX = { -61.25f, -21.25f, 18.75f, 58.75f };
        public static readonly float[] GridZ = { -118.75f, -88.75f, -8.75f, 41.25f };
        // The two inner north-south roads stop at the middle row.
        static readonly (int, int)[] NoRoadX = { (1, 1), (2, 1) };
        static readonly List<Light> nightLights = new List<Light>();
        static readonly List<Renderer> lamps = new List<Renderer>();

        static void BuildOnGrid(GameObject expansion)
        {
            // The Stage 4 town (street grid, US-style blocks, tree line, skyline) goes; this scene builds its own roads.
            foreach (var old in expansion.transform.Cast<Transform>().Where(t => t.name == TownStreetBuilder.RootName || t.name == RootName).ToArray()) Object.DestroyImmediate(old.gameObject);
            var city = expansion.transform.Cast<Transform>().First(t => t.name.StartsWith("NEIGHBORHOOD"));

            Directory.CreateDirectory(MatDir); Directory.CreateDirectory(ModelDir); AssetDatabase.Refresh();
            font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
            rng = new System.Random(1975); used.Clear(); shopIndex = 0; lightIndex = 0; nightLights.Clear(); lamps.Clear();
            root = Child(RootName, expansion.transform);
            var layout = root.gameObject.AddComponent<TownLayout>(); layout.roadX = (float[])GridX.Clone(); layout.roadZ = (float[])GridZ.Clone();
            layout.noRoadX = NoRoadX.Select(g => new Vector2Int(g.Item1, g.Item2)).ToArray();

            // The round bushes along the shop (part of the Stage 4 neighbourhood) become cypresses.
            var cypresses = Child("Cây bách cạnh quán", root);
            foreach (var bush in city.Cast<Transform>().Where(t => t.name.StartsWith("Prop_Bush")).ToArray())
            {
                var at = bush.position; bush.gameObject.SetActive(false);
                Tree("cypress", cypresses, new Vector3(at.x, Kerb, at.z), (float)rng.NextDouble() * 360, 0);
            }

            float[] X = TownGrid.RoadX, Z = TownGrid.RoadZ;
            Rect Block(int col, int row) => Rect.MinMaxRect(X[col] + HalfRoad, Z[row] + HalfRoad, X[col + 1] - HalfRoad, Z[row + 1] - HalfRoad);
            // This scene brings its own solid ground (with a collider) instead of relying on the Stage 4 plane, which is switched off.
            foreach (var plane in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None).Where(t => t.name.StartsWith("Concrete Plane")))
                plane.gameObject.SetActive(false);
            Box(root, "Mặt đất", new Vector3((X[0] + X[3]) / 2, -.64f, (Z[0] + Z[3]) / 2), new Vector3(X[3] - X[0] + 80, 1, Z[3] - Z[0] + 80), Mat("Đất nền", new Color(.5f, .49f, .45f), .05f), true);
            // The shop's own block: paving under its yard, truck dock and office (just below the shop's floor, so the interior is untouched).
            Box(Child("Nền quanh quán", root), "Nền", new Vector3(Block(1, 2).center.x, -.01f, Block(1, 2).center.y), new Vector3(Block(1, 2).width, .1f, Block(1, 2).height), Mat("Vỉa hè gạch", new Color(.66f, .58f, .52f)), true);
            var roads = Child("Đường phố", root);
            Roads(roads, city);
            SidewalkTiles(Child("Gạch lề đường", root), new[] { roads, city });
            MapWalls(Child("Tường biên vô hình", root), X[0] - HalfRoad, X[3] + HalfRoad, Z[0] - HalfRoad, Z[3] + HalfRoad);

            // North row: trees · shop · street food, casino, tennis.
            BenThanh(Child("Chợ Bến Thành", root), Block(0, 2));
            EastStrip(Child("Hàng rong - Casino - Sân tennis", root), Block(2, 2));
            // Middle row, one block from the west road to the east road: landmarks either side of the big park.
            var middle = Rect.MinMaxRect(X[0] + HalfRoad, Z[1] + HalfRoad, X[3] - HalfRoad, Z[2] - HalfRoad);
            const float side = 26;
            BitexcoAndCathedral(Child("Bitexco - Nhà thờ Đức Bà", root), Rect.MinMaxRect(middle.xMin, middle.yMin, middle.xMin + side, middle.yMax));
            Park(Child("Công viên cây xanh", root), Rect.MinMaxRect(middle.xMin + side, middle.yMin, middle.xMax - side, middle.yMax));
            Palace(Child("Dinh Độc Lập", root), Rect.MinMaxRect(middle.xMax - side, middle.yMin, middle.xMax, middle.yMax));
            // South row: shops · shops · apartments.
            var streets = Child("Khu phố cửa hàng quần áo - đồ ăn", root);
            ShopRows(Child("Phố A", streets), Block(0, 0));
            ShopRows(Child("Phố B", streets), Block(1, 0));
            ApartmentTower(Child("Chung cư", root), Block(2, 0));
            // Street lights along both sides of every road (not on the shop's own block).
            var lights = Child("Đèn đường", root);
            foreach (var r in new[] { Block(0, 2), Block(2, 2), middle, Block(0, 0), Block(1, 0), Block(2, 0) }) RoadLights(lights, r);
            Riders(Child("Xe máy chạy quanh phố", root), 10);
            RingRoadVf3(Child("Mẫu VF3 cho xe lưu thông", root));
            Sky(Child("Bầu trời / Mây", root));
            // Park lamps were added by Park(); hand every light to the night switch.
            var night = lights.gameObject.AddComponent<StreetLightNight>();
            night.lights = nightLights.ToArray(); night.lamps = lamps.ToArray(); night.dayLamps = lamps.Select(r => r.sharedMaterial).ToArray();
            night.nightLamp = Mat("Đèn đường sáng", new Color(1, .88f, .55f), 0, unlit: true);

            TennisPracticeBuilder.ReconnectCourt();
            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene()); EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
            var missing = Slots.Keys.Where(k => !Source(k)).ToArray();
            Debug.Log($"District 1 built in {ScenePath}: {nightLights.Count} street lights. Models found: {Slots.Count - missing.Length}/{Slots.Count}." +
                      (missing.Length > 0 ? " Placeholders for: " + string.Join(", ", missing) : ""));
        }

        // Pandazole road tiles (10 m) along every grid line that has a road, with crossings, T-junctions and corners
        // chosen from which directions continue. The shop's original road tiles on these spots are replaced.
        static void Roads(Transform p, Transform city)
        {
            float[] X = TownGrid.RoadX, Z = TownGrid.RoadZ;
            var spots = new Dictionary<Vector2Int, int>(); // bit flags: 1 west, 2 east, 4 south, 8 north
            Vector2Int Key(float x, float z) => new Vector2Int(Mathf.RoundToInt(x * 100), Mathf.RoundToInt(z * 100));
            void Mark(float x, float z, int flags) { var k = Key(x, z); spots.TryGetValue(k, out int f); spots[k] = f | flags; }
            for (int i = 0; i < X.Length; i++) for (int j = 0; j + 1 < Z.Length; j++)
            {
                if (!TownGrid.HasRoadX(i, j)) continue;
                int n = Mathf.RoundToInt((Z[j + 1] - Z[j]) / 10);
                for (int k = 0; k <= n; k++) Mark(X[i], Z[j] + k * 10, (k > 0 ? 4 : 0) | (k < n ? 8 : 0));
            }
            for (int j = 0; j < Z.Length; j++) for (int i = 0; i + 1 < X.Length; i++)
            {
                if (!TownGrid.HasRoadZ(i, j)) continue;
                int n = Mathf.RoundToInt((X[i + 1] - X[i]) / 10);
                for (int k = 0; k <= n; k++) Mark(X[i] + k * 10, Z[j], (k > 0 ? 1 : 0) | (k < n ? 2 : 0));
            }
            foreach (var t in city.Cast<Transform>().Where(t => t.name.StartsWith("Env_Road_Cross") || t.name.StartsWith("Env_Road_Straight")).ToArray())
                if (spots.ContainsKey(Key(Mathf.Round(t.position.x * 4) / 4, Mathf.Round(t.position.z * 4) / 4)) || spots.Keys.Any(k => Mathf.Abs(k.x / 100f - t.position.x) < 1 && Mathf.Abs(k.y / 100f - t.position.z) < 1))
                    Object.DestroyImmediate(t.gameObject);
            foreach (var kv in spots)
            {
                var at = new Vector3(kv.Key.x / 100f, -.1f, kv.Key.y / 100f); int f = kv.Value;
                bool west = (f & 1) != 0, east = (f & 2) != 0, south = (f & 4) != 0, north = (f & 8) != 0;
                int open = (west ? 1 : 0) + (east ? 1 : 0) + (south ? 1 : 0) + (north ? 1 : 0);
                // Tile yaw: the T piece is closed to -z and the corner opens to +x/+z at 0° (as in TownStreetBuilder).
                if (open == 4) CityProp("Env_Road_Cross_01", p, at, 0);
                else if (open == 3) CityProp("Env_Road_Side_02", p, at, !south ? 0 : !west ? 90 : !north ? 180 : 270);
                else if (north && south) CityProp("Env_Road_Straight_01", p, at, 90);
                else if (west && east) CityProp("Env_Road_Straight_01", p, at, 0);
                else CityProp("Env_Road_Cornor_01", p, at, east && north ? 0 : east && south ? 90 : west && south ? 180 : 270);
            }
        }

        // The grey kerbside pavements of the road tiles get the yellow terrazzo tile from Blender: the raised top faces of
        // every road tile are copied into one overlay mesh just above them, with world-space UVs so the tile pattern
        // runs on across tiles (one tile = TileSize metres). The texture is rendered by D:\DuAnUnity\DoVat	o_mau_gach_le_duong.py.
        const string SidewalkTexture = "Assets/_Game/District1/Textures/gach-le-duong.png";
        const float TileSize = .5f;
        static void SidewalkTiles(Transform p, Transform[] sources)
        {
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(SidewalkTexture);
            if (!tex) { Debug.LogWarning("Sidewalk texture missing: " + SidewalkTexture); return; }
            var mat = Mat("Gạch lề đường vàng", Color.white, .1f);
            mat.SetTexture("_BaseMap", tex); mat.SetColor("_BaseColor", Color.white); EditorUtility.SetDirty(mat);
            var verts = new List<Vector3>(); var uvs = new List<Vector2>(); var tris = new List<int>();
            foreach (var mf in sources.SelectMany(s => s.GetComponentsInChildren<MeshFilter>()).Where(f => f.sharedMesh && (f.transform.name.StartsWith("Env_Road") || f.transform.parent && f.transform.parent.name.StartsWith("Env_Road"))))
            {
                var mesh = mf.sharedMesh; var tr = mf.transform;
                var wv = mesh.vertices.Select(v => tr.TransformPoint(v)).ToArray(); var idx = mesh.triangles;
                float top = wv.Max(v => v.y);
                for (int i = 0; i < idx.Length; i += 3)
                {
                    Vector3 a = wv[idx[i]], b = wv[idx[i + 1]], c = wv[idx[i + 2]];
                    if (a.y < top - .005f || b.y < top - .005f || c.y < top - .005f) continue;     // only the raised kerbside top
                    var lift = Vector3.up * .01f; int n = verts.Count;
                    foreach (var v in new[] { a, b, c }) { verts.Add(v + lift); uvs.Add(new Vector2(v.x / TileSize, v.z / TileSize)); }
                    // Keep the face pointing up whatever the source winding.
                    if (Vector3.Cross(b - a, c - a).y >= 0) { tris.Add(n); tris.Add(n + 1); tris.Add(n + 2); } else { tris.Add(n); tris.Add(n + 2); tris.Add(n + 1); }
                }
            }
            var m = new Mesh { name = "Gạch lề đường", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            m.SetVertices(verts); m.SetUVs(0, uvs); m.SetTriangles(tris, 0); m.RecalculateNormals(); m.RecalculateBounds();
            var go = p.gameObject; go.AddComponent<MeshFilter>().sharedMesh = m;
            var r = go.AddComponent<MeshRenderer>(); r.sharedMaterial = mat; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            Debug.Log($"Sidewalk tiles: {tris.Count / 3} triangles over the kerbside pavements.");
        }

        // Invisible walls just past the outer sidewalks; Ignore Raycast keeps them out of interaction rays.
        static void MapWalls(Transform p, float x0, float x1, float z0, float z1)
        {
            p.gameObject.layer = 2;
            void Wall(Vector3 c, Vector3 size) { var box = p.gameObject.AddComponent<BoxCollider>(); box.center = c; box.size = size; }
            Wall(new Vector3(x0 - .5f, 4, (z0 + z1) / 2), new Vector3(1, 8, z1 - z0 + 2)); Wall(new Vector3(x1 + .5f, 4, (z0 + z1) / 2), new Vector3(1, 8, z1 - z0 + 2));
            Wall(new Vector3((x0 + x1) / 2, 4, z0 - .5f), new Vector3(x1 - x0 + 2, 8, 1)); Wall(new Vector3((x0 + x1) / 2, 4, z1 + .5f), new Vector3(x1 - x0 + 2, 8, 1));
        }

        // ---------- Areas ----------        // ---------- Areas ----------

        // The big park: a wide east-west promenade splits it into a north and a south half, a north-south avenue crosses it,
        // and a two-tier fountain on a paved square stands where they meet. Each half has lawns with rows of trees,
        // flower beds, benches along the walks and lamps that light up at night.
        static void Park(Transform p, Rect a)
        {
            Pad(p, a, Mat("Cỏ công viên", new Color(.36f, .58f, .27f)));
            var path = Mat("Lối đi công viên", new Color(.78f, .72f, .62f)); var stone = Mat("Đá xám", new Color(.72f, .72f, .7f));
            var paving = Mat("Gạch quảng trường", new Color(.74f, .71f, .66f));
            float promenade = 6, avenue = 3.5f, inset = 2, w = 2.2f, plaza = 22;
            Rect ring = Rect.MinMaxRect(a.xMin + inset, a.yMin + inset, a.xMax - inset, a.yMax - inset);
            Box(p, "Lối đi vòng", new Vector3(ring.center.x, Kerb + .02f, ring.yMin), new Vector3(ring.width + w, .04f, w), path);
            Box(p, "Lối đi vòng", new Vector3(ring.center.x, Kerb + .02f, ring.yMax), new Vector3(ring.width + w, .04f, w), path);
            Box(p, "Lối đi vòng", new Vector3(ring.xMin, Kerb + .02f, ring.center.y), new Vector3(w, .04f, ring.height + w), path);
            Box(p, "Lối đi vòng", new Vector3(ring.xMax, Kerb + .02f, ring.center.y), new Vector3(w, .04f, ring.height + w), path);
            Box(p, "Đường dạo chia đôi công viên", new Vector3(a.center.x, Kerb + .025f, a.center.y), new Vector3(a.width, .04f, promenade), paving);
            Box(p, "Đại lộ dọc", new Vector3(a.center.x, Kerb + .025f, a.center.y), new Vector3(avenue, .04f, a.height), paving);

            // The fountain square in the middle of the park.
            var c = new Vector3(a.center.x, Kerb, a.center.y);
            Box(p, "Quảng trường đài phun nước", c + new Vector3(0, .03f, 0), new Vector3(plaza, .04f, plaza), paving);
            Prop("fountain", p, c + new Vector3(0, .05f, 0), 0, t => FountainPlaceholder(t, stone));
            var flowers = new[] { Mat("Hoa đỏ", new Color(.85f, .15f, .2f)), Mat("Hoa vàng", new Color(.98f, .8f, .15f)), Mat("Hoa tím", new Color(.6f, .3f, .75f)) };
            for (int k = 0; k < 8; k++)
            {
                float ang = k * 45 + 22.5f; var dir = Quaternion.Euler(0, ang, 0) * Vector3.forward;
                Box(p, "Bồn hoa quanh đài", c + dir * 8.6f + new Vector3(0, .2f, 0), new Vector3(2.2f, .4f, 2.2f), flowers[k % 3], true);
            }
            var plazaBenches = Child("Ghế quanh đài phun nước", p);
            foreach (var d in new[] { Vector3.forward, Vector3.back, Vector3.left, Vector3.right })
                foreach (float o in new[] { -3.2f, 3.2f })
                    Bench(plazaBenches, c + d * 9.6f + Vector3.Cross(Vector3.up, d) * o, Quaternion.LookRotation(-d).eulerAngles.y);

            var parkLamps = Child("Đèn công viên", p);
            foreach (float side in new[] { -1f, 1f })
            {
                var half = Child(side < 0 ? "Nửa công viên phía nam" : "Nửa công viên phía bắc", p);
                float z0 = side < 0 ? ring.yMin + w : a.center.y + promenade / 2, z1 = side < 0 ? a.center.y - promenade / 2 : ring.yMax - w;
                float edgeOfWalk = side < 0 ? z1 : z0;
                var trees = Child("Cây xanh", half); int n = side < 0 ? 0 : 3;
                foreach (float sx in new[] { -1f, 1f })
                {
                    float x0 = sx < 0 ? ring.xMin + w : a.center.x + avenue / 2, x1 = sx < 0 ? a.center.x - avenue / 2 : ring.xMax - w;
                    for (float x = x0 + 2.2f; x <= x1 - 1.5f; x += 5.2f)
                        for (float z = z0 + 2.2f; z <= z1 - 1.5f; z += 5.2f)
                        {
                            if (Mathf.Abs(x - c.x) < plaza / 2 + 1.5f && Mathf.Abs(z - c.z) < plaza / 2 + 1.5f) continue;   // fountain square
                            if (Mathf.Abs(z - edgeOfWalk) < 2.8f || Mathf.Abs(x - (sx < 0 ? x1 : x0)) < 2.2f) continue;    // bench lines
                        {
                            var at = new Vector3(x + Jitter(.8f), Kerb, z + Jitter(.8f));
                            if (n % 5 == 4) CityProp("Prop_Bush_0" + (n % 2 + 1), trees, at, (float)rng.NextDouble() * 360);
                            else Tree("park-tree", trees, at, (float)rng.NextDouble() * 360, n);
                            n++;
                        }
                        }
                    // Flower beds at the outer corners of each lawn.
                    Box(half, "Bồn hoa", new Vector3((sx < 0 ? x0 : x1) + sx * -2.5f, Kerb + .15f, (side < 0 ? z0 : z1) - side * -2), new Vector3(3, .3f, 2), flowers[(int)(sx + side + 3) % 3], true);
                }
                // Benches and lamps along the promenade, facing it; benches along the avenue too.
                var benches = Child("Ghế ngồi", half);
                float bz = edgeOfWalk + side * .7f;
                for (float x = ring.xMin + 3; x <= ring.xMax - 3; x += 5)
                {
                    if (Mathf.Abs(x - c.x) < plaza / 2 + 1) continue;
                    Bench(benches, new Vector3(x, Kerb, bz), side < 0 ? 0 : 180);
                }
                for (float x = ring.xMin + 5.5f; x <= ring.xMax - 5; x += 10)
                    if (Mathf.Abs(x - c.x) > plaza / 2 + 1) StreetLight(parkLamps, new Vector3(x, Kerb, edgeOfWalk + side * .3f), side < 0 ? 180 : 0);
                foreach (float sx in new[] { -1f, 1f })
                    for (float z = (side < 0 ? z0 : c.z + plaza / 2) + 3; z <= (side < 0 ? c.z - plaza / 2 : z1) - 2; z += 6)
                        Bench(benches, new Vector3(c.x + sx * (avenue / 2 + .7f), Kerb, z), sx < 0 ? 90 : 270);
            }
            var corner = new Vector3(a.xMin + 4, Kerb, a.yMax - 1.4f);
            Prop("drink-cart", p, corner, 0, DrinkCartPlaceholder);
            Prop("plastic-chairs", p, corner + new Vector3(4, 0, -1.4f), 0, ChairsPlaceholder);
        }

        // West of the park: Bitexco on the northern half, the cathedral on the southern half, both facing the park.
        static void BitexcoAndCathedral(Transform p, Rect a)
        {
            Pad(p, a, Mat("Gạch quảng trường", new Color(.74f, .71f, .66f)));
            Prop("bitexco", p, new Vector3(a.center.x, Kerb, a.yMax - a.height / 4), 90, BitexcoPlaceholder);
            var c = new Vector3(a.center.x - 1.5f, Kerb, a.yMin + a.height / 4);
            Prop("nha-tho", p, c, 90, CathedralPlaceholder);
            var lawn = Mat("Cỏ công viên", new Color(.36f, .58f, .27f)); var white = Mat("Tượng trắng", new Color(.93f, .93f, .9f));
            Box(p, "Bồn cỏ", new Vector3(a.xMax - 1.6f, Kerb + .1f, c.z), new Vector3(2.4f, .2f, 9), lawn, true);
            Box(p, "Bệ tượng", new Vector3(a.xMax - 1.6f, Kerb + .7f, c.z), new Vector3(1.2f, 1.2f, 1.2f), white, true);
            var statue = GameObject.CreatePrimitive(PrimitiveType.Capsule); statue.name = "Tượng Đức Mẹ (tạm)"; statue.transform.SetParent(p, false);
            statue.transform.position = new Vector3(a.xMax - 1.6f, Kerb + 2.2f, c.z); statue.transform.localScale = new Vector3(.6f, .9f, .6f);
            statue.GetComponent<Renderer>().sharedMaterial = white; Object.DestroyImmediate(statue.GetComponent<Collider>());
            var trees = Child("Cây xanh", p); int n = 0;
            for (float x = a.xMin + 2.5f; x <= a.xMax - 2; x += 5) CityProp("Prop_Tree_0" + (n++ % 8 + 1), trees, new Vector3(x, Kerb, a.center.y), 0, 6.5f);
        }

        // East of the park: the palace faces west over its lawn to the park, behind a low fence with a gate in the middle.
        static void Palace(Transform p, Rect a)
        {
            Pad(p, a, Mat("Cỏ công viên", new Color(.36f, .58f, .27f)));
            Prop("dinh-doc-lap", p, new Vector3(a.center.x + 1, Kerb, a.center.y), 270, PalacePlaceholder);
            var fence = Mat("Hàng rào", new Color(.2f, .22f, .2f));
            float len = a.height / 2 - 4;
            Box(p, "Hàng rào", new Vector3(a.xMin + .4f, Kerb + .6f, a.yMin + len / 2), new Vector3(.12f, 1.2f, len), fence, true);
            Box(p, "Hàng rào", new Vector3(a.xMin + .4f, Kerb + .6f, a.yMax - len / 2), new Vector3(.12f, 1.2f, len), fence, true);
            Box(p, "Lối vào dinh", new Vector3(a.xMin + 2, Kerb + .02f, a.center.y), new Vector3(4, .04f, 8), Mat("Đá xám", new Color(.72f, .72f, .7f)));
            var trees = Child("Cây xanh", p); int n = 0;
            foreach (var z in new[] { a.yMin + 3f, a.yMin + 8f, a.yMax - 8f, a.yMax - 3f })
                for (float x = a.xMin + 3; x <= a.xMax - 2; x += 5) CityProp("Prop_Tree_0" + (n++ % 8 + 1), trees, new Vector3(x, Kerb, z), 0, 7);
        }

        // East of the shop, from the front road northwards: street food, the casino, the tennis court.
        static void EastStrip(Transform p, Rect a)
        {
            Pad(p, a, Mat("Vỉa hè gạch", new Color(.66f, .58f, .52f)));
            Vendors(Child("Hàng rong", p), Rect.MinMaxRect(a.xMin, a.yMin, a.xMax, a.yMin + 10));
            Casino(Child("Casino", p), Rect.MinMaxRect(a.xMin, a.yMin + 10, a.xMax, a.yMin + 22));
            Tennis(Child("Sân tennis", p), Rect.MinMaxRect(a.xMin, a.yMin + 22, a.xMax, a.yMax));
            Prop("electric-pole", p, new Vector3(a.xMax - 1, Kerb, a.yMin + 9), 270, CabinetPlaceholder);
        }

        // Stalls along the front road, facing south across from the park; plastic tables behind them.
        static void Vendors(Transform p, Rect a)
        {
            float z = a.yMin + 1.4f;
            Prop("banh-mi-cart", p, new Vector3(a.xMin + 2.5f, Kerb, z), 180, BanhMiPlaceholder);
            Prop("chalkboard-sign", p, new Vector3(a.xMin + 4.3f, Kerb, z - .5f), 200, ChalkboardPlaceholder);
            var cart = Prop("drink-cart", p, new Vector3(a.xMin + 6.6f, Kerb, z), 180, DrinkCartPlaceholder);
            float top = Bounds(cart).max.y;
            Prop("paper-cup", p, new Vector3(a.xMin + 6.3f, top, z), 0, CupPlaceholder, colliders: false);
            Prop("paper-cup", p, new Vector3(a.xMin + 6.5f, top, z + .15f), 0, CupPlaceholder, colliders: false);
            Prop("phone", p, new Vector3(a.xMin + 6.9f, top, z - .1f), 30, PhonePlaceholder, colliders: false);
            Prop("meat-stall", p, new Vector3(a.xMin + 10.5f, Kerb, z), 180, StallPlaceholder);
            Prop("vietnamese-bed", p, new Vector3(a.xMin + 14.3f, Kerb, z), 180, BedPlaceholder);
            var bikes = Child("Xe máy đậu", p);
            for (int i = 0; i < 3; i++) Motorbike(bikes, new Vector3(a.xMax - 3 + i * .85f, Kerb, z), 180 + Jitter(8));
            Prop("vinfast-vf3", p, new Vector3(a.xMax - 8.5f, Kerb, a.yMin + 2.2f), 90, VinfastPlaceholder);
            // A shaded seating area behind the stalls.
            Prop("plastic-chairs", p, new Vector3(a.center.x - 3, Kerb, a.yMin + 5), 0, ChairsPlaceholder);
            Prop("plastic-chairs", p, new Vector3(a.center.x + 3, Kerb, a.yMin + 7.2f), 0, ChairsPlaceholder);
            var canvas = Mat("Bạt che", new Color(.85f, .2f, .15f));
            foreach (var x in new[] { a.center.x - 3, a.center.x + 3 })
            {
                LocalBoxAt(p, "Dù che", new Vector3(x, 2.6f, a.yMin + 6), new Vector3(3.2f, .06f, 3.2f), canvas);
                LocalBoxAt(p, "Cán dù", new Vector3(x, 1.35f, a.yMin + 6), new Vector3(.06f, 2.5f, .06f), Mat("Kim loại", new Color(.6f, .6f, .62f), .7f));
            }
        }

        // A two-storey casino facing the road between it and the shop, with a gold canopy and a lit sign.
        static void Casino(Transform p, Rect a)
        {
            var red = Mat("Casino đỏ", new Color(.55f, .06f, .08f), .5f); var gold = Mat("Casino vàng", new Color(.95f, .75f, .2f), .8f);
            var dark = Mat("Kính tối", new Color(.12f, .15f, .2f), .7f);
            var c = new Vector3(a.center.x + 1.5f, Kerb, a.center.y);
            Box(p, "Thân casino", c + new Vector3(0, 4.5f, 0), new Vector3(a.width - 5, 9, a.height - 2), red, true);
            Box(p, "Mái casino", c + new Vector3(0, 9.2f, 0), new Vector3(a.width - 4.4f, .4f, a.height - 1.4f), gold);
            float front = a.xMin + 4 - .02f; // west face of the casino body
            Box(p, "Cửa kính", new Vector3(front - .03f, Kerb + 1.6f, c.z), new Vector3(.08f, 3, 5), dark);
            Box(p, "Mái sảnh", new Vector3(front - 1.4f, Kerb + 3.4f, c.z), new Vector3(2.8f, .25f, 7), gold);
            foreach (var dz in new[] { -3.2f, 3.2f }) Box(p, "Cột vàng", new Vector3(front - 2.6f, Kerb + 1.7f, c.z + dz), new Vector3(.3f, 3.4f, .3f), gold);
            foreach (var y in new[] { 5.5f, 7.5f }) Box(p, "Dải đèn", new Vector3(front - .06f, Kerb + y, c.z), new Vector3(.05f, .12f, a.height - 2.5f), Mat("Đèn neon vàng", new Color(1, .85f, .3f), 0, unlit: true));
            Box(p, "Bảng hiệu", new Vector3(front - .15f, Kerb + 6.5f, c.z), new Vector3(.2f, 1.6f, 7), Mat("Bảng hiệu đen", new Color(.05f, .05f, .07f)));
            var sign = Child("Chữ casino", p); sign.position = new Vector3(front - .27f, Kerb + 6.5f, c.z); sign.rotation = Quaternion.Euler(0, 270, 0);
            Text(sign, "CASINO", Vector3.zero, 6.6f, 1.3f, new Color(1, .82f, .25f));
            var lights = Child("Đèn sảnh", p);
            foreach (var dz in new[] { -2.5f, 2.5f })
            {
                var l = Child("Đèn vàng", lights).gameObject.AddComponent<Light>(); l.type = LightType.Point; l.range = 7; l.intensity = 2; l.color = new Color(1, .8f, .45f);
                l.transform.position = new Vector3(front - 1.4f, Kerb + 3.1f, c.z + dz);
            }
        }

        // A compact hard court (about 80% of a doubles court) with lines, net and a chain-link fence.
        static void Tennis(Transform p, Rect a)
        {
            var c = new Vector3(a.center.x, Kerb, a.center.y);
            float L = 19, W = 8.8f, line = .08f;
            Box(p, "Nền sân", c + new Vector3(0, .02f, 0), new Vector3(a.width - 1, .04f, a.height - 1), Mat("Sân xanh lá", new Color(.2f, .45f, .3f)), true);
            Box(p, "Mặt sân", c + new Vector3(0, .045f, 0), new Vector3(L, .01f, W), Mat("Sân xanh dương", new Color(.18f, .35f, .62f)));
            var white = Mat("Vạch trắng", Color.white, 0, unlit: true);
            float y = .055f;
            foreach (var s in new[] { -1f, 1f })
            {
                Box(p, "Vạch biên dọc", c + new Vector3(0, y, s * W / 2), new Vector3(L, .01f, line), white);
                Box(p, "Vạch đánh đơn", c + new Vector3(0, y, s * (W / 2 - 1.1f)), new Vector3(L, .01f, line), white);
                Box(p, "Vạch cuối sân", c + new Vector3(s * L / 2, y, 0), new Vector3(line, .01f, W), white);
                Box(p, "Vạch giao bóng", c + new Vector3(s * 5.1f, y, 0), new Vector3(line, .01f, W - 2.2f), white);
            }
            Box(p, "Vạch giữa", c + new Vector3(0, y, 0), new Vector3(10.2f, .01f, line), white);
            var post = Mat("Thép sơn", new Color(.25f, .27f, .3f), .5f);
            Box(p, "Lưới", c + new Vector3(0, .5f, 0), new Vector3(.03f, .9f, W + .8f), Mat("Lưới", new Color(.1f, .1f, .1f), 0));
            foreach (var s in new[] { -1f, 1f }) Box(p, "Cột lưới", c + new Vector3(0, .55f, s * (W / 2 + .45f)), new Vector3(.08f, 1.1f, .08f), post, true);
            // Fence: posts every 3 m with a see-through mesh panel between them; a gate gap on the road side.
            var mesh = Mat("Lưới rào", new Color(.15f, .3f, .2f, .35f), 0); mesh.SetFloat("_Surface", 1); mesh.SetFloat("_Blend", 0);
            mesh.SetOverrideTag("RenderType", "Transparent"); mesh.renderQueue = 3000; mesh.SetFloat("_ZWrite", 0);
            mesh.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha); mesh.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            mesh.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            Rect f = Rect.MinMaxRect(a.xMin + .6f, a.yMin + .6f, a.xMax - .6f, a.yMax - .6f);
            void Side(Vector3 from, Vector3 to, bool gate)
            {
                float len = (to - from).magnitude; var dir = (to - from) / len; int n = Mathf.CeilToInt(len / 3);
                for (int i = 0; i <= n; i++) Box(p, "Trụ rào", from + dir * (len * i / n) + Vector3.up * 1.6f, new Vector3(.08f, 3.2f, .08f), post);
                var mid = (from + to) / 2 + Vector3.up * 1.6f; var size = new Vector3(Mathf.Abs(dir.x) * len + .02f, 3.2f, Mathf.Abs(dir.z) * len + .02f);
                if (!gate) { Box(p, "Lưới rào", mid, size, mesh, true); return; }
                // Leave a 2 m opening in the middle of this side.
                float part = (len - 2) / 2;
                foreach (var s in new[] { -1f, 1f })
                    Box(p, "Lưới rào", mid + dir * s * (1 + part / 2), new Vector3(Mathf.Abs(dir.x) * part + .02f, 3.2f, Mathf.Abs(dir.z) * part + .02f), mesh, true);
            }
            float fy = Kerb;
            Side(new Vector3(f.xMin, fy, f.yMin), new Vector3(f.xMax, fy, f.yMin), false);
            Side(new Vector3(f.xMin, fy, f.yMax), new Vector3(f.xMax, fy, f.yMax), false);
            Side(new Vector3(f.xMin, fy, f.yMin), new Vector3(f.xMin, fy, f.yMax), true);
            Side(new Vector3(f.xMax, fy, f.yMin), new Vector3(f.xMax, fy, f.yMax), false);
            var board = Child("Biển sân tennis", p); board.position = new Vector3(f.xMin - .05f, Kerb + 3.6f, c.z); board.rotation = Quaternion.Euler(0, 270, 0);
            LocalBox(board, "Bảng", new Vector3(0, 0, -.06f), new Vector3(4.4f, .7f, .08f), Mat("Biển " + "1A5E3A", new Color(.1f, .37f, .23f)));
            Text(board, "SÂN TENNIS", Vector3.zero, 4.2f, .55f, Color.white);
        }

        // West of the shop: Bến Thành Market facing south over a paved forecourt to the road along the park, trees behind it.
        static void BenThanh(Transform p, Rect a)
        {
            Pad(p, a, Mat("Gạch quảng trường", new Color(.74f, .71f, .66f)));
            Prop("cho-ben-thanh", p, new Vector3(a.center.x, Kerb, a.center.y + 4), 180, BenThanhPlaceholder);
            var flowers = new[] { Mat("Hoa đỏ", new Color(.85f, .15f, .2f)), Mat("Hoa vàng", new Color(.98f, .8f, .15f)) };
            foreach (float s in new[] { -1f, 1f })
            {
                Box(p, "Bồn hoa trước chợ", new Vector3(a.center.x + s * 7, Kerb + .15f, a.yMin + 5), new Vector3(6, .3f, 1.8f), flowers[s < 0 ? 0 : 1], true);
                Bench(p, new Vector3(a.center.x + s * 7, Kerb, a.yMin + 3.6f), 180);
            }
            var trees = Child("Cây xanh", p); int n = 1;
            for (float x = a.xMin + 2.5f; x <= a.xMax - 2; x += 5) CityProp("Prop_Tree_0" + (n++ % 8 + 1), trees, new Vector3(x, Kerb, a.yMax - 2.5f), 0, 6.5f);
        }

        // A downloaded tree with only a trunk-sized collider, so people can walk under the canopy.
        static GameObject Tree(string key, Transform parent, Vector3 at, float yaw, int variant, float? height = null)
        {
            var go = Prop(key, parent, at, yaw, t => { var g = Child("tmp", t).gameObject; CityProp("Prop_Tree_0" + (variant % 8 + 1), g.transform, Vector3.zero, 0, 6.5f); return g; }, colliders: false, variant: variant);
            if (height.HasValue)
            {
                var bounds = Bounds(go);
                if (bounds.size.y > .01f) go.transform.localScale *= height.Value / bounds.size.y;
                Settle(go, at);
            }
            var trunk = Child("Thân cây", go.transform).gameObject.AddComponent<CapsuleCollider>();
            trunk.transform.position = at + Vector3.up * 1.5f; trunk.transform.localScale = Vector3.one;
            trunk.radius = .25f / Mathf.Max(.01f, go.transform.lossyScale.x); trunk.height = 3 / Mathf.Max(.01f, go.transform.lossyScale.y);
            return go;
        }

        static GameObject FountainPlaceholder(Transform p, Material stone)
        {
            var g = Child("tmp", p).gameObject; var water = Mat("Nước", new Color(.35f, .6f, .8f), .9f);
            LocalCyl(g.transform, "Bồn đài phun nước", new Vector3(0, .35f, 0), new Vector3(12, .35f, 12), stone, true);
            LocalCyl(g.transform, "Mặt nước", new Vector3(0, .72f, 0), new Vector3(11.2f, .02f, 11.2f), water);
            LocalCyl(g.transform, "Trụ đài", new Vector3(0, 1.8f, 0), new Vector3(1.2f, 1.1f, 1.2f), stone);
            LocalCyl(g.transform, "Bồn tầng trên", new Vector3(0, 3, 0), new Vector3(4.5f, .15f, 4.5f), stone);
            return g;
        }

        static GameObject BenThanhPlaceholder(Transform p)
        {
            var g = Child("tmp", p).gameObject; var wall = Mat("Tường chợ", new Color(.82f, .52f, .2f)); var roof = Mat("Mái ngói đỏ", new Color(.66f, .2f, .15f));
            LocalBox(g.transform, "Thân chợ", new Vector3(0, 3.5f, 0), new Vector3(28, 7, 14), wall, true);
            LocalBox(g.transform, "Mái", new Vector3(0, 7.3f, 0), new Vector3(28.5f, .6f, 14.5f), roof);
            LocalBox(g.transform, "Tháp đồng hồ", new Vector3(0, 8, 6), new Vector3(5, 16, 4), wall);
            LocalCyl(g.transform, "Đồng hồ", new Vector3(0, 12.5f, 8.05f), new Vector3(2.4f, .05f, 2.4f), Mat("Mặt đồng hồ", new Color(.96f, .96f, .93f))).transform.localRotation = Quaternion.Euler(90, 0, 0);
            return g;
        }

        // Lawns with rows of trees, benches and street lights on the blocks the sketch leaves empty.
        static void GreenBlock(Transform p, Rect a)
        {
            Pad(p, a, Mat("Cỏ công viên", new Color(.36f, .58f, .27f)));
            var path = Mat("Lối đi công viên", new Color(.78f, .72f, .62f));
            Box(p, "Lối đi", new Vector3(a.center.x, Kerb + .02f, a.center.y), new Vector3(a.width, .04f, 2), path);
            var trees = Child("Cây xanh", p); int n = rng.Next(8);
            for (float x = a.xMin + 2; x <= a.xMax - 2; x += 4.5f)
                foreach (float z in new[] { a.yMin + 2.5f, a.yMin + 6.5f, a.yMax - 6.5f, a.yMax - 2.5f })
                    CityProp((n % 4 == 3 ? "Prop_Bush_0" + (n % 2 + 1) : "Prop_Tree_0" + (n % 8 + 1)), trees, new Vector3(x + Jitter(.5f), Kerb, z + Jitter(.5f)), (float)rng.NextDouble() * 360, n++ % 4 == 3 ? null : (float?)(5.5f + (float)rng.NextDouble() * 2));
            var benches = Child("Ghế đá", p);
            for (float x = a.xMin + 4; x <= a.xMax - 4; x += 8) { Bench(benches, new Vector3(x, Kerb, a.center.y + 1.6f), 180); Bench(benches, new Vector3(x + 4, Kerb, a.center.y - 1.6f), 0); }
        }

        // Back-to-back rows of shops (clothes and food), facing the roads on both sides, with poles and parked bikes.
        static void ShopRows(Transform p, Rect a)
        {
            Pad(p, a, Mat("Vỉa hè gạch", new Color(.66f, .58f, .52f)));
            Row(p, new Vector3(a.xMin + .3f, Kerb, a.yMax - Forecourt), Vector3.right, Vector3.forward, a.width - .6f, true);
            Row(p, new Vector3(a.xMin + .3f, Kerb, a.yMin + Forecourt), Vector3.right, Vector3.back, a.width - .6f, true);
            Poles(p, new Vector3(a.xMin + 1, Kerb, a.yMax - .9f), Vector3.right, a.width - 2);
            Poles(p, new Vector3(a.xMin + 1, Kerb, a.yMin + .9f), Vector3.right, a.width - 2);
            Prop("electric-pole", p, new Vector3(a.xMax - 2.5f, Kerb, a.yMax - 1.6f), 0, CabinetPlaceholder);
        }

        // A 10-storey apartment block with balconies on its long faces and a name sign on the roof.
        static void ApartmentTower(Transform p, Rect a)
        {
            Pad(p, a, Mat("Gạch quảng trường", new Color(.74f, .71f, .66f)));
            var wall = Mat("Chung cư kem", new Color(.9f, .86f, .76f)); var slab = Mat("Bê tông", new Color(.78f, .77f, .74f));
            var glass = Mat("Kính tối", new Color(.12f, .15f, .2f), .7f); var rail = Mat("Lan can 1", new Color(.9f, .9f, .9f));
            var c = new Vector3(a.center.x, Kerb, a.center.y); float W = 16, D = 12, storey = 3.2f; int floors = 10;
            Box(p, "Thân chung cư", c + new Vector3(0, floors * storey / 2, 0), new Vector3(W, floors * storey, D), wall, true);
            Box(p, "Sảnh", c + new Vector3(0, 1.6f, D / 2 + .05f), new Vector3(5, 3, .1f), glass);
            Box(p, "Mái sảnh", c + new Vector3(0, 3.3f, D / 2 + 1), new Vector3(6, .2f, 2), slab);
            for (int f = 1; f < floors; f++)
                foreach (float s in new[] { -1f, 1f })
                {
                    float y = f * storey;
                    Box(p, "Ban công", c + new Vector3(0, y, s * (D / 2 + .6f)), new Vector3(W - .4f, .15f, 1.2f), slab);
                    Box(p, "Lan can", c + new Vector3(0, y + .55f, s * (D / 2 + 1.15f)), new Vector3(W - .4f, .9f, .05f), rail);
                    Box(p, "Dải cửa kính", c + new Vector3(0, y + 1.3f, s * (D / 2 + .03f)), new Vector3(W - 1.5f, 1.9f, .05f), glass);
                }
            Box(p, "Tum mái", c + new Vector3(0, floors * storey + 1.2f, 0), new Vector3(5, 2.4f, 4), wall);
            var sign = Child("Biển chung cư", p); sign.position = c + new Vector3(0, floors * storey + .9f, D / 2 + .02f);
            LocalBox(sign, "Bảng", new Vector3(0, 0, -.01f), new Vector3(9, 1.1f, .1f), Mat("Biển 1A4D8F", new Color(.1f, .3f, .56f)));
            Text(sign, "CHUNG CƯ SAO VIỆT", new Vector3(0, 0, .05f), 8.6f, .9f, Color.white);
            var parked = Child("Xe VF3 đỗ", p);
            for (int k = 0; k < 3; k++) Prop("vinfast-vf3", parked, new Vector3(a.center.x - 9 + k * 4.6f, Kerb, a.yMin + 1.8f), 90, VinfastPlaceholder);
            var trees = Child("Cây xanh", p); int n = 2;
            foreach (var x in new[] { a.xMin + 1.5f, a.xMax - 1.5f }) for (float z = a.yMin + 2; z <= a.yMax - 2; z += 4.5f) CityProp("Prop_Tree_0" + (n++ % 8 + 1), trees, new Vector3(x, Kerb, z), 0, 6);
        }

        // Street lights every ~10 m along each side of a block that faces a road, just inside the kerb.
        static void RoadLights(Transform p, Rect a)
        {
            var group = Child("Đèn quanh khu " + a.center.ToString("F0"), p);
            const float inside = .35f, spacing = 10;
            void Edge(Vector3 from, Vector3 to, float yaw)
            {
                float len = (to - from).magnitude; int n = Mathf.Max(1, Mathf.RoundToInt(len / spacing));
                for (int i = 0; i < n; i++) StreetLight(group, Vector3.Lerp(from, to, (i + .5f) / n), yaw);
            }
            Edge(new Vector3(a.xMin + 2, Kerb, a.yMax - inside), new Vector3(a.xMax - 2, Kerb, a.yMax - inside), 0);
            Edge(new Vector3(a.xMin + 2, Kerb, a.yMin + inside), new Vector3(a.xMax - 2, Kerb, a.yMin + inside), 180);
            Edge(new Vector3(a.xMin + inside, Kerb, a.yMin + 2), new Vector3(a.xMin + inside, Kerb, a.yMax - 2), 270);
            Edge(new Vector3(a.xMax - inside, Kerb, a.yMin + 2), new Vector3(a.xMax - inside, Kerb, a.yMax - 2), 90);
        }

        // TownTraffic clones its templates for the cars circling the ring road; adding a hidden VF3 puts VF3s in the mix.
        static void RingRoadVf3(Transform p)
        {
            var traffic = Object.FindFirstObjectByType<TownTraffic>(); if (!traffic) return;
            var car = Prop("vinfast-vf3", p, Vector3.zero, 0, VinfastPlaceholder, colliders: false);
            foreach (var c in car.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);
            p.gameObject.SetActive(false);
            traffic.templates = traffic.templates.Where(t => t).Concat(new[] { car.transform }).ToArray();
            traffic.cars = Mathf.Max(traffic.cars, 6);
            EditorUtility.SetDirty(traffic);
        }

        // Motorbikes with low-poly riders for TownMotorbikes to drive round the streets.
        static void Riders(Transform p, int count)
        {
            var bikes = new List<Transform>();
            var shirts = new[] { new Color(.9f, .9f, .9f), new Color(.2f, .4f, .8f), new Color(.85f, .3f, .3f), new Color(.95f, .75f, .2f), new Color(.3f, .6f, .35f) };
            var helmets = new[] { new Color(.9f, .1f, .1f), new Color(.1f, .1f, .1f), new Color(.95f, .95f, .95f), new Color(.2f, .5f, .9f), new Color(.95f, .55f, .1f) };
            for (int i = 0; i < count; i++)
            {
                var bike = Child("Xe máy chạy " + (i + 1), p);
                Motorbike(bike, Vector3.zero, 0, colliders: false);
                var model = bike.GetChild(0); foreach (var c in model.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);
                RiderFigure(model, shirts[i % shirts.Length], helmets[(i * 2 + 1) % helmets.Length], i % 3 == 0, Source("vario") != null);
                bike.gameObject.SetActive(false); // TownMotorbikes switches them on at Start
                bikes.Add(bike);
            }
            var drive = p.gameObject.AddComponent<TownMotorbikes>(); drive.bikes = bikes.ToArray();
        }

        // A seated rider built from boxes: legs to the footrests, hands on the bars, a helmet; optional passenger.
        static void RiderFigure(Transform bike, Color shirt, Color helmet, bool passenger, bool scooterModel = false)
        {
            var cloth = Mat("Áo " + ColorUtility.ToHtmlStringRGB(shirt), shirt); var jeans = Mat("Quần jean", new Color(.2f, .25f, .4f));
            var skin = Mat("Da", new Color(.87f, .68f, .52f)); var hat = Mat("Mũ bảo hiểm " + ColorUtility.ToHtmlStringRGB(helmet), helmet, .6f);
            void Person(Vector3 seat, bool hands)
            {
                Limb(bike, seat + new Vector3(0, .05f, 0), seat + new Vector3(0, .62f, .08f), .38f, .22f, cloth);
                var head = LocalCyl(bike, "Đầu", seat + new Vector3(0, .8f, .1f), new Vector3(.2f, .11f, .22f), skin);
                var lid = GameObject.CreatePrimitive(PrimitiveType.Sphere); lid.name = "Mũ bảo hiểm"; lid.transform.SetParent(bike, false);
                lid.transform.localPosition = seat + new Vector3(0, .9f, .08f); lid.transform.localScale = new Vector3(.27f, .22f, .3f);
                lid.GetComponent<Renderer>().sharedMaterial = hat; Object.DestroyImmediate(lid.GetComponent<Collider>());
                foreach (var s in new[] { -1f, 1f })
                {
                    var hip = seat + new Vector3(s * .1f, 0, 0); var knee = seat + new Vector3(s * .17f, .02f, .42f); var foot = new Vector3(s * .2f, .22f, .38f);
                    Limb(bike, hip, knee, .14f, .14f, jeans); Limb(bike, knee, foot, .12f, .12f, jeans);
                    var shoulder = seat + new Vector3(s * .19f, .55f, .1f);
                    var hand = hands ? new Vector3(s * .3f, 1.05f, .45f) : seat + new Vector3(s * .16f, .25f, .3f);
                    Limb(bike, shoulder, hand, .09f, .09f, hands ? cloth : skin);
                }
            }
            // The Vario's seat is lower and further back than the box bike's.
            Person(scooterModel ? new Vector3(0, .68f, -.3f) : new Vector3(0, .82f, -.15f), true);
            if (passenger) Person(scooterModel ? new Vector3(0, .72f, -.62f) : new Vector3(0, .86f, -.55f), false);
        }

        // A box stretched from a to b (local to parent), w wide and d deep.
        static void Limb(Transform parent, Vector3 a, Vector3 b, float w, float d, Material m)
        {
            var g = LocalBox(parent, "Tay chân", (a + b) / 2, new Vector3(w, d, (b - a).magnitude), m);
            g.transform.localRotation = Quaternion.LookRotation(b - a);
        }

        // Bright sky with drifting low-poly clouds; the day starts mid-morning so the first look is sunny.
        static void Sky(Transform p)
        {
            var skyPath = MatDir + "Bầu trời nắng.mat";
            var sky = AssetDatabase.LoadAssetAtPath<Material>(skyPath);
            if (!sky) { sky = new Material(Shader.Find("Skybox/Procedural")); AssetDatabase.CreateAsset(sky, skyPath); }
            sky.SetColor("_SkyTint", new Color(.42f, .6f, .95f)); sky.SetColor("_GroundColor", new Color(.55f, .55f, .5f));
            sky.SetFloat("_AtmosphereThickness", .85f); sky.SetFloat("_Exposure", 1.3f); sky.SetFloat("_SunSize", .045f);
            EditorUtility.SetDirty(sky);
            RenderSettings.skybox = sky; DynamicGI.UpdateEnvironment();
            var day = Object.FindFirstObjectByType<ShopDay>(); if (day) { day.minutes = 9 * 60; EditorUtility.SetDirty(day); }

            // Unlit, so the undersides stay white instead of shading grey.
            var white = Mat("Mây trắng", new Color(.96f, .97f, 1f), 0, unlit: true);
            for (int i = 0; i < 26; i++)
            {
                var cloud = Child("Mây " + (i + 1), p);
                cloud.position = new Vector3(-250 + (float)rng.NextDouble() * 500, 75 + (float)rng.NextDouble() * 40, -230 + (float)rng.NextDouble() * 460);
                int puffs = 4 + rng.Next(4); float size = 10 + (float)rng.NextDouble() * 12;
                for (int k = 0; k < puffs; k++)
                {
                    var puff = GameObject.CreatePrimitive(PrimitiveType.Sphere); puff.name = "Cụm mây"; puff.transform.SetParent(cloud, false);
                    float s = size * (.6f + (float)rng.NextDouble() * .6f);
                    puff.transform.localPosition = new Vector3((k - puffs / 2f) * size * .55f, (float)rng.NextDouble() * size * .2f, Jitter(size * .35f));
                    puff.transform.localScale = new Vector3(s, s * .45f, s * .8f);
                    var r = puff.GetComponent<Renderer>(); r.sharedMaterial = white; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false;
                    Object.DestroyImmediate(puff.GetComponent<Collider>());
                }
            }
            p.gameObject.AddComponent<CloudDrift>();
        }

        // Tube houses side by side along a frontage; facing is the direction the shopfronts look.
        static void Row(Transform p, Vector3 start, Vector3 along, Vector3 facing, float length, bool bikes)
        {
            float yaw = Quaternion.LookRotation(facing).eulerAngles.y, cursor = 0;
            var row = Child("Dãy nhà", p);
            while (true)
            {
                float w = 3.8f + (float)rng.NextDouble() * 1.6f;
                if (cursor + w > length) { w = length - cursor; if (w < 3) break; }
                var front = start + along * (cursor + w / 2);
                // About half the houses, when they fit, are the downloaded low-poly Vietnamese houses.
                var model = rng.NextDouble() < .5 ? HouseModels.Where(k => Source(k)).OrderBy(_ => rng.Next()).FirstOrDefault() : null;
                float mw = model != null ? NativeWidth(model) : 0;
                if (model != null && cursor + mw <= length)
                {
                    w = mw; front = start + along * (cursor + w / 2);
                    ModelHouse(row, model, front, yaw, facing, w);
                }
                else
                {
                    int floors = new[] { 2, 3, 3, 4, 4, 4, 5, 5, 6 }[rng.Next(9)];
                    TubeHouse(row, front, yaw, w, floors);
                }
                if (bikes) { int count = rng.Next(0, 4); for (int i = 0; i < count; i++) Motorbike(row, front + along * ((i - (count - 1) / 2f) * .85f) + facing * 1.4f, yaw + 180 + Jitter(10)); }
                cursor += w;
            }
        }

        // Their fronts face +z, so the unturned width is x.
        static readonly string[] HouseModels = { "house-2", "house-3", "house-4", "house-5" };
        static readonly Dictionary<string, float> widths = new Dictionary<string, float>();

        // Renderer bounds only exist on instances, so measure each model once on a throwaway copy.
        static float NativeWidth(string key)
        {
            if (widths.TryGetValue(key, out float w)) return w;
            var tmp = (GameObject)PrefabUtility.InstantiatePrefab(Source(key));
            w = Bounds(tmp).size.x; Object.DestroyImmediate(tmp);
            return widths[key] = w;
        }

        // A downloaded house with its front face on the frontage line, plus a Vietnamese shop sign over the ground floor.
        static void ModelHouse(Transform parent, string key, Vector3 front, float yaw, Vector3 facing, float width)
        {
            var go = Prop(key, parent, front, yaw, t => Child("tmp", t).gameObject);
            var b = Bounds(go); float half = Mathf.Abs(Vector3.Dot(b.extents, new Vector3(Mathf.Abs(facing.x), 0, Mathf.Abs(facing.z))));
            go.transform.position -= facing * half;
            // Prop added the collider before the move; shift it with the house.
            var col = parent.Cast<Transform>().LastOrDefault(t => t.name.StartsWith("Va chạm")); if (col) col.position -= facing * half;
            var sign = Child("Biển hiệu " + key, parent); sign.position = front; sign.rotation = Quaternion.Euler(0, yaw, 0);
            var signColor = SignColors[rng.Next(SignColors.Length)];
            LocalBox(sign, "Biển hiệu", new Vector3(0, 2.95f, .12f), new Vector3(width - .4f, .5f, .1f), Mat("Biển " + ColorUtility.ToHtmlStringRGB(signColor), signColor));
            Text(sign, Shops[shopIndex++ % Shops.Length], new Vector3(0, 2.95f, .18f), width - .6f, .36f, signColor.grayscale > .6f ? new Color(.75f, .05f, .05f) : Color.white);
        }

        static readonly Color[] Facades =
        {
            new Color(.96f, .84f, .45f), new Color(.98f, .93f, .78f), new Color(.66f, .85f, .74f), new Color(.95f, .7f, .7f),
            new Color(.62f, .78f, .92f), new Color(.95f, .95f, .93f), new Color(.98f, .78f, .5f), new Color(.8f, .9f, .6f),
        };
        static readonly Color[] SignColors = { new Color(.8f, .1f, .1f), new Color(.1f, .3f, .7f), new Color(.95f, .8f, .1f), new Color(.1f, .55f, .3f), new Color(.95f, .95f, .95f) };

        static void TubeHouse(Transform parent, Vector3 front, float yaw, float width, int floors)
        {
            var h = Child("Nhà ống " + floors + " tầng", parent); h.position = front; h.rotation = Quaternion.Euler(0, yaw, 0);
            float height = floors * Storey;
            int c = rng.Next(Facades.Length);
            var wall = Mat("Tường " + c, Facades[c]);
            var dark = Mat("Kính tối", new Color(.12f, .15f, .2f), .7f);
            var concrete = Mat("Bê tông", new Color(.78f, .77f, .74f));
            var rail = Mat("Lan can " + (c % 3), new[] { new Color(.15f, .3f, .2f), new Color(.9f, .9f, .9f), new Color(.2f, .2f, .22f) }[c % 3]);
            LocalBox(h, "Thân nhà", new Vector3(0, height / 2, -HouseDepth / 2), new Vector3(width - .04f, height, HouseDepth), wall, true);
            // Ground floor: open shopfront or a rolled-down shutter, then the shop sign.
            bool shutter = rng.NextDouble() < .2;
            LocalBox(h, shutter ? "Cửa cuốn" : "Mặt tiền cửa hàng", new Vector3(0, 1.35f, .02f), new Vector3(width - .5f, 2.6f, .06f), shutter ? Mat("Cửa cuốn", new Color(.6f, .62f, .64f), .4f) : dark);
            var signColor = SignColors[rng.Next(SignColors.Length)];
            LocalBox(h, "Biển hiệu", new Vector3(0, 2.82f, .2f), new Vector3(width - .2f, .56f, .12f), Mat("Biển " + ColorUtility.ToHtmlStringRGB(signColor), signColor));
            Text(h, Shops[shopIndex++ % Shops.Length], new Vector3(0, 2.82f, .27f), width - .5f, .4f, signColor.grayscale > .6f ? new Color(.75f, .05f, .05f) : Color.white);
            // Upper floors: balcony slab, railing, glass door; some have an awning or a vertical sign.
            for (int f = 1; f < floors; f++)
            {
                float y = f * Storey;
                LocalBox(h, "Ban công", new Vector3(0, y, .6f), new Vector3(width - .2f, .14f, 1.2f), concrete);
                LocalBox(h, "Lan can", new Vector3(0, y + .55f, 1.17f), new Vector3(width - .2f, .9f, .05f), rail);
                LocalBox(h, "Cửa kính", new Vector3(0, y + 1.3f, .02f), new Vector3(Mathf.Min(width * .6f, 2.4f), 2.1f, .06f), dark);
                if (rng.NextDouble() < .3) LocalBox(h, "Cục lạnh", new Vector3(width / 2 - .55f, y + 2.4f, .25f), new Vector3(.75f, .5f, .3f), Mat("Cục lạnh", new Color(.93f, .93f, .93f)));
                if (rng.NextDouble() < .15) { var aw = LocalBox(h, "Mái che", new Vector3(0, y + 2.75f, 1.05f), new Vector3(width - .2f, .06f, .9f), Mat("Bạt " + c, SignColors[c % SignColors.Length])); aw.transform.localRotation = Quaternion.Euler(18, 0, 0); }
            }
            if (floors >= 4 && rng.NextDouble() < .35)
            {
                var col = SignColors[rng.Next(SignColors.Length)];
                LocalBox(h, "Biển dọc", new Vector3(width / 2 - .25f, Storey + 1.6f, .55f), new Vector3(.1f, 2.6f, .7f), Mat("Biển " + ColorUtility.ToHtmlStringRGB(col), col));
            }
            // Roof: parapet, tin roof over the back half, stainless water tank.
            LocalBox(h, "Lan can mái", new Vector3(0, height + .45f, -.05f), new Vector3(width - .04f, .9f, .1f), wall);
            var tin = LocalBox(h, "Mái tôn", new Vector3(0, height + .9f, -HouseDepth * .62f), new Vector3(width, .06f, HouseDepth * .6f), Mat("Tôn " + (c % 2), c % 2 == 0 ? new Color(.25f, .4f, .65f) : new Color(.65f, .28f, .2f), .5f));
            tin.transform.localRotation = Quaternion.Euler(-8, 0, 0);
            Prop("water-tank", h, h.TransformPoint(new Vector3(width / 2 - .8f, height, -1.4f)), yaw + 90, WaterTankPlaceholder, colliders: false);
        }

        // Concrete poles along a frontage with sagging wires between them and drops to the houses.
        static void Poles(Transform p, Vector3 start, Vector3 along, float length)
        {
            var group = Child("Cột điện và dây", p); var tops = new List<Transform>();
            for (float d = 0; d <= length + .01f; d += Mathf.Max(8, length / Mathf.Max(1, Mathf.Round(length / 10))))
            {
                var pole = Prop("pole", group, start + along * d, Quaternion.LookRotation(along).eulerAngles.y, PolePlaceholder);
                var top = Child("Đầu cột", pole.transform); top.position = start + along * d + Vector3.up * (Bounds(pole).size.y * .85f); tops.Add(top);
            }
            var wire = Mat("Dây điện", new Color(.05f, .05f, .05f), 0, unlit: true);
            var side = Vector3.Cross(Vector3.up, along).normalized;
            for (int i = 0; i + 1 < tops.Count; i++)
                for (int k = 0; k < 4; k++)
                {
                    var off = side * ((k - 1.5f) * .18f) + Vector3.up * (-k * .25f);
                    Wire(group, tops[i].position + off, tops[i + 1].position + off, .5f + k * .25f + (float)rng.NextDouble() * .4f, wire);
                }
            // A tangle of service drops toward the facades.
            foreach (var t in tops)
                for (int k = 0; k < 3; k++)
                    Wire(group, t.position + Vector3.down * (k * .3f), t.position + along * Jitter(4) + side * (rng.NextDouble() < .5 ? -3.5f : 3.5f) + Vector3.down * (1.5f + k * .4f), .3f, wire);
        }

        // ---------- Props and placeholders ----------

        static int lightIndex;
        // Cycles through the light designs in the Low-Poly Street Lights pack.
        static void StreetLight(Transform p, Vector3 at, float yaw)
        {
            var go = Prop("street-light", p, at, yaw, LightPlaceholder, variant: lightIndex++);
            // The pack's lamp heads use the material named "light"; the placeholder's is "Bóng đèn".
            var lamp = go.GetComponentsInChildren<Renderer>().FirstOrDefault(r => r.sharedMaterial && (r.sharedMaterial.name.StartsWith("light") || r.name == "Bóng đèn"));
            var b = lamp ? lamp.bounds : Bounds(go);
            var l = Child("Ánh đèn", go.transform).gameObject.AddComponent<Light>();
            l.transform.position = new Vector3(b.center.x, (lamp ? b.min.y : b.max.y) - .25f, b.center.z);
            l.type = LightType.Point; l.range = 14; l.intensity = 14; l.color = new Color(1, .82f, .55f); l.shadows = LightShadows.None; l.enabled = false;
            nightLights.Add(l); if (lamp) lamps.Add(lamp);
        }

        static void Bench(Transform p, Vector3 at, float yaw) => Prop("bench", p, at, yaw, BenchPlaceholder);

        static GameObject BenchPlaceholder(Transform p)
        {
            var b = Child("tmp", p); var stone = Mat("Đá xám", new Color(.72f, .72f, .7f)); var wood = Mat("Gỗ sáng", new Color(.75f, .6f, .4f));
            LocalBox(b, "Mặt ghế", new Vector3(0, .45f, 0), new Vector3(1.6f, .08f, .45f), wood, true);
            LocalBox(b, "Tựa lưng", new Vector3(0, .75f, -.2f), new Vector3(1.6f, .35f, .06f), wood);
            LocalBox(b, "Chân", new Vector3(-.6f, .22f, 0), new Vector3(.12f, .44f, .4f), stone);
            LocalBox(b, "Chân", new Vector3(.6f, .22f, 0), new Vector3(.12f, .44f, .4f), stone);
            return b.gameObject;
        }

        static void Motorbike(Transform p, Vector3 at, float yaw, bool colliders = true)
        {
            // The Vario model (Models/vario) when it is there; otherwise bikes are built from primitives,
            // because Sketchfab's Supra Fit model is not downloadable.
            var b = Child("Xe máy", p); b.position = at; b.rotation = Quaternion.Euler(0, yaw, 0);
            if (Source("vario")) { Prop("vario", b, at, yaw, t => Child("tmp", t).gameObject, colliders); return; }
            var colors = new[] { new Color(.75f, .1f, .1f), new Color(.1f, .1f, .12f), new Color(.15f, .3f, .7f), new Color(.92f, .92f, .92f), new Color(.5f, .52f, .55f) };
            var col = colors[rng.Next(colors.Length)];
            var paint = Mat("Sơn xe " + ColorUtility.ToHtmlStringRGB(col), col, .6f); var tyre = Mat("Lốp xe", new Color(.06f, .06f, .06f)); var metal = Mat("Kim loại", new Color(.6f, .6f, .62f), .7f);
            foreach (float z in new[] { -.62f, .62f }) { var w = LocalCyl(b, "Bánh xe", new Vector3(0, .28f, z), new Vector3(.56f, .04f, .56f), tyre); w.transform.localRotation = Quaternion.Euler(0, 0, 90); }
            LocalBox(b, "Thân xe", new Vector3(0, .52f, -.05f), new Vector3(.3f, .35f, 1.05f), paint, true);
            LocalBox(b, "Yên xe", new Vector3(0, .76f, -.22f), new Vector3(.3f, .1f, .62f), tyre);
            var fork = LocalBox(b, "Phuộc", new Vector3(0, .68f, .55f), new Vector3(.08f, .6f, .08f), metal); fork.transform.localRotation = Quaternion.Euler(-20, 0, 0);
            LocalBox(b, "Đầu xe", new Vector3(0, .98f, .5f), new Vector3(.3f, .18f, .2f), paint);
            LocalBox(b, "Tay lái", new Vector3(0, 1.05f, .45f), new Vector3(.66f, .035f, .035f), metal);
        }

        static GameObject BitexcoPlaceholder(Transform p)
        {
            var g = Child("tmp", p).gameObject; var glass = Mat("Kính Bitexco", new Color(.5f, .62f, .7f), .85f);
            LocalCyl(g.transform, "Thân tháp", new Vector3(0, 20, 0), new Vector3(11, 20, 11), glass, true);
            LocalCyl(g.transform, "Thân tháp trên", new Vector3(0, 45, 0), new Vector3(8.5f, 5, 8.5f), glass);
            LocalCyl(g.transform, "Chóp", new Vector3(0, 52, 0), new Vector3(6, 2, 6), glass);
            var pad = LocalCyl(g.transform, "Sân đỗ trực thăng", new Vector3(4.5f, 36, 0), new Vector3(7, .25f, 7), Mat("Bê tông", new Color(.78f, .77f, .74f)));
            LocalBox(g.transform, "Chân đế", new Vector3(0, 3, 0), new Vector3(18, 6, 14), glass, true);
            return g;
        }

        static GameObject CathedralPlaceholder(Transform p)
        {
            var g = Child("tmp", p).gameObject; var brick = Mat("Gạch đỏ", new Color(.72f, .32f, .22f)); var roof = Mat("Mái ngói", new Color(.4f, .22f, .18f)); var spire = Mat("Chóp tháp", new Color(.3f, .33f, .35f), .5f);
            LocalBox(g.transform, "Gian chính", new Vector3(0, 7, -3), new Vector3(12, 14, 26), brick, true);
            var r = LocalBox(g.transform, "Mái", new Vector3(0, 15, -3), new Vector3(8.6f, 8.6f, 26), roof); r.transform.localRotation = Quaternion.Euler(0, 0, 45); r.transform.localScale = new Vector3(6.2f, 6.2f, 26);
            foreach (float x in new[] { -4.5f, 4.5f })
            {
                LocalBox(g.transform, "Tháp chuông", new Vector3(x, 11, 10.5f), new Vector3(4.5f, 22, 4.5f), brick, true);
                var s = LocalBox(g.transform, "Chóp tháp", new Vector3(x, 26, 10.5f), new Vector3(2.6f, 8, 2.6f), spire); s.transform.localScale = new Vector3(1.8f, 8, 1.8f); s.transform.localRotation = Quaternion.Euler(0, 45, 0);
            }
            LocalCyl(g.transform, "Cửa sổ hoa hồng", new Vector3(0, 12, 10.05f), new Vector3(3, .05f, 3), Mat("Kính màu", new Color(.25f, .3f, .55f), .8f)).transform.localRotation = Quaternion.Euler(90, 0, 0);
            LocalBox(g.transform, "Cửa chính", new Vector3(0, 2.5f, 10.05f), new Vector3(3, 5, .1f), Mat("Gỗ cửa", new Color(.3f, .18f, .1f)));
            return g;
        }

        static GameObject PalacePlaceholder(Transform p)
        {
            var g = Child("tmp", p).gameObject; var white = Mat("Tường trắng", new Color(.95f, .95f, .92f)); var dark = Mat("Kính tối", new Color(.12f, .15f, .2f), .7f);
            LocalBox(g.transform, "Thân dinh", new Vector3(0, 6, 0), new Vector3(19, 12, 8), white, true);
            LocalBox(g.transform, "Mặt kính", new Vector3(0, 6, 3.6f), new Vector3(17, 10, .2f), dark);
            for (float x = -8.5f; x <= 8.51f; x += .85f) LocalBox(g.transform, "Lam đứng", new Vector3(x, 6, 4.1f), new Vector3(.18f, 10, .5f), white);
            foreach (float y in new[] { 4f, 8f, 12f }) LocalBox(g.transform, "Sàn", new Vector3(0, y, 3.2f), new Vector3(19, .3f, 2.4f), white);
            LocalBox(g.transform, "Mái sảnh", new Vector3(0, 3.2f, 6), new Vector3(7, .4f, 4), white);
            LocalBox(g.transform, "Tầng thượng", new Vector3(0, 13.2f, -1), new Vector3(9, 2.4f, 5), white);
            return g;
        }

        static GameObject WaterTankPlaceholder(Transform p)
        {
            var g = Child("tmp", p).gameObject; var steel = Mat("Inox", new Color(.82f, .83f, .85f), .85f);
            var t = LocalCyl(g.transform, "Bồn", new Vector3(0, .7f, 0), new Vector3(1, .9f, 1), steel); t.transform.localRotation = Quaternion.Euler(0, 0, 90);
            LocalBox(g.transform, "Chân bồn", new Vector3(0, .15f, 0), new Vector3(1.6f, .3f, .9f), Mat("Kim loại", new Color(.6f, .6f, .62f), .7f));
            return g;
        }

        static GameObject VinfastPlaceholder(Transform p)
        {
            var g = Child("tmp", p).gameObject; var paint = Mat("Sơn VF3", new Color(.95f, .75f, .15f), .7f); var tyre = Mat("Lốp xe", new Color(.06f, .06f, .06f));
            LocalBox(g.transform, "Thân xe", new Vector3(0, .7f, 0), new Vector3(1.5f, .8f, 3.1f), paint, true);
            LocalBox(g.transform, "Cabin", new Vector3(0, 1.35f, -.2f), new Vector3(1.4f, .6f, 2), Mat("Kính tối", new Color(.12f, .15f, .2f), .7f));
            foreach (float x in new[] { -.72f, .72f }) foreach (float z in new[] { -1, 1f }) { var w = LocalCyl(g.transform, "Bánh xe", new Vector3(x, .3f, z), new Vector3(.6f, .1f, .6f), tyre); w.transform.localRotation = Quaternion.Euler(0, 0, 90); }
            return g;
        }

        static GameObject CabinetPlaceholder(Transform p)
        {
            var g = Child("tmp", p).gameObject;
            LocalBox(g.transform, "Tủ điện", new Vector3(0, 1.1f, 0), new Vector3(.8f, 2.2f, .6f), Mat("Tủ điện", new Color(.3f, .32f, .3f)), true);
            return g;
        }

        static GameObject PolePlaceholder(Transform p)
        {
            var g = Child("tmp", p).gameObject; var concrete = Mat("Bê tông", new Color(.78f, .77f, .74f));
            LocalBox(g.transform, "Thân cột", new Vector3(0, 4.25f, 0), new Vector3(.28f, 8.5f, .28f), concrete, true);
            LocalBox(g.transform, "Xà ngang", new Vector3(0, 7.6f, 0), new Vector3(1.4f, .12f, .12f), concrete).transform.localRotation = Quaternion.Euler(0, 90, 0);
            LocalBox(g.transform, "Hộp điện", new Vector3(0, 3, .2f), new Vector3(.4f, .5f, .2f), Mat("Hộp điện", new Color(.85f, .85f, .82f)));
            return g;
        }

        static GameObject LightPlaceholder(Transform p)
        {
            var g = Child("tmp", p).gameObject; var metal = Mat("Thép sơn", new Color(.25f, .27f, .3f), .5f);
            LocalBox(g.transform, "Cột đèn", new Vector3(0, 3, 0), new Vector3(.14f, 6, .14f), metal, true);
            LocalBox(g.transform, "Cần đèn", new Vector3(0, 5.9f, .6f), new Vector3(.08f, .08f, 1.2f), metal);
            LocalBox(g.transform, "Bóng đèn", new Vector3(0, 5.8f, 1.15f), new Vector3(.3f, .12f, .5f), Mat("Đèn vàng", new Color(1, .9f, .6f), .5f));
            return g;
        }

        static GameObject DrinkCartPlaceholder(Transform p)
        {
            var g = Child("tmp", p).gameObject; var steel = Mat("Inox", new Color(.82f, .83f, .85f), .85f);
            LocalBox(g.transform, "Thùng xe", new Vector3(0, .6f, 0), new Vector3(1.6f, .9f, .7f), steel, true);
            LocalBox(g.transform, "Tủ kính", new Vector3(0, 1.25f, 0), new Vector3(1.4f, .4f, .6f), Mat("Kính trong", new Color(.7f, .85f, .9f), .9f));
            Text(g.transform, "NƯỚC MÍA - NƯỚC NGỌT", new Vector3(0, .65f, .36f), 1.5f, .3f, new Color(.8f, .1f, .1f));
            return g;
        }

        static GameObject BanhMiPlaceholder(Transform p)
        {
            var g = Child("tmp", p).gameObject;
            LocalBox(g.transform, "Thùng xe", new Vector3(0, .6f, 0), new Vector3(1.6f, .9f, .7f), Mat("Gỗ cửa", new Color(.3f, .18f, .1f)), true);
            LocalBox(g.transform, "Tủ kính", new Vector3(0, 1.35f, 0), new Vector3(1.5f, .6f, .65f), Mat("Kính trong", new Color(.7f, .85f, .9f), .9f));
            LocalBox(g.transform, "Biển", new Vector3(0, 1.35f, .34f), new Vector3(1.5f, .25f, .02f), Mat("Biển vàng", new Color(.95f, .8f, .1f)));
            Text(g.transform, "BÁNH MÌ", new Vector3(0, 1.35f, .36f), 1.4f, .25f, new Color(.8f, .1f, .1f));
            return g;
        }

        static GameObject ChairsPlaceholder(Transform p)
        {
            var g = Child("tmp", p).gameObject; var red = Mat("Nhựa đỏ", new Color(.85f, .12f, .1f)); var blue = Mat("Nhựa xanh", new Color(.15f, .35f, .75f));
            LocalBox(g.transform, "Bàn nhựa", new Vector3(0, .32f, 0), new Vector3(.8f, .64f, .6f), blue, true);
            foreach (var off in new[] { new Vector3(-.7f, 0, 0), new Vector3(.7f, 0, 0), new Vector3(0, 0, -.6f), new Vector3(0, 0, .6f) })
                LocalBox(g.transform, "Ghế đẩu", off + new Vector3(0, .2f, 0), new Vector3(.3f, .4f, .3f), red);
            return g;
        }

        static GameObject StallPlaceholder(Transform p)
        {
            var g = Child("tmp", p).gameObject;
            LocalBox(g.transform, "Sạp", new Vector3(0, .45f, 0), new Vector3(2.2f, .9f, 1), Mat("Gỗ cửa", new Color(.3f, .18f, .1f)), true);
            LocalBox(g.transform, "Thớt", new Vector3(0, .93f, 0), new Vector3(1.8f, .06f, .8f), Mat("Gỗ sáng", new Color(.75f, .6f, .4f)));
            LocalBox(g.transform, "Dù che", new Vector3(0, 2.3f, 0), new Vector3(2.6f, .05f, 1.8f), Mat("Bạt sọc", new Color(.2f, .45f, .8f)));
            LocalBox(g.transform, "Cột dù", new Vector3(-1.1f, 1.4f, -.4f), new Vector3(.05f, 1.8f, .05f), Mat("Kim loại", new Color(.6f, .6f, .62f), .7f));
            return g;
        }

        static GameObject BedPlaceholder(Transform p)
        {
            var g = Child("tmp", p).gameObject; var wood = Mat("Gỗ sáng", new Color(.75f, .6f, .4f));
            LocalBox(g.transform, "Mặt phản", new Vector3(0, .45f, 0), new Vector3(1.9f, .08f, 1.2f), wood, true);
            foreach (float x in new[] { -.85f, .85f }) foreach (float z in new[] { -.5f, .5f }) LocalBox(g.transform, "Chân", new Vector3(x, .2f, z), new Vector3(.08f, .42f, .08f), wood);
            return g;
        }

        static GameObject ChalkboardPlaceholder(Transform p)
        {
            var g = Child("tmp", p).gameObject;
            var b = LocalBox(g.transform, "Bảng", new Vector3(0, .55f, 0), new Vector3(.6f, 1, .05f), Mat("Bảng đen", new Color(.1f, .12f, .1f)), true); b.transform.localRotation = Quaternion.Euler(-10, 0, 0);
            Text(g.transform, "BÁNH MÌ\n15K", new Vector3(0, .6f, .05f), .5f, .6f, Color.white);
            return g;
        }

        static GameObject CupPlaceholder(Transform p) { var g = Child("tmp", p).gameObject; LocalCyl(g.transform, "Ly", new Vector3(0, .06f, 0), new Vector3(.07f, .06f, .07f), Mat("Giấy trắng", Color.white)); return g; }
        static GameObject PhonePlaceholder(Transform p) { var g = Child("tmp", p).gameObject; LocalBox(g.transform, "Điện thoại", new Vector3(0, .005f, 0), new Vector3(.07f, .01f, .15f), Mat("Kính tối", new Color(.12f, .15f, .2f), .7f)); return g; }

        // ---------- Model loading ----------

        static readonly string[] Extensions = { ".prefab", ".glb", ".gltf", ".fbx", ".obj" };

        static GameObject Source(string key)
        {
            string dir = ModelDir + key;
            if (!Directory.Exists(dir)) return null;
            foreach (var file in Directory.GetFiles(dir, "*", SearchOption.AllDirectories)
                         .Select(f => f.Replace('\\', '/'))
                         .Where(f => Extensions.Contains(Path.GetExtension(f).ToLowerInvariant()))
                         .OrderBy(f => Array.IndexOf(Extensions, Path.GetExtension(f).ToLowerInvariant())).ThenBy(f => f.Length))
            {
                var go = AssetDatabase.LoadAssetAtPath<GameObject>(file);
                if (go && go.GetComponentsInChildren<Renderer>(true).Length > 0) return go;
            }
            return null;
        }

        // Places the model for key (scaled to the slot's size, base on the floor point) or the placeholder.
        static GameObject Prop(string key, Transform parent, Vector3 floor, float yaw, Func<Transform, GameObject> placeholder, bool colliders = true, int variant = 0)
        {
            var slot = Slots[key]; var source = Source(key);
            used.TryGetValue(key, out int count);
            if (source && Budget.TryGetValue(key, out int max) && count >= max) source = null;
            GameObject go;
            if (source)
            {
                used[key] = count + 1;
                var holder = Child(slot.title, parent);
                var model = (GameObject)PrefabUtility.InstantiatePrefab(source, holder);
                foreach (var r in model.GetComponentsInChildren<Renderer>(true)) { r.sharedMaterials = r.sharedMaterials.Select(NeighborhoodSceneBuilder.ConvertMaterial).ToArray(); r.lightmapIndex = -1; }
                foreach (var c in model.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);
                if (slot.variant) PickVariant(model, variant);
                if (slot.hide != null) foreach (var t in model.GetComponentsInChildren<Transform>(true).Where(t => slot.hide.Contains(t.name))) t.gameObject.SetActive(false);
                model.transform.localRotation = Quaternion.Euler(0, slot.yaw, 0) * model.transform.localRotation;
                if (key == "vario") StraightenWheels(model);
                var b = Bounds(model); float measure = slot.fit == Fit.Height ? b.size.y : Mathf.Max(b.size.x, b.size.z);
                if (slot.fit != Fit.Native && measure > 1e-4f) holder.localScale = Vector3.one * (slot.size / measure);
                holder.rotation = Quaternion.Euler(0, yaw, 0);
                go = holder.gameObject;
            }
            else
            {
                go = placeholder(parent); go.name = slot.title + " (tạm - chờ model " + key + ")";
                go.transform.rotation = Quaternion.Euler(0, yaw, 0);
            }
            Settle(go, floor);
            if (source && colliders)
            {
                // A world-aligned box keeps the player and customers out of large imported meshes.
                var b = Bounds(go); var box = Child("Va chạm " + slot.title, parent).gameObject.AddComponent<BoxCollider>();
                box.transform.position = b.center; box.size = b.size;
            }
            return go;
        }

        // The Vario's wheel meshes are not modelled square to the bike: the front one is turned about 34° off the bike's
        // axle line and the rear one 5°, so spinning them about the bike's axle makes them wobble. Each wheel is rotated
        // about its own centre until its axle runs along the model's x axis; it then spins as a clean circle.
        static void StraightenWheels(GameObject model)
        {
            foreach (var wheel in model.GetComponentsInChildren<Transform>(true).Where(t => t.name.StartsWith("wheel") && t.parent && !t.parent.name.StartsWith("wheel")).ToArray())
            {
                var pts = new List<Vector3>();
                foreach (var mf in wheel.GetComponentsInChildren<MeshFilter>(true))
                    if (mf.sharedMesh) foreach (var v in mf.sharedMesh.vertices) pts.Add(mf.transform.TransformPoint(v));
                if (pts.Count < 16) continue;
                var c = Vector3.zero; foreach (var q in pts) c += q; c /= pts.Count;
                var axle = WheelAxle(pts, c);
                if (Vector3.Dot(axle, model.transform.right) < 0) axle = -axle;
                Quaternion.FromToRotation(axle, model.transform.right).ToAngleAxis(out float angle, out Vector3 about);
                if (angle > .01f && angle < 90) wheel.RotateAround(c, about, angle);
            }
        }

        // A wheel is a flat ring: the two largest spreads of its vertices lie in the wheel's plane, so the axle is their cross product.
        static Vector3 WheelAxle(List<Vector3> pts, Vector3 c)
        {
            var m = new float[3, 3];
            foreach (var p in pts) { var d = p - c; for (int i = 0; i < 3; i++) for (int j = 0; j < 3; j++) m[i, j] += d[i] * d[j]; }
            Vector3 Mul(float[,] a, Vector3 v) => new Vector3(a[0, 0] * v.x + a[0, 1] * v.y + a[0, 2] * v.z, a[1, 0] * v.x + a[1, 1] * v.y + a[1, 2] * v.z, a[2, 0] * v.x + a[2, 1] * v.y + a[2, 2] * v.z);
            var v1 = new Vector3(1, .3f, .2f).normalized; for (int k = 0; k < 100; k++) v1 = Mul(m, v1).normalized;
            float l1 = Vector3.Dot(v1, Mul(m, v1));
            var m2 = (float[,])m.Clone(); for (int i = 0; i < 3; i++) for (int j = 0; j < 3; j++) m2[i, j] -= l1 * v1[i] * v1[j];
            var v2 = new Vector3(.2f, 1, .5f); v2 = (v2 - v1 * Vector3.Dot(v2, v1)).normalized;
            for (int k = 0; k < 100; k++) { v2 = Mul(m2, v2); v2 = (v2 - v1 * Vector3.Dot(v2, v1)).normalized; }
            return Vector3.Cross(v1, v2).normalized;
        }

        // Packs of several variants (street lights, menu boards) keep one item, chosen by index, below the single-child chain.
        static void PickVariant(GameObject model, int index)
        {
            var t = model.transform; while (t.childCount == 1) t = t.GetChild(0);
            var options = t.Cast<Transform>().Where(c => c.GetComponentsInChildren<Renderer>(true).Length > 0).ToList();
            if (options.Count == 0) return;
            var keep = options[Mathf.Abs(index) % options.Count];
            foreach (var c in options) if (c != keep) c.gameObject.SetActive(false);
        }

        // ---------- Helpers ----------

        static Bounds Bounds(GameObject go)
        {
            var rs = go.GetComponentsInChildren<Renderer>().Where(r => r.enabled && !(r is ParticleSystemRenderer)).ToArray();
            if (rs.Length == 0) return new Bounds(go.transform.position, Vector3.zero);
            var b = rs[0].bounds; foreach (var r in rs.Skip(1)) b.Encapsulate(r.bounds); return b;
        }
        static void Settle(GameObject go, Vector3 floor) { var b = Bounds(go); go.transform.position += floor - new Vector3(b.center.x, b.min.y, b.center.z); }
        static float Jitter(float range) => ((float)rng.NextDouble() * 2 - 1) * range;
        static Transform Child(string name, Transform parent) { var t = new GameObject(name).transform; t.SetParent(parent, false); return t; }

        static void Pad(Transform p, Rect a, Material m) => Box(p, "Nền", new Vector3(a.center.x, Kerb - .05f, a.center.y), new Vector3(a.width, .1f, a.height), m, true);

        static GameObject Box(Transform p, string name, Vector3 worldCenter, Vector3 size, Material m, bool collider = false)
        {
            var g = GameObject.CreatePrimitive(PrimitiveType.Cube); g.name = name; g.transform.SetParent(p, false);
            g.transform.position = worldCenter; g.transform.localScale = size; g.GetComponent<Renderer>().sharedMaterial = m;
            if (!collider) Object.DestroyImmediate(g.GetComponent<Collider>()); return g;
        }
        static GameObject Cyl(Transform p, string name, Vector3 worldCenter, Vector3 scale, Material m, bool collider = false)
        {
            var g = GameObject.CreatePrimitive(PrimitiveType.Cylinder); g.name = name; g.transform.SetParent(p, false);
            g.transform.position = worldCenter; g.transform.localScale = scale; g.GetComponent<Renderer>().sharedMaterial = m;
            if (!collider) Object.DestroyImmediate(g.GetComponent<Collider>()); else { Object.DestroyImmediate(g.GetComponent<Collider>()); g.AddComponent<BoxCollider>(); }
            return g;
        }
        static GameObject LocalBoxAt(Transform p, string name, Vector3 world, Vector3 size, Material m) => Box(p, name, world, size, m);

        static GameObject LocalBox(Transform p, string name, Vector3 local, Vector3 size, Material m, bool collider = false)
        {
            var g = GameObject.CreatePrimitive(PrimitiveType.Cube); g.name = name; g.transform.SetParent(p, false);
            g.transform.localPosition = local; g.transform.localScale = size; g.GetComponent<Renderer>().sharedMaterial = m;
            if (!collider) Object.DestroyImmediate(g.GetComponent<Collider>()); return g;
        }
        static GameObject LocalCyl(Transform p, string name, Vector3 local, Vector3 scale, Material m, bool collider = false)
        {
            var g = GameObject.CreatePrimitive(PrimitiveType.Cylinder); g.name = name; g.transform.SetParent(p, false);
            g.transform.localPosition = local; g.transform.localScale = scale; g.GetComponent<Renderer>().sharedMaterial = m;
            Object.DestroyImmediate(g.GetComponent<Collider>()); if (collider) g.AddComponent<BoxCollider>();
            return g;
        }

        // Shop-sign text on the +z face of its parent.
        static void Text(Transform parent, string text, Vector3 local, float width, float height, Color color)
        {
            // Adding TextMeshPro swaps the Transform for a RectTransform, so position it afterwards.
            var tmp = Child("Chữ / " + text.Replace('\n', ' '), parent).gameObject.AddComponent<TextMeshPro>(); if (font) tmp.font = font;
            var t = tmp.rectTransform; t.localPosition = local; t.localRotation = Quaternion.Euler(0, 180, 0);
            tmp.text = text; tmp.color = color; tmp.fontStyle = FontStyles.Bold; tmp.alignment = TextAlignmentOptions.Center;
            tmp.enableAutoSizing = true; tmp.fontSizeMin = .5f; tmp.fontSizeMax = 40; tmp.textWrappingMode = TextWrappingModes.NoWrap;
            t.sizeDelta = new Vector2(width * 8, height * 8); t.localScale = Vector3.one * .125f;
        }

        static void Wire(Transform p, Vector3 a, Vector3 b, float sag, Material m)
        {
            var line = new GameObject("Dây điện").AddComponent<LineRenderer>(); line.transform.SetParent(p, false);
            line.useWorldSpace = true; line.sharedMaterial = m; line.widthMultiplier = .03f; line.numCapVertices = 0;
            line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; line.receiveShadows = false;
            const int n = 10; line.positionCount = n + 1;
            for (int i = 0; i <= n; i++) { float t = i / (float)n; line.SetPosition(i, Vector3.Lerp(a, b, t) + Vector3.down * (sag * 4 * t * (1 - t))); }
        }

        static GameObject CityProp(string prefab, Transform parent, Vector3 floor, float yaw, float? height = null)
        {
            if (prefab.StartsWith("Prop_Tree_") && Source("park-tree"))
            {
                int variant;
                int.TryParse(prefab.Substring("Prop_Tree_".Length), out variant);
                return Tree("park-tree", parent, floor, yaw, variant, height);
            }
            var source = AssetDatabase.LoadAssetAtPath<GameObject>(City + prefab + ".prefab"); if (!source) return null;
            var go = (GameObject)PrefabUtility.InstantiatePrefab(source, parent); go.transform.rotation = Quaternion.Euler(0, yaw, 0);
            foreach (var r in go.GetComponentsInChildren<Renderer>(true)) { r.sharedMaterials = r.sharedMaterials.Select(NeighborhoodSceneBuilder.ConvertMaterial).ToArray(); r.lightmapIndex = -1; }
            if (height.HasValue) { var b = Bounds(go); if (b.size.y > .01f) go.transform.localScale *= height.Value / b.size.y; }
            Settle(go, floor); return go;
        }

        static Material Mat(string name, Color color, float smooth = .15f, bool unlit = false)
        {
            if (mats.TryGetValue(name, out var cached) && cached) return cached;
            string file = MatDir + string.Concat(name.Select(ch => Path.GetInvalidFileNameChars().Contains(ch) ? '_' : ch)) + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(file);
            if (!m)
            {
                m = new Material(Shader.Find(unlit ? "Universal Render Pipeline/Unlit" : "Universal Render Pipeline/Lit")) { name = name };
                m.SetColor("_BaseColor", color); if (!unlit) m.SetFloat("_Smoothness", smooth);
                AssetDatabase.CreateAsset(m, file);
            }
            return mats[name] = m;
        }
    }
}
