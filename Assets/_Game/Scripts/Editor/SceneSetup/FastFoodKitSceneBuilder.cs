using System.Collections.Generic;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace FastFoodPrototype.Editor
{
    public static class FastFoodKitSceneBuilder
    {
        public const string ScenePath = "Assets/_Game/Scenes/Restaurant_FastFoodKit.unity";
        public const string Kit = "Assets/Brick Project Studio/Fast Food Restaurant Kit/";
        public const string Food = "Assets/Styloo/3D Food Asset Pack/Prefabs/";
        private const string Output = "Assets/_Game/FastFoodKit/";
        private static readonly Dictionary<Material, Material> materials = new Dictionary<Material, Material>();
        private static readonly List<BurgerSceneLayout.StationAccess> access = new List<BurgerSceneLayout.StationAccess>();
        private static Transform kitchen;
        private static BurgerWorkflow flow;
        private static TMP_FontAsset font;

        [MenuItem("Fast Food Prototype/Create Fast Food Kit Scene")]
        public static void Build()
        {
            if (EditorApplication.isPlaying || SceneManager.GetActiveScene().isDirty) throw new System.InvalidOperationException("Stop Play mode and save the current scene first.");
            if (File.Exists(ScenePath)) throw new System.InvalidOperationException("Fast Food Kit scene already exists. Open it instead of replacing it.");
            foreach (var dir in new[] { "Materials", "Prefabs", "Data" }) Directory.CreateDirectory(Output + dir);
            AssetDatabase.Refresh(); materials.Clear(); access.Clear();
            if (!AssetDatabase.CopyAsset(Kit + "Scene/FFK Sample Scene.unity", ScenePath)) throw new IOException("Cannot copy the Fast Food Restaurant Kit scene.");
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var vendorRoots = scene.GetRootGameObjects();
            var imported = new GameObject("Fast Food Restaurant Kit / Imported Environment");
            foreach (var root in vendorRoots) root.transform.SetParent(imported.transform, true);
            foreach (var mono in imported.GetComponentsInChildren<MonoBehaviour>(true)) if (mono) mono.enabled = false;
            foreach (var camera in imported.GetComponentsInChildren<Camera>(true)) camera.gameObject.SetActive(false);
            foreach (var canvas in imported.GetComponentsInChildren<Canvas>(true)) canvas.gameObject.SetActive(false);
            foreach (var controller in imported.GetComponentsInChildren<CharacterController>(true)) controller.gameObject.SetActive(false);
            foreach (var renderer in imported.GetComponentsInChildren<Renderer>(true)) { ConvertRenderer(renderer); renderer.lightmapIndex = -1; }
            Lightmapping.Clear();
            foreach (var mesh in imported.GetComponentsInChildren<MeshFilter>(true))
                if (mesh.gameObject.activeInHierarchy && mesh.sharedMesh && !mesh.GetComponent<Collider>()) mesh.gameObject.AddComponent<MeshCollider>().sharedMesh = mesh.sharedMesh;

            var template = EditorSceneManager.OpenScene("Assets/_Game/Scenes/Restaurant_Milestone2.unity", OpenSceneMode.Additive);
            SceneManager.SetActiveScene(scene);
            var holder = new GameObject("Temporary gameplay copy"); SceneManager.MoveGameObjectToScene(holder, template);
            foreach (var name in new[] { "Player", "GameManager", "BuildCamera", "GameUI" }) template.GetRootGameObjects().First(g => g.name == name).transform.SetParent(holder.transform, true);
            var runtime = Object.Instantiate(holder); runtime.name = "Player and Game Systems"; SceneManager.MoveGameObjectToScene(runtime, scene);
            EditorSceneManager.CloseScene(template, true);
            var player = runtime.GetComponentInChildren<FPSController>();
            var oldCarry = player.transform.Find("FPSCamera/Carried Food"); if (oldCarry) Object.DestroyImmediate(oldCarry.gameObject);
            var modes = runtime.GetComponentInChildren<CameraModeManager>();
            var hud = runtime.GetComponentInChildren<PrototypeHUD>();
            var fps = player.GetComponentInChildren<Camera>();
            var interaction = player.GetComponent<PlayerInteraction>();
            modes.fpsCamera = fps; modes.playerController = player; interaction.fpsCamera = fps; player.cameraTransform = fps.transform;
            hud.modes = modes; hud.interaction = interaction; hud.grill = null;
            player.transform.SetPositionAndRotation(new Vector3(-5.7f, .14f, 18.65f), Quaternion.identity);
            fps.transform.localRotation = Quaternion.Euler(9, 0, 0); player.moveSpeed = 3f;
            modes.buildCamera.transform.SetPositionAndRotation(new Vector3(-3.75f, 32, 11.25f), Quaternion.Euler(90, 0, 0)); modes.buildCamera.orthographicSize = 15f;
            modes.hideInOverview = imported.GetComponentsInChildren<Renderer>(true).Where(r => IsUnderCeiling(r.transform)).ToArray();
            font = hud.modeText.font;
            hud.GetComponentsInChildren<TMP_Text>().First(t => t.name == "Subtitle").text = "FAST FOOD KIT / 3D FOOD ASSET PACK";
            kitchen = new GameObject("Burger Kitchen / Native Asset Stations").transform;
            flow = kitchen.gameObject.AddComponent<BurgerWorkflow>(); flow.hud = hud; hud.burgerWorkflow = flow;
            flow.rawSourceName = "khay thịt sống"; flow.sauceSourceName = "khay SỐT";
            var recipe = ScriptableObject.CreateInstance<BurgerRecipe>(); recipe.secondsPerSide = 4f; recipe.displayName = "Burger · 3D Food Asset Pack";
            AssetDatabase.CreateAsset(recipe, Output + "Data/FoodPackBurgerRecipe.asset"); flow.recipe = recipe;

            // Move the sample drink machine away from the new pickup trays.
            foreach (var t in imported.GetComponentsInChildren<Transform>(true).Where(t => t.name.StartsWith("FFK_DrinkMachine")).ToArray())
            {
                var b = Bounds(t.gameObject); t.position += new Vector3(2.45f, 1.52f + b.extents.y, 15.8f) - b.center;
            }
            foreach (var t in imported.GetComponentsInChildren<Transform>(true).Where(t => t.name.StartsWith("FFK_Register") && !t.name.Contains("Table") && t.position.x > -.2f).ToArray())
                if (t.GetComponentInChildren<Renderer>()) { var b = Bounds(t.gameObject); t.position += new Vector3(.85f, 1.37f + b.extents.y, 17.3f) - b.center; }
            var cookingTable = AddWorktable(new Vector3(-5f, .74f, 20.2f)); cookingTable.transform.localScale = new Vector3(1.15f, 1, 1);
            AddWorktable(new Vector3(-.1f, .74f, 20.2f));

            var raw = Plate("Raw meat supply", new Vector3(-5.7f, 1.415f, 20.2f), kitchen);
            FoodAt("meatraw", new Vector3(-5.7f, 1.47f, 20.2f), raw.transform);
            Station(raw, BurgerAction.RawPatty, "Khay thịt sống"); Label("01 / THỊT SỐNG", -5.7f);
            var grill = Tray("Grill station / asset work surface", new Vector3(-5f, 1.415f, 20.2f), kitchen);
            Station(grill, BurgerAction.Grill, "Bếp nướng · 4 giây mỗi mặt"); Label("02 / NƯỚNG HAI MẶT", -5f);
            flow.grillPatty = FoodAt("burgermeat", new Vector3(-5f, 1.48f, 20.2f), grill.transform);
            flow.cookedPattyMaterial = flow.grillPatty.GetComponentInChildren<Renderer>().sharedMaterial;
            var rawMaterial = new Material(flow.cookedPattyMaterial) { name = "FoodPack Raw Patty" };
            rawMaterial.SetColor("_BaseColor", new Color(1f, .5f, .5f)); AssetDatabase.CreateAsset(rawMaterial, Output + "Materials/RawPatty.mat"); flow.rawPattyMaterial = rawMaterial;
            var pickup = Tray("Cooked Patty Pickup", new Vector3(-4.35f, 1.415f, 20.2f), kitchen);
            // Keep both trays fully on the supplied table.
            pickup.transform.position = new Vector3(-4.15f, 1.415f, 20.2f);
            Station(pickup, BurgerAction.PickupTray, "Khay thịt chín"); Label("03 / KHAY THỊT", -4.15f);
            flow.pickupPatty = FoodAt("burgermeat", new Vector3(-4.15f, 1.48f, 20.2f), pickup.transform);
            var board = Tray("Assembly work tray", new Vector3(-2.6f, 1.415f, 20.2f), kitchen);
            Station(board, BurgerAction.Workbench, "Bàn lắp burger"); Label("04 / LẮP BURGER", -2.6f);
            flow.assemblyTray = Tray("Assembly meat tray", new Vector3(-1.65f, 1.415f, 20.2f), kitchen);
            Station(flow.assemblyTray, BurgerAction.Patty, "Thịt chín trong khay");
            flow.assemblyTrayPatty = FoodAt("burgermeat", new Vector3(-1.65f, 1.48f, 20.2f), flow.assemblyTray.transform);
            var burgerAt = new Vector3(-2.6f, 1.475f, 20.2f);
            flow.bottomBun = FoodAt("burgerbreaddown", burgerAt, kitchen);
            flow.lettuce = FoodAt("salad", burgerAt + Vector3.up * .04f, kitchen);
            flow.assembledPatty = FoodAt("burgermeat", burgerAt + Vector3.up * .085f, kitchen);
            flow.sauce = FoodAt("ketchuponbread", burgerAt + Vector3.up * .1225f, kitchen); flow.sauce.transform.localScale = new Vector3(1, .5f, 1);
            flow.topBun = FoodAt("burgerbreadtop", burgerAt + Vector3.up * .165f, kitchen);
            var buns = Plate("Bun supply", new Vector3(-.9f, 1.415f, 20.2f), kitchen);
            FoodAt("burgerbreaddown", new Vector3(-.9f, 1.47f, 20.2f), buns.transform); FoodAt("burgerbreadtop", new Vector3(-.9f, 1.56f, 20.2f), buns.transform);
            Station(buns, BurgerAction.Bun, "Vỏ bánh"); Label("BÁNH", -.9f);
            var salad = Plate("Lettuce supply", new Vector3(-.15f, 1.415f, 20.2f), kitchen);
            for (int n = 0; n < 3; n++) FoodAt("salad", new Vector3(-.15f, 1.46f + n * .025f, 20.2f), salad.transform);
            Station(salad, BurgerAction.Lettuce, "Rau xanh"); Label("RAU", -.15f);
            var sauce = Plate("Sauce supply", new Vector3(.6f, 1.415f, 20.2f), kitchen);
            FoodAt("ketchuponbread", new Vector3(.6f, 1.48f, 20.2f), sauce.transform);
            var packet = Spawn(Kit + "_Prefabs/Props/Food/Ketchup_01.prefab", new Vector3(.6f, 1.52f, 20.35f), sauce.transform, 2f); ConvertHierarchy(packet);
            Station(sauce, BurgerAction.Sauce, "Khay sốt"); Label("SỐT", .6f);

            var carry = new GameObject("Carried Food").transform; carry.SetParent(fps.transform, false); carry.localPosition = new Vector3(0, -.5f, .85f);
            flow.heldRaw = FoodAt("burgermeat", carry.position, carry); foreach (var r in flow.heldRaw.GetComponentsInChildren<Renderer>()) r.sharedMaterial = rawMaterial;
            flow.heldPattyTray = Tray("Held cooked patty", carry.position, carry); FoodAt("burgermeat", carry.position + carry.up * .065f, flow.heldPattyTray.transform);
            flow.heldBurgerTray = Tray("Held complete burger", carry.position, carry);
            var final = MakeBurgerPrefab(); recipe.finishedBurgerPrefab = final; EditorUtility.SetDirty(recipe);
            var held = (GameObject)PrefabUtility.InstantiatePrefab(final); held.transform.SetParent(flow.heldBurgerTray.transform, false); held.transform.localPosition = new Vector3(0, .04f, 0);
            foreach (var t in carry.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = 2;
            flow.orderBurgers = new GameObject[3];
            for (int n = 0; n < 3; n++)
            {
                float x = -5f + n * 2.5f;
                var tray = Tray("Order Tray " + (n + 1), new Vector3(x, 1.415f, 17.18f), kitchen);
                Station(tray, BurgerAction.Order, "Quầy order · Mâm " + (n + 1), n);
                var burger = (GameObject)PrefabUtility.InstantiatePrefab(final); burger.transform.SetParent(tray.transform, false); burger.transform.localPosition = new Vector3(0, .04f, 0); burger.SetActive(false); flow.orderBurgers[n] = burger;
            }
            var clear = Spawn(Kit + "_Prefabs/Props/Misc/FFK_ServicePlate_01_01.prefab", new Vector3(-1f, 1.55f, 17.05f), kitchen);
            ConvertHierarchy(clear); EnsureCollider(clear); Station(clear, BurgerAction.ClearOrder, "Dọn mâm thử nghiệm");
            AddFoodDisplays(imported.transform);
            foreach (var go in new[] { flow.grillPatty, flow.pickupPatty, flow.heldRaw, flow.heldPattyTray, flow.heldBurgerTray, flow.assemblyTray, flow.bottomBun, flow.lettuce, flow.assembledPatty, flow.sauce, flow.topBun }) go.SetActive(false);
            var layout = kitchen.gameObject.AddComponent<BurgerSceneLayout>(); layout.accessPoints = access.ToArray(); layout.importedRestaurant = imported; layout.foodAssetFolder = Food;
            layout.aisleStart = new Vector3(-5.7f, .14f, 18.65f); layout.aisleEnd = new Vector3(.6f, .14f, 18.65f);
            foreach (float x in new[] { -5f, -.5f }) { var light = new GameObject("Kitchen task light").AddComponent<Light>(); light.transform.SetParent(kitchen); light.transform.position = new Vector3(x, 3.1f, 19); light.type = LightType.Point; light.intensity = 3; light.range = 7; light.shadows = LightShadows.None; }
            RenderSettings.ambientMode = AmbientMode.Trilight; RenderSettings.ambientIntensity = 1;
            RenderSettings.ambientSkyColor = new Color(.58f, .63f, .7f); RenderSettings.ambientEquatorColor = new Color(.4f, .42f, .44f); RenderSettings.ambientGroundColor = new Color(.22f, .23f, .25f); RenderSettings.fog = false;
            Physics.SyncTransforms(); EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) }.Concat(EditorBuildSettings.scenes.Where(s => s.path != ScenePath)).ToArray();
            AssetDatabase.SaveAssets(); Selection.activeGameObject = player.gameObject;
            Debug.Log("Fast Food Kit scene saved. Native food models, kit furniture/trays and copied URP materials are wired.");
        }

        private static bool IsUnderCeiling(Transform t) { while (t) { if (t.name.ToLowerInvariant().Contains("ceiling") || t.name.ToLowerInvariant().Contains("roof")) return true; t = t.parent; } return false; }

        private static GameObject AddWorktable(Vector3 center)
        {
            var go = Spawn(Kit + "_Prefabs/Furniture/Misc/FFK_TableFreestanding_01_01.prefab", center, kitchen); ConvertHierarchy(go);
            return go;
        }

        private static GameObject Spawn(string path, Vector3 center, Transform parent, float scale = 1f)
        {
            var wrapper = new GameObject(Path.GetFileNameWithoutExtension(path)); wrapper.transform.SetParent(parent, false); wrapper.transform.position = center;
            var model = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(path)); model.transform.SetParent(wrapper.transform, false); model.transform.localScale *= scale;
            var bounds = Bounds(model); model.transform.position += center - bounds.center;
            return wrapper;
        }

        private static Bounds Bounds(GameObject go) { var rr = go.GetComponentsInChildren<Renderer>(true); var b = rr[0].bounds; foreach (var r in rr) b.Encapsulate(r.bounds); return b; }
        private static GameObject FoodAt(string name, Vector3 at, Transform parent) { var go = Spawn(Food + name + ".prefab", at, parent); foreach (var c in go.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c); return go; }
        private static GameObject Plate(string name, Vector3 at, Transform parent) { var go = FoodAt("plate", at, parent); go.name = name; EnsureCollider(go); return go; }
        private static GameObject Tray(string name, Vector3 at, Transform parent) { var go = Spawn(Kit + "_Prefabs/Props/Misc/Tray_01.prefab", at, parent, .85f); go.name = name; ConvertHierarchy(go); foreach (var c in go.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c); EnsureCollider(go); return go; }
        private static void EnsureCollider(GameObject go) { var b = Bounds(go); var c = go.AddComponent<BoxCollider>(); c.center = go.transform.InverseTransformPoint(b.center); c.size = new Vector3(Mathf.Max(.15f, b.size.x), Mathf.Max(.1f, b.size.y), Mathf.Max(.15f, b.size.z)); }

        private static void Station(GameObject go, BurgerAction action, string name, int slot = -1)
        {
            var station = go.AddComponent<BurgerStation>(); station.workflow = flow; station.action = action; station.stationName = name; station.orderSlot = slot;
            access.Add(new BurgerSceneLayout.StationAccess { station = station, playerPosition = new Vector3(go.transform.position.x, .14f, 18.65f) });
        }

        private static void Label(string text, float x)
        {
            var go = new GameObject("Label / " + text); go.transform.SetParent(kitchen, false); go.transform.position = new Vector3(x, 2.03f, 20.9f);
            var t = go.AddComponent<TextMeshPro>(); t.font = font; t.text = text; t.fontSize = 5; t.color = new Color(1, .75f, .25f); t.alignment = TextAlignmentOptions.Center; t.rectTransform.sizeDelta = new Vector2(16, 3); go.transform.localScale = Vector3.one * .14f;
        }

        private static GameObject MakeBurgerPrefab()
        {
            var root = new GameObject("Food Pack House Burger");
            var names = new[] { "burgerbreaddown", "salad", "burgermeat", "ketchuponbread", "burgerbreadtop" };
            var heights = new[] { .025f, .065f, .11f, .1475f, .19f };
            for (int n = 0; n < names.Length; n++) { var part = FoodAt(names[n], Vector3.up * heights[n], root.transform); if (n == 3) part.transform.localScale = new Vector3(1, .5f, 1); }
            var asset = PrefabUtility.SaveAsPrefabAsset(root, Output + "Prefabs/FoodPackHouseBurger.prefab"); Object.DestroyImmediate(root); return asset;
        }

        private static void AddFoodDisplays(Transform restaurant)
        {
            var props = new GameObject("3D Food Asset Pack / Restaurant Displays").transform; props.SetParent(kitchen);
            foreach (var t in restaurant.GetComponentsInChildren<Transform>(true).Where(t => t.name == "Burger_01" || t.name == "Fries Box_01").ToArray())
            {
                var r = t.GetComponentInChildren<Renderer>(); if (!r) continue; var at = Bounds(t.gameObject).center; t.gameObject.SetActive(false);
                FoodAt(t.name == "Burger_01" ? "burgerall" : "friespocketwithFries", at, props);
            }
            foreach (var pair in new[] { new { name = "lemon", x = 4.2f, z = 18.0f }, new { name = "strawberry", x = 4.2f, z = 17.5f }, new { name = "tomato", x = 4.2f, z = 17.0f } })
            {
                var plate = Plate("Fruit and produce / " + pair.name, new Vector3(pair.x, 1.55f, pair.z), props);
                for (int n = 0; n < 3; n++) FoodAt(pair.name, new Vector3(pair.x + (n - 1) * .12f, 1.64f, pair.z), plate.transform);
            }
        }

        private static void ConvertHierarchy(GameObject go) { foreach (var renderer in go.GetComponentsInChildren<Renderer>(true)) ConvertRenderer(renderer); }
        private static void ConvertRenderer(Renderer renderer) { renderer.sharedMaterials = renderer.sharedMaterials.Select(ConvertMaterial).ToArray(); }

        private static Material ConvertMaterial(Material source)
        {
            if (!source || source.shader.name.StartsWith("Universal Render Pipeline/")) return source;
            if (materials.TryGetValue(source, out var existing)) return existing;
            if (source.shader.name != "Standard" && source.shader.name != "Standard (Specular setup)") return source;
            // Snapshot original values before assigning the new shader. Original vendor materials stay intact.
            var tex = source.GetTexture("_MainTex"); var color = source.GetColor("_Color"); var scale = source.GetTextureScale("_MainTex"); var offset = source.GetTextureOffset("_MainTex");
            var copy = new Material(source) { shader = Shader.Find("Universal Render Pipeline/Lit"), name = source.name + " URP" }; copy.shaderKeywords = new string[0];
            copy.SetTexture("_BaseMap", tex); copy.SetColor("_BaseColor", color); copy.SetTextureScale("_BaseMap", scale); copy.SetTextureOffset("_BaseMap", offset);
            copy.SetFloat("_WorkflowMode", source.shader.name.Contains("Specular") ? 0 : 1);
            foreach (var property in new[] { "_BumpMap", "_MetallicGlossMap", "_SpecGlossMap", "_OcclusionMap", "_EmissionMap" }) if (source.HasProperty(property)) copy.SetTexture(property, source.GetTexture(property));
            foreach (var property in new[] { "_BumpScale", "_Metallic", "_OcclusionStrength", "_Cutoff" }) if (source.HasProperty(property)) copy.SetFloat(property, source.GetFloat(property));
            copy.SetFloat("_Smoothness", source.GetFloat("_Glossiness")); copy.SetColor("_EmissionColor", source.GetColor("_EmissionColor"));
            if (source.HasProperty("_SpecColor")) copy.SetColor("_SpecColor", source.GetColor("_SpecColor"));
            if (source.HasProperty("_BumpMap") && source.GetTexture("_BumpMap")) copy.EnableKeyword("_NORMALMAP");
            if ((source.HasProperty("_MetallicGlossMap") && source.GetTexture("_MetallicGlossMap")) || (source.HasProperty("_SpecGlossMap") && source.GetTexture("_SpecGlossMap"))) copy.EnableKeyword("_METALLICSPECGLOSSMAP");
            if (source.GetColor("_EmissionColor").maxColorComponent > 0) copy.EnableKeyword("_EMISSION");
            int mode = (int)source.GetFloat("_Mode");
            if (mode == 1) { copy.SetFloat("_AlphaClip", 1); copy.EnableKeyword("_ALPHATEST_ON"); copy.SetOverrideTag("RenderType", "TransparentCutout"); copy.renderQueue = 2450; }
            else if (mode >= 2) { copy.SetFloat("_Surface", 1); copy.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha); copy.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha); copy.SetFloat("_ZWrite", 0); copy.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); copy.SetOverrideTag("RenderType", "Transparent"); copy.renderQueue = 3000; }
            AssetDatabase.TryGetGUIDAndLocalFileIdentifier(source, out string guid, out long localId);
            AssetDatabase.CreateAsset(copy, Output + "Materials/" + guid + "_" + localId + ".mat"); materials[source] = copy;
            if (copy.shader.name != "Universal Render Pipeline/Lit" || copy.GetTexture("_BaseMap") != tex || copy.GetColor("_BaseColor") != color) throw new System.InvalidOperationException("Material snapshot restore failed: " + source.name);
            return copy;
        }
    }
}
