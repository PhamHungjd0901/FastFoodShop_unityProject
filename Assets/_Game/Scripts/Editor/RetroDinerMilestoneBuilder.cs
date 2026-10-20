using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace FastFoodPrototype.Editor
{
    public static class RetroDinerMilestoneBuilder
    {
        public const string ScenePath = "Assets/_Game/Scenes/Restaurant_Milestone2.unity";
        private static TMP_FontAsset font;
        private static Material steel, charcoal, red, cream, sauceMaterial;
        private static BurgerWorkflow flow;
        private static Transform gameplay;

        [MenuItem("Fast Food Prototype/Create Retro Diner Milestone 2")]
        public static void Build()
        {
            bool incompleteGeneratedScene = SceneManager.GetActiveScene().path == ScenePath && !GameObject.Find("GameManager");
            if (EditorApplication.isPlaying || (SceneManager.GetActiveScene().isDirty && !incompleteGeneratedScene))
                throw new System.InvalidOperationException("Stop Play mode and save the current scene first.");
            if (File.Exists(ScenePath) && !incompleteGeneratedScene) throw new System.InvalidOperationException("Milestone 2 already exists. Open it instead.");
            if (!File.Exists(ScenePath) && !AssetDatabase.CopyAsset("Assets/RetroDiner/Scenes/Demo.unity", ScenePath)) throw new IOException("Could not copy Retro Diner demo scene.");
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var roots = scene.GetRootGameObjects();
            Object.DestroyImmediate(roots.First(g => g.name == "Main Camera"));
            roots = scene.GetRootGameObjects();
            // Use the vendor's building, furniture, kitchen, tableware and lighting as-is.
            // Add mesh collision in this scene only; leave imported prefabs untouched.
            foreach (var root in roots.Where(g => g && (g.name == "Dinner_building" || g.name == "Indoor_props" || g.name.StartsWith("Dinner_") || g.name == "Freezer")))
                foreach (var mesh in root.GetComponentsInChildren<MeshFilter>())
                    if (mesh.sharedMesh && !mesh.GetComponent<Collider>()) mesh.gameObject.AddComponent<MeshCollider>().sharedMesh = mesh.sharedMesh;
            var freezer = roots.First(g => g.name == "Freezer"); freezer.transform.position += new Vector3(0, 0, -3.5f);
            // Clear only small demo food/coffee props from the rear worktop to make room for gameplay.
            foreach (var root in roots.Where(g => g && g.transform.position.x > 6f && g.name != "Freezer" && !g.name.StartsWith("Dinner_") && g.name != "Stylized Lighting"))
                root.SetActive(false);
            foreach (var root in roots.Where(g => g && g.name.StartsWith("ReguralPlate") && g.transform.position.x > 4f)) root.SetActive(false);
            foreach (var root in roots.Where(g => g && g.name == "CheeseBurger")) root.SetActive(false);

            var template = EditorSceneManager.OpenScene("Assets/_Game/Scenes/Restaurant.unity", OpenSceneMode.Additive);
            SceneManager.SetActiveScene(scene);
            GameObject Clone(string name)
            {
                var source = template.GetRootGameObjects().First(g => g.name == name);
                var copy = Object.Instantiate(source); copy.name = name; SceneManager.MoveGameObjectToScene(copy, scene); return copy;
            }
            var playerObject = Clone("Player"); var managerObject = Clone("GameManager");
            var overheadObject = Clone("BuildCamera"); var uiObject = Clone("GameUI");
            var player = playerObject.GetComponent<FPSController>();
            var fps = playerObject.GetComponentInChildren<Camera>();
            var interaction = playerObject.GetComponent<PlayerInteraction>();
            var modes = managerObject.GetComponent<CameraModeManager>();
            var hud = uiObject.GetComponent<PrototypeHUD>();
            playerObject.transform.SetPositionAndRotation(new Vector3(6.2f, .4f, -3.8f), Quaternion.Euler(0, 150, 0));
            fps.transform.localRotation = Quaternion.Euler(18, 0, 0); fps.fieldOfView = 78; player.moveSpeed = 3f;
            player.cameraTransform = fps.transform; interaction.fpsCamera = fps;
            modes.fpsCamera = fps; modes.buildCamera = overheadObject.GetComponent<Camera>(); modes.playerController = player;
            modes.buildCamera.transform.SetPositionAndRotation(new Vector3(1.5f, 24, 0), Quaternion.Euler(90, 0, 0)); modes.buildCamera.orthographicSize = 12;
            modes.hideInOverview = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Renderer>()).Where(r => r.name == "MainBuilding_walls" || r.name == "InDoorWalls.001").ToArray();
            hud.modes = modes; hud.interaction = interaction; hud.grill = null;
            EditorSceneManager.CloseScene(template, true);

            font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/_Game/UI/Fonts/PrototypeVietnamese.asset");
            steel = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Game/Materials/BrushedSteel.mat");
            charcoal = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Game/Materials/Charcoal.mat");
            cream = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Game/Materials/WallCream.mat");
            red = NewMaterial("DinerStationRed", new Color(.6f, .08f, .07f));
            sauceMaterial = NewMaterial("BurgerSauce", new Color(.95f, .38f, .07f));
            Directory.CreateDirectory("Assets/_Game/ScriptableObjects"); AssetDatabase.Refresh();
            var recipe = ScriptableObject.CreateInstance<BurgerRecipe>(); recipe.secondsPerSide = 4;
            recipe.finishedBurgerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/RetroDiner/Prefabs/CheeseBurger.prefab");
            AssetDatabase.CreateAsset(recipe, "Assets/_Game/ScriptableObjects/HouseBurger.asset");
            gameplay = new GameObject("Milestone 2 / Burger Kitchen").transform;
            flow = gameplay.gameObject.AddComponent<BurgerWorkflow>(); flow.recipe = recipe; flow.hud = hud; hud.burgerWorkflow = flow;
            AddStation(freezer, BurgerAction.RawPatty, "Tủ đông · Thịt sống");

            var grill = new GameObject("Grill / Two Sides"); grill.transform.SetParent(gameplay);
            Box("Grill housing", new Vector3(7.3f, 1.62f, .8f), new Vector3(.67f, .15f, 1.05f), steel, grill.transform);
            Box("Hot surface", new Vector3(7.3f, 1.705f, .8f), new Vector3(.61f, .03f, .91f), charcoal, grill.transform);
            for (int n = 0; n < 8; n++) Box("Grill bar", new Vector3(7.3f, 1.73f, .43f + n * .105f), new Vector3(.59f, .025f, .025f), steel, grill.transform, false);
            flow.grillLamp = Box("Grill indicator", new Vector3(6.95f, 1.63f, .4f), new Vector3(.03f, .08f, .08f), charcoal, grill.transform, false).GetComponent<Renderer>();
            flow.grillPatty = FoodPart("Circle.002", new Vector3(7.3f, 1.77f, .8f), grill.transform);
            flow.rawPattyMaterial = NewMaterial("RawBurgerPatty", new Color(.62f, .19f, .15f));
            flow.cookedPattyMaterial = flow.grillPatty.GetComponentInChildren<Renderer>().sharedMaterial;
            AddStation(grill, BurgerAction.Grill, "Bếp nướng · 4 giây mỗi mặt");
            Sign("02 / NƯỚNG HAI MẶT", new Vector3(6.95f, 1.92f, .8f), .17f);
            var pickup = Tray("Pickup Tray", new Vector3(7.28f, 1.55f, 2.15f), gameplay);
            AddStation(pickup, BurgerAction.PickupTray, "Khay nhận thịt chín");
            flow.pickupPatty = FoodPart("Circle.002", new Vector3(7.28f, 1.6f, 2.15f), pickup.transform);
            Sign("03 / KHAY THỊT CHÍN", new Vector3(6.95f, 1.8f, 2.15f), .16f);

            var board = Box("Assembly Board", new Vector3(7.28f, 1.57f, 4.45f), new Vector3(.65f, .035f, 1.05f), cream, gameplay);
            AddStation(board, BurgerAction.Workbench, "Bàn lắp burger · Thớt");
            Sign("04 / LẮP BURGER", new Vector3(6.95f, 1.88f, 4.45f), .19f);
            flow.assemblyTray = Tray("Assembly Meat Tray", new Vector3(7.26f, 1.6f, 3.55f), gameplay);
            flow.assemblyTrayPatty = FoodPart("Circle.002", new Vector3(7.26f, 1.65f, 3.55f), flow.assemblyTray.transform);
            AddStation(flow.assemblyTray, BurgerAction.Patty, "Thịt chín trong khay");
            // Use the burger asset's individual meshes for each recipe layer.
            var burgerOrigin = new Vector3(7.28f, 1.67f, 4.45f);
            flow.bottomBun = FoodPart("Circle", burgerOrigin, gameplay);
            flow.lettuce = FoodPart("Circle.001", burgerOrigin + Vector3.up * .055f, gameplay);
            flow.assembledPatty = FoodPart("Circle.002", burgerOrigin + Vector3.up * .095f, gameplay);
            flow.sauce = FoodPart("Circle.002", burgerOrigin + Vector3.up * .135f, gameplay);
            ScaleAtCenter(flow.sauce, new Vector3(.82f, .16f, .82f)); foreach (var r in flow.sauce.GetComponentsInChildren<Renderer>()) r.sharedMaterial = sauceMaterial;
            flow.topBun = FoodPart("Sphere", burgerOrigin + Vector3.up * .19f, gameplay);

            var buns = Tray("Bun Bin", new Vector3(7.27f, 1.55f, 5.55f), gameplay);
            FoodPart("Circle", new Vector3(7.27f, 1.61f, 5.55f), buns.transform);
            FoodPart("Sphere", new Vector3(7.27f, 1.76f, 5.55f), buns.transform);
            AddStation(buns, BurgerAction.Bun, "Vỏ bánh"); Sign("BÁNH", new Vector3(6.95f, 1.86f, 5.55f), .18f);
            var greens = Tray("Lettuce Bin", new Vector3(7.27f, 1.55f, 6.35f), gameplay);
            for (int n = 0; n < 3; n++) FoodPart("Circle.001", new Vector3(7.27f, 1.6f + n * .035f, 6.35f), greens.transform);
            AddStation(greens, BurgerAction.Lettuce, "Rau tươi"); Sign("RAU", new Vector3(6.95f, 1.86f, 6.35f), .18f);
            var sauce = new GameObject("Sauce Bottle"); sauce.transform.SetParent(gameplay);
            Box("Bottle", new Vector3(7.25f, 1.72f, 2.95f), new Vector3(.17f, .28f, .17f), red, sauce.transform);
            Box("Nozzle", new Vector3(7.25f, 1.9f, 2.95f), new Vector3(.065f, .12f, .065f), cream, sauce.transform);
            AddStation(sauce, BurgerAction.Sauce, "Chai sốt"); Sign("SỐT", new Vector3(6.95f, 2f, 2.95f), .16f);

            var carry = new GameObject("Carried Food").transform; carry.SetParent(fps.transform, false); carry.localPosition = new Vector3(0, -.53f, .85f);
            recipe.finishedBurgerPrefab = CreateFinishedBurger(); EditorUtility.SetDirty(recipe);
            flow.heldRaw = FoodPart("Circle.002", carry.position, carry); flow.heldRaw.transform.localPosition = Vector3.zero;
            flow.heldRaw.GetComponentInChildren<Renderer>().sharedMaterial = flow.rawPattyMaterial;
            flow.heldPattyTray = Tray("Held Cooked Patty", Vector3.zero, carry); flow.heldPattyTray.transform.localPosition = Vector3.zero; flow.heldPattyTray.transform.localRotation = Quaternion.identity;
            var carriedPatty = FoodPart("Circle.002", Vector3.zero, flow.heldPattyTray.transform); carriedPatty.transform.localPosition = new Vector3(0, .06f, 0);
            flow.heldBurgerTray = Tray("Held Complete Burger", Vector3.zero, carry); flow.heldBurgerTray.transform.localPosition = Vector3.zero; flow.heldBurgerTray.transform.localRotation = Quaternion.identity;
            var heldBurger = (GameObject)PrefabUtility.InstantiatePrefab(recipe.finishedBurgerPrefab); heldBurger.transform.SetParent(flow.heldBurgerTray.transform, false); heldBurger.transform.localPosition = new Vector3(0, .02f, 0);
            foreach (var t in carry.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = 2;

            var order = new GameObject("Order / Serving Trays"); order.transform.SetParent(gameplay);
            flow.orderBurgers = new GameObject[3];
            for (int n = 0; n < 3; n++)
            {
                var tray = Tray("Order Tray " + (n + 1), new Vector3(5.36f, 1.79f, n * .95f), order.transform);
                AddStation(tray, BurgerAction.Order, "Quầy order · Mâm " + (n + 1));
                tray.GetComponent<BurgerStation>().orderSlot = n;
                flow.orderBurgers[n] = (GameObject)PrefabUtility.InstantiatePrefab(recipe.finishedBurgerPrefab); flow.orderBurgers[n].transform.SetParent(tray.transform, false); flow.orderBurgers[n].transform.localPosition = new Vector3(0, .02f, 0);
                flow.orderBurgers[n].SetActive(false);
            }
            var clearButton = Box("Clear Orders Button", new Vector3(5.55f, 1.83f, -1), new Vector3(.25f, .13f, .4f), red, gameplay);
            AddStation(clearButton, BurgerAction.ClearOrder, "Dọn mâm thử nghiệm");
            Sign("05 / QUẦY ORDER", new Vector3(5.65f, 2.06f, .95f), .2f);
            Sign("DỌN MÂM", new Vector3(5.65f, 2.02f, -1), .13f);
            Sign("01 / THỊT SỐNG", new Vector3(6.35f, 2.65f, -5.8f), .22f);

            // Visibility is driven by the state machine at runtime; save a clean starting scene.
            foreach (var go in new[] { flow.grillPatty, flow.pickupPatty, flow.heldRaw, flow.heldPattyTray, flow.heldBurgerTray, flow.assemblyTray, flow.bottomBun, flow.lettuce, flow.assembledPatty, flow.sauce, flow.topBun }) go.SetActive(false);
            CustomizeHUD(hud);
            var lighting = roots.First(g => g && g.name == "Stylized Lighting");
            foreach (var light in lighting.GetComponentsInChildren<Light>(true))
            {
                if (light.name == "Sun Key Light" || light.name == "Window Morning Light") light.gameObject.SetActive(true);
                if (light.type == LightType.Point) { light.gameObject.SetActive(true); light.intensity = Mathf.Min(light.intensity, 8); }
            }
            var volume = Object.FindFirstObjectByType<Volume>();
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>("Assets/RetroDiner/Settings/DemoStylizedProfile.asset");
            if (volume && profile) volume.sharedProfile = profile;
            // The vendor demo uses night grading. This cooking scene needs a readable daytime kitchen.
            fps.GetUniversalAdditionalCameraData().renderPostProcessing = false;
            modes.buildCamera.GetUniversalAdditionalCameraData().renderPostProcessing = false;
            foreach (float z in new[] { -5f, .5f, 5f })
            {
                var light = new GameObject("Kitchen task light").AddComponent<Light>(); light.transform.SetParent(gameplay);
                light.transform.position = new Vector3(6.2f, 3.1f, z); light.type = LightType.Point;
                light.color = new Color(1f, .94f, .84f); light.intensity = 5f; light.range = 8f; light.shadows = LightShadows.None;
            }
            RenderSettings.fog = false;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientIntensity = 1f;
            RenderSettings.ambientSkyColor = new Color(.58f, .63f, .72f); RenderSettings.ambientEquatorColor = new Color(.38f, .4f, .43f); RenderSettings.ambientGroundColor = new Color(.2f, .21f, .23f);
            EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) }.Concat(EditorBuildSettings.scenes.Where(s => s.path != ScenePath)).ToArray();
            AssetDatabase.SaveAssets(); Selection.activeGameObject = playerObject;
            Debug.Log("Created Retro Diner milestone 2: " + ScenePath);
        }

        private static Material NewMaterial(string name, Color color)
        {
            var material = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = name, color = color };
            AssetDatabase.CreateAsset(material, "Assets/_Game/Materials/" + name + ".mat"); return material;
        }

        private static GameObject Prefab(string name, Vector3 position, Transform parent)
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/RetroDiner/Prefabs/" + name + ".prefab"));
            go.transform.SetParent(parent, false); go.transform.position = position; return go;
        }

        private static GameObject FoodPart(string name, Vector3 position, Transform parent)
        {
            var model = Prefab("CheeseBurger", Vector3.zero, null);
            var source = model.transform.Find(name);
            var part = Object.Instantiate(source.gameObject); part.name = "Ingredient / " + name;
            part.transform.SetParent(parent, false); part.transform.rotation = Quaternion.identity;
            var renderer = part.GetComponentInChildren<Renderer>();
            part.transform.position += position - renderer.bounds.center;
            Object.DestroyImmediate(model); return part;
        }

        private static GameObject Tray(string name, Vector3 position, Transform parent)
        {
            var root = new GameObject(name); root.transform.SetParent(parent, false); root.transform.position = position;
            var plate = Prefab("ReguralPlate", position, root.transform); plate.transform.localScale = new Vector3(1.15f, 1, 1.4f);
            var collider = root.AddComponent<BoxCollider>(); collider.center = new Vector3(0, .04f, 0); collider.size = new Vector3(.64f, .12f, .76f);
            return root;
        }

        private static GameObject Box(string name, Vector3 position, Vector3 scale, Material material, Transform parent, bool collision = true)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube); go.name = name; go.transform.SetParent(parent, false);
            go.transform.position = position; go.transform.localScale = scale; go.GetComponent<Renderer>().sharedMaterial = material;
            if (!collision) Object.DestroyImmediate(go.GetComponent<Collider>()); return go;
        }

        private static void AddStation(GameObject root, BurgerAction action, string name)
        {
            var station = root.AddComponent<BurgerStation>(); station.workflow = flow; station.action = action; station.stationName = name;
        }

        private static void Sign(string text, Vector3 position, float scale)
        {
            bool order = text.Contains("QUẦY ORDER") || text.Contains("DỌN MÂM");
            if (!order && !text.Contains("THỊT SỐNG")) { position.x = 7.7f; position.y = Mathf.Max(position.y + .25f, 2.12f); }
            var go = new GameObject("Label / " + text); go.transform.SetParent(gameplay, false); go.transform.SetPositionAndRotation(position, Quaternion.Euler(0, order ? -90 : 90, 0));
            var label = go.AddComponent<TextMeshPro>(); label.font = font; label.fontSize = 5; label.text = text;
            label.color = new Color(1, .85f, .55f); label.alignment = TextAlignmentOptions.Center; label.rectTransform.sizeDelta = new Vector2(22, 3); go.transform.localScale = Vector3.one * scale;
        }

        private static GameObject CreateFinishedBurger()
        {
            var root = new GameObject("House Burger / Bun Lettuce Patty Sauce");
            var names = new[] { "Circle", "Circle.001", "Circle.002", "Circle.002", "Sphere" };
            var heights = new[] { .04f, .095f, .135f, .17f, .23f };
            for (int n = 0; n < names.Length; n++)
            {
                var part = FoodPart(names[n], Vector3.up * heights[n], root.transform);
                if (n == 3) { ScaleAtCenter(part, new Vector3(.82f, .16f, .82f)); foreach (var r in part.GetComponentsInChildren<Renderer>()) r.sharedMaterial = sauceMaterial; }
            }
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, "Assets/_Game/Prefabs/HouseBurger.prefab"); Object.DestroyImmediate(root); return prefab;
        }

        private static void ScaleAtCenter(GameObject part, Vector3 scale)
        {
            var renderer = part.GetComponentInChildren<Renderer>(); var center = renderer.bounds.center;
            part.transform.localScale = scale; part.transform.position += center - renderer.bounds.center;
        }

        private static void CustomizeHUD(PrototypeHUD hud)
        {
            var labels = hud.GetComponentsInChildren<TMP_Text>();
            labels.First(t => t.name == "Subtitle").text = "RETRO DINER / MỐC 02 · BURGER";
            var objective = hud.objectiveText.rectTransform.parent.GetComponent<RectTransform>(); objective.sizeDelta = new Vector2(560, 112);
            hud.objectiveText.rectTransform.sizeDelta = new Vector2(524, 90);
            hud.cookingText.fontSize = 15;
            var held = new GameObject("Held Item", typeof(RectTransform), typeof(TextMeshProUGUI));
            held.transform.SetParent(hud.transform, false); var rect = held.GetComponent<RectTransform>(); rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(.5f, 0);
            rect.anchoredPosition = new Vector2(0, 24); rect.sizeDelta = new Vector2(570, 40);
            var text = held.GetComponent<TextMeshProUGUI>(); text.font = font; text.fontSize = 18; text.alignment = TextAlignmentOptions.Center; text.color = new Color(1, .85f, .55f); text.raycastTarget = false; hud.heldText = text;
        }
    }
}
