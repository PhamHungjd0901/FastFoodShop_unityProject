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
    // The shop keeps its block in the middle of the 3×3 grid, so the sketch is laid around it:
    //   middle row: Bitexco (west) · the shop · street food, casino and tennis court (east)
    //   south row:  cathedral (west) · park in front of the shop · Independence Palace (east)
    //   beyond the south road: tube houses and shops (west half) and an apartment block (east half)
    //   north row (empty on the sketch): trees and street lights.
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
            S("nha-tho", "Nhà thờ Đức Bà", Fit.Footprint, 17),
            // Its sky backdrop, 158 m roundabout garden and ground discs are hidden so only the palace is placed.
            S("dinh-doc-lap", "Dinh Độc Lập", Fit.Footprint, 19, hide: new[] { "Object_33", "Object_9", "Object_10", "Object_11" }),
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
            "PHỞ HÀ NỘI", "CƠM TẤM SÀI GÒN", "TẠP HÓA MINH ANH", "BÁNH MÌ CÔ BA", "CÀ PHÊ VỢT", "SỬA XE MÁY",
            "NHÀ THUỐC TÂM AN", "TIỆM VÀNG KIM PHÁT", "TRÀ SỮA", "HỦ TIẾU NAM VANG", "BÚN BÒ HUẾ", "SIM SỐ ĐẸP",
            "LÀM TÓC - GỘI ĐẦU", "KHÁCH SẠN SAO MAI", "QUÁN NHẬU 79", "PHOTO - IN ẤN", "ỐC ĐÊM", "BÁNH CANH CUA",
            "GẠO - NƯỚC MẮM", "NHÀ SÁCH", "XÔI GÀ", "CHÈ BA MIỀN", "KARAOKE", "BÚN THỊT NƯỚNG",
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
            var town = expansion.transform.Cast<Transform>().FirstOrDefault(t => t.name == TownStreetBuilder.RootName);
            if (!town) throw new InvalidOperationException("Run Fast Food Prototype > Build Town Street Grid first.");
            // The town's US-style blocks and skyline are switched off, not deleted, so they can be compared or restored.
            foreach (var path in new[] { "Blocks", "Map edge/Skyline" }) { var t = town.Find(path); if (t) t.gameObject.SetActive(false); }
            foreach (var old in expansion.transform.Cast<Transform>().Where(t => t.name == RootName).ToArray()) Object.DestroyImmediate(old.gameObject);

            Directory.CreateDirectory(MatDir); Directory.CreateDirectory(ModelDir); AssetDatabase.Refresh();
            font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
            rng = new System.Random(1975); used.Clear(); shopIndex = 0; lightIndex = 0;
            root = Child(RootName, expansion.transform);

            float[] X = TownGrid.RoadX, Z = TownGrid.RoadZ;
            Rect Block(int col, int row) => Rect.MinMaxRect(X[col] + HalfRoad, Z[row] + HalfRoad, X[col + 1] - HalfRoad, Z[row + 1] - HalfRoad);

            Bitexco(Child("Bitexco", root), Block(0, 1));
            Cathedral(Child("Nhà thờ Đức Bà", root), Block(0, 0));
            Park(Child("Công viên cây xanh", root), Block(1, 0));
            Palace(Child("Dinh Độc Lập", root), Block(2, 0));
            EastStrip(Child("Hàng rong - Casino - Sân tennis", root), Block(2, 1));
            var green = Child("Cây xanh phía bắc", root);
            for (int c = 0; c < 3; c++) GreenBlock(Child("Khu cây xanh " + "ABC"[c] + "3", green), Block(c, 2));
            SouthStreet(Child("Khu phố nhà - cửa hàng & chung cư", root), town, X[0] - HalfRoad, X[3] + HalfRoad, Z[0] - HalfRoad);
            Skyline(Child("Cao ốc xa", root), X[0] - HalfRoad, X[3] + HalfRoad, Z[0] - HalfRoad, Z[3] + HalfRoad);
            Riders(Child("Xe máy chạy quanh phố", root), 10);
            Sky(Child("Bầu trời / Mây", root));

            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene()); EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
            var missing = Slots.Keys.Where(k => !Source(k)).ToArray();
            Debug.Log($"District 1 built in {ScenePath}. Models found: {Slots.Count - missing.Length}/{Slots.Count}." +
                      (missing.Length > 0 ? " Placeholders for: " + string.Join(", ", missing) : ""));
        }

        // ---------- Areas ----------

        static void Park(Transform p, Rect a)
        {
            Pad(p, a, Mat("Cỏ công viên", new Color(.36f, .58f, .27f)));
            var path = Mat("Lối đi công viên", new Color(.78f, .72f, .62f));
            // Paths: a ring just inside the edge plus a cross through the middle.
            float w = 2f, inset = 2.2f;
            Rect ring = Rect.MinMaxRect(a.xMin + inset, a.yMin + inset, a.xMax - inset, a.yMax - inset);
            Box(p, "Lối đi", new Vector3(ring.center.x, Kerb + .02f, ring.yMin), new Vector3(ring.width + w, .04f, w), path);
            Box(p, "Lối đi", new Vector3(ring.center.x, Kerb + .02f, ring.yMax), new Vector3(ring.width + w, .04f, w), path);
            Box(p, "Lối đi", new Vector3(ring.xMin, Kerb + .02f, ring.center.y), new Vector3(w, .04f, ring.height + w), path);
            Box(p, "Lối đi", new Vector3(ring.xMax, Kerb + .02f, ring.center.y), new Vector3(w, .04f, ring.height + w), path);
            Box(p, "Lối đi", new Vector3(a.center.x, Kerb + .02f, a.center.y), new Vector3(a.width, .04f, w), path);
            Box(p, "Lối đi", new Vector3(a.center.x, Kerb + .02f, a.center.y), new Vector3(w, .04f, a.height), path);
            // Fountain at the crossing.
            var stone = Mat("Đá xám", new Color(.72f, .72f, .7f));
            Cyl(p, "Đài phun nước", new Vector3(a.center.x, Kerb + .25f, a.center.y), new Vector3(5, .25f, 5), stone, true);
            Cyl(p, "Mặt nước", new Vector3(a.center.x, Kerb + .52f, a.center.y), new Vector3(4.4f, .02f, 4.4f), Mat("Nước", new Color(.35f, .6f, .8f), .9f));
            Cyl(p, "Trụ đài", new Vector3(a.center.x, Kerb + 1.2f, a.center.y), new Vector3(.6f, .7f, .6f), stone);
            // Trees fill the four lawns between the paths; benches face the cross paths.
            var trees = Child("Cây xanh", p); int n = 0;
            foreach (float qx in new[] { -1f, 1f }) foreach (float qz in new[] { -1f, 1f })
            {
                Rect lawn = Rect.MinMaxRect(qx < 0 ? ring.xMin + w : a.center.x + w, qz < 0 ? ring.yMin + w : a.center.y + w, qx < 0 ? a.center.x - w : ring.xMax - w, qz < 0 ? a.center.y - w : ring.yMax - w);
                for (float x = lawn.xMin + 1.5f; x <= lawn.xMax - 1f; x += 4.5f)
                    for (float z = lawn.yMin + 1.2f; z <= lawn.yMax - 1f; z += 4f)
                        if (Vector2.Distance(new Vector2(x, z), a.center) > 4.5f)
                            CityProp(n % 3 == 2 ? "Prop_Bush_0" + (n % 2 + 1) : "Prop_Tree_0" + (n % 8 + 1), trees, new Vector3(x + Jitter(.6f), Kerb, z + Jitter(.6f)), (float)rng.NextDouble() * 360, n++ % 3 == 2 ? null : (float?)6.5f);
            }
            var benches = Child("Ghế đá", p);
            foreach (float s in new[] { -1f, 1f })
            {
                Bench(benches, new Vector3(a.center.x + s * 7, Kerb, a.center.y + 1.6f), 180);
                Bench(benches, new Vector3(a.center.x + s * 7, Kerb, a.center.y - 1.6f), 0);
                Bench(benches, new Vector3(a.center.x + 1.6f, Kerb, a.center.y + s * 5.5f), 270);
            }
            // Street lights around the park, a drink seller at the south-west corner.
            var lights = Child("Đèn đường", p);
            for (float x = a.xMin + 1; x <= a.xMax - 1; x += 10) { StreetLight(lights, new Vector3(x, Kerb, a.yMin + .5f), 180); StreetLight(lights, new Vector3(x, Kerb, a.yMax - .5f), 0); }
            for (float z = a.yMin + 6; z <= a.yMax - 6; z += 10) { StreetLight(lights, new Vector3(a.xMin + .5f, Kerb, z), 270); StreetLight(lights, new Vector3(a.xMax - .5f, Kerb, z), 90); }
            var corner = new Vector3(a.xMin + 3.5f, Kerb, a.yMin + 1.2f);
            Prop("drink-cart", p, corner, 180, DrinkCartPlaceholder);
            Prop("plastic-chairs", p, corner + new Vector3(3, 0, .6f), 0, ChairsPlaceholder);
        }

        static void Bitexco(Transform p, Rect a)
        {
            Pad(p, a, Mat("Gạch quảng trường", new Color(.74f, .71f, .66f)));
            Prop("bitexco", p, new Vector3(a.center.x, Kerb, a.center.y), 90, BitexcoPlaceholder);
            Planters(p, a);
        }

        static void Cathedral(Transform p, Rect a)
        {
            Pad(p, a, Mat("Gạch quảng trường", new Color(.74f, .71f, .66f)));
            // The facade faces east, across the road to the park, with a lawn and the statue on the forecourt.
            Prop("nha-tho", p, new Vector3(a.center.x - 1.2f, Kerb, a.center.y), 90, CathedralPlaceholder);
            var lawn = Mat("Cỏ công viên", new Color(.36f, .58f, .27f));
            Box(p, "Bồn cỏ", new Vector3(a.xMax - 1.4f, Kerb + .1f, a.center.y), new Vector3(2f, .2f, 7), lawn, true);
            var white = Mat("Tượng trắng", new Color(.93f, .93f, .9f));
            Box(p, "Bệ tượng", new Vector3(a.xMax - 1.4f, Kerb + .7f, a.center.y), new Vector3(1.1f, 1.2f, 1.1f), white, true);
            var statue = GameObject.CreatePrimitive(PrimitiveType.Capsule); statue.name = "Tượng Đức Mẹ (tạm)"; statue.transform.SetParent(p, false);
            statue.transform.position = new Vector3(a.xMax - 1.4f, Kerb + 2.2f, a.center.y); statue.transform.localScale = new Vector3(.55f, .9f, .55f);
            statue.GetComponent<Renderer>().sharedMaterial = white; Object.DestroyImmediate(statue.GetComponent<Collider>());
            var lights = Child("Đèn đường", p);
            StreetLight(lights, new Vector3(a.xMax - .5f, Kerb, a.yMin + 2), 90); StreetLight(lights, new Vector3(a.xMax - .5f, Kerb, a.yMax - 2), 90);
        }

        static void Palace(Transform p, Rect a)
        {
            Pad(p, a, Mat("Cỏ công viên", new Color(.36f, .58f, .27f)));
            var stone = Mat("Đá xám", new Color(.72f, .72f, .7f));
            // Driveway from the west gate to the palace, which faces the park.
            Box(p, "Đường vào", new Vector3(a.xMin + 3, Kerb + .02f, a.center.y), new Vector3(6, .04f, 6), stone);
            Prop("dinh-doc-lap", p, new Vector3(a.center.x + 2.5f, Kerb, a.center.y), 270, PalacePlaceholder);
            var fence = Mat("Hàng rào", new Color(.2f, .22f, .2f));
            Box(p, "Hàng rào", new Vector3(a.xMin + .3f, Kerb + .6f, a.yMin + (a.height / 2 - 3) / 2), new Vector3(.12f, 1.2f, a.height / 2 - 3), fence, true);
            Box(p, "Hàng rào", new Vector3(a.xMin + .3f, Kerb + .6f, a.yMax - (a.height / 2 - 3) / 2), new Vector3(.12f, 1.2f, a.height / 2 - 3), fence, true);
            var trees = Child("Cây xanh", p); int n = 0;
            for (float z = a.yMin + 1.5f; z <= a.yMax - 1.5f; z += 4.5f) { if (Mathf.Abs(z - a.center.y) < 4) continue; CityProp("Prop_Tree_0" + (n++ % 8 + 1), trees, new Vector3(a.xMin + 2, Kerb, z), 0, 7); }
        }

        // East of the shop, from the front road northwards: street food, the casino, the tennis court.
        static void EastStrip(Transform p, Rect a)
        {
            Pad(p, a, Mat("Vỉa hè gạch", new Color(.66f, .58f, .52f)));
            Vendors(Child("Hàng rong", p), Rect.MinMaxRect(a.xMin, a.yMin, a.xMax, a.yMin + 10));
            Casino(Child("Casino", p), Rect.MinMaxRect(a.xMin, a.yMin + 10, a.xMax, a.yMin + 22));
            Tennis(Child("Sân tennis", p), Rect.MinMaxRect(a.xMin, a.yMin + 22, a.xMax, a.yMax));
            var lights = Child("Đèn đường", p);
            for (float z = a.yMin + 4; z < a.yMax; z += 9) StreetLight(lights, new Vector3(a.xMin + .5f, Kerb, z), 270);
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
            var lights = Child("Đèn đường", p);
            for (float x = a.xMin + 1; x <= a.xMax - 1; x += 9.5f) { StreetLight(lights, new Vector3(x, Kerb, a.yMin + .5f), 180); StreetLight(lights, new Vector3(x, Kerb, a.yMax - .5f), 0); }
        }

        // Beyond the south road: a row of tube houses and shops on the west half, the Bàu Cát 2 apartment on the east half.
        // It sits behind the map's invisible wall, so it is seen from the street but not walked into.
        static void SouthStreet(Transform p, Transform town, float x0, float x1, float edge)
        {
            // The town's tree line along the south edge would stand inside these buildings.
            var treeLine = town.Find("Map edge/Tree line");
            if (treeLine) foreach (Transform t in treeLine) if (t.position.z < edge - 1) t.gameObject.SetActive(false);
            float front = edge - 2.4f, mid = (x0 + x1) / 2;
            Box(p, "Vỉa hè", new Vector3((x0 + x1) / 2, Kerb - .05f, edge - 1.2f), new Vector3(x1 - x0, .1f, 2.4f), Mat("Vỉa hè gạch", new Color(.66f, .58f, .52f)));
            Row(Child("Dãy nhà - cửa hàng", p), new Vector3(x0 + .3f, Kerb, front), Vector3.right, Vector3.forward, mid - x0 - 1, true);
            Poles(p, new Vector3(x0 + 1, Kerb, edge - .6f), Vector3.right, mid - x0 - 2);
            var apartments = Child("Chung cư", p);
            Prop("apartment", apartments, new Vector3((mid + x1) / 2, Kerb, front - 12), 0, t => { var g = Child("tmp", t).gameObject; LocalBox(g.transform, "Chung cư", new Vector3(0, 16, 0), new Vector3(44, 32, 22), Mat("Chung cư kem", new Color(.9f, .86f, .76f))); return g; }, colliders: false);
            var lights = Child("Đèn đường", p);
            for (float x = mid + 3; x < x1 - 2; x += 9.5f) StreetLight(lights, new Vector3(x, Kerb, edge - .6f), 0);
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
                Motorbike(bike, Vector3.zero, 0);
                var model = bike.GetChild(0); foreach (var c in model.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);
                RiderFigure(model, shirts[i % shirts.Length], helmets[(i * 2 + 1) % helmets.Length], i % 3 == 0);
                bike.gameObject.SetActive(false); // TownMotorbikes switches them on at Start
                bikes.Add(bike);
            }
            var drive = p.gameObject.AddComponent<TownMotorbikes>(); drive.bikes = bikes.ToArray();
        }

        // A seated rider built from boxes: legs to the footrests, hands on the bars, a helmet; optional passenger.
        static void RiderFigure(Transform bike, Color shirt, Color helmet, bool passenger)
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
            Person(new Vector3(0, .82f, -.15f), true);
            if (passenger) Person(new Vector3(0, .86f, -.55f), false);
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

        static void Skyline(Transform p, float x0, float x1, float z0, float z1)
        {
            // Beyond the tree line: clusters of tube houses close in, Bàu Cát 2 apartment blocks behind them; no colliders.
            var sides = new[]
            {
                (new Vector3(x0, 0, z0), new Vector3(x1, 0, z0), Vector3.back), (new Vector3(x0, 0, z1), new Vector3(x1, 0, z1), Vector3.forward),
                (new Vector3(x0, 0, z0), new Vector3(x0, 0, z1), Vector3.left), (new Vector3(x1, 0, z0), new Vector3(x1, 0, z1), Vector3.right),
            };
            void Ring(string key, float offset, float spacing, Func<Transform, GameObject> fallback, bool south = true)
            {
                foreach (var (from, to, outward) in sides)
                {
                    if (!south && outward == Vector3.back) continue;
                    int n = Mathf.Max(1, Mathf.RoundToInt((to - from).magnitude / spacing));
                    for (int i = 0; i < n; i++)
                        Prop(key, p, Vector3.Lerp(from, to, (i + .5f) / n) + outward * offset + Vector3.down * .14f, Quaternion.LookRotation(-outward).eulerAngles.y, fallback, colliders: false);
                }
            }
            var walls = new[] { Mat("Chung cư kem", new Color(.9f, .86f, .76f)), Mat("Chung cư trắng", new Color(.9f, .9f, .88f)) };
            GameObject Tower(Transform t) { var g = Child("tmp", t).gameObject; LocalBox(g.transform, "Cao ốc", new Vector3(0, 16, 0), new Vector3(40, 32, 20), walls[rng.Next(2)]); return g; }
            GameObject Cluster(Transform t) { var g = Child("tmp", t).gameObject; LocalBox(g.transform, "Nhà phố", new Vector3(0, 5, 0), new Vector3(40, 10, 20), walls[rng.Next(2)]); return g; }
            Ring("house-1", 18, 45, Cluster, south: false);
            Ring("apartment", 50, 45, Tower, south: false);
        }

        static void Planters(Transform p, Rect a)
        {
            var trees = Child("Cây xanh", p); int n = 0;
            for (float x = a.xMin + 1.5f; x <= a.xMax - 1.5f; x += 5) { CityProp("Prop_Tree_0" + (n++ % 8 + 1), trees, new Vector3(x, Kerb, a.yMin + 1.2f), 0, 6); CityProp("Prop_Tree_0" + (n++ % 8 + 1), trees, new Vector3(x, Kerb, a.yMax - 1.2f), 0, 6); }
            var lights = Child("Đèn đường", p);
            StreetLight(lights, new Vector3(a.xMax - .5f, Kerb, a.yMin + 3), 90); StreetLight(lights, new Vector3(a.xMax - .5f, Kerb, a.yMax - 3), 90);
        }

        // ---------- Props and placeholders ----------

        static int lightIndex;
        // Cycles through the light designs in the Low-Poly Street Lights pack.
        static void StreetLight(Transform p, Vector3 at, float yaw) => Prop("street-light", p, at, yaw, LightPlaceholder, variant: lightIndex++);

        static void Bench(Transform p, Vector3 at, float yaw)
        {
            var b = Child("Ghế đá", p); b.position = at; b.rotation = Quaternion.Euler(0, yaw, 0);
            var stone = Mat("Đá xám", new Color(.72f, .72f, .7f));
            LocalBox(b, "Mặt ghế", new Vector3(0, .45f, 0), new Vector3(1.6f, .08f, .45f), stone, true);
            LocalBox(b, "Chân", new Vector3(-.6f, .22f, 0), new Vector3(.12f, .44f, .4f), stone);
            LocalBox(b, "Chân", new Vector3(.6f, .22f, 0), new Vector3(.12f, .44f, .4f), stone);
        }

        static void Motorbike(Transform p, Vector3 at, float yaw)
        {
            // Sketchfab's Supra Fit model is not downloadable, so motorbikes are built from primitives.
            var b = Child("Xe máy", p); b.position = at; b.rotation = Quaternion.Euler(0, yaw, 0);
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
