using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;

namespace FastFoodPrototype.Editor
{
    public static class RestaurantPrototypeBuilder
    {
        public const string ScenePath = "Assets/_Game/Scenes/Restaurant.unity";
        private static TMP_FontAsset font;
        private static Material cream, teal, orange, steel, dark, wood, white, green, bun, meat;

        [MenuItem("Fast Food Prototype/Create Restaurant Scene")]
        public static void Build()
        {
            if (EditorApplication.isPlaying) throw new System.InvalidOperationException("Stop Play mode first.");
            if (File.Exists(ScenePath)) throw new System.InvalidOperationException("Restaurant already exists. Open it instead of replacing it.");
            if (SceneManager.GetActiveScene().isDirty) throw new System.InvalidOperationException("Save the current scene before building the prototype.");
            foreach (var folder in new[] { "Scenes", "Materials", "UI", "Prefabs", "Models", "Audio" })
                Directory.CreateDirectory("Assets/_Game/" + folder);
            Directory.CreateDirectory("Assets/_Game/UI/Fonts");
            AssetDatabase.Refresh();
            PrepareFont();
            cream = Material("WallCream", "#F1E9D7"); teal = Material("RestaurantTeal", "#226A65");
            orange = Material("WarmOrange", "#DF6B33"); steel = Material("BrushedSteel", "#9DAEB2");
            dark = Material("Charcoal", "#253638"); wood = Material("Oak", "#B88B59");
            white = Material("WarmWhite", "#F9F4E6"); green = Material("Lettuce", "#6CA452");
            bun = Material("Brioche", "#DEA34F"); meat = Material("Patty", "#633E2E");
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var room = Root("Restaurant / 12 x 10 m");
            Cube("Floor", new Vector3(0, -.1f, 0), new Vector3(12, .2f, 10), cream, room);
            var grout = Material("FloorGrout", "#C9C2B3");
            for (int x = -5; x <= 5; x++) Cube("Tile seam", new Vector3(x, .003f, 0), new Vector3(.018f, .005f, 10), grout, room, false);
            for (int z = -4; z <= 4; z++) Cube("Tile seam", new Vector3(0, .003f, z), new Vector3(12, .005f, .018f), grout, room, false);
            Cube("BackWall", new Vector3(0, 1.5f, 5), new Vector3(12, 3, .2f), cream, room);
            Cube("LeftWall", new Vector3(-6, 1.5f, 0), new Vector3(.2f, 3, 10), cream, room);
            Cube("RightWall", new Vector3(6, 1.5f, 0), new Vector3(.2f, 3, 10), cream, room);
            Cube("FrontWallLeft", new Vector3(-3.5f, 1.5f, -5), new Vector3(5, 3, .2f), cream, room);
            Cube("FrontWallRight", new Vector3(3.5f, 1.5f, -5), new Vector3(5, 3, .2f), cream, room);
            Cube("Entrance lintel", new Vector3(0, 2.85f, -5), new Vector3(2, .3f, .2f), teal, room);
            Cube("Back tile band", new Vector3(0, 1.05f, 4.87f), new Vector3(11.8f, 1.35f, .03f), teal, room, false);
            Cube("Back orange trim", new Vector3(0, 1.78f, 4.83f), new Vector3(11.8f, .06f, .04f), orange, room, false);
            Cube("Left skirting", new Vector3(-5.85f, .3f, 0), new Vector3(.08f, .6f, 10), teal, room, false);
            Cube("Right skirting", new Vector3(5.85f, .3f, 0), new Vector3(.08f, .6f, 10), teal, room, false);
            Sign("BẾP NHỎ", new Vector3(0, 2.5f, 4.82f), 0, 1f, white, room);
            Sign("01 / NƯỚNG           02 / CHIÊN           03 / NGUYÊN LIỆU", new Vector3(0, 2f, 4.81f), 0, .26f, white, room);

            var counter = Root("Counter", room);
            Cube("Counter base", new Vector3(0, .55f, -1), new Vector3(4, 1.1f, .8f), teal, counter);
            Cube("Countertop", new Vector3(0, 1.15f, -1), new Vector3(4.15f, .12f, 1), wood, counter);
            Cube("Service orange stripe", new Vector3(0, .92f, -1.42f), new Vector3(4, .12f, .03f), orange, counter, false);
            Cube("Register", new Vector3(1.35f, 1.35f, -1), new Vector3(.5f, .3f, .4f), dark, counter);
            Cube("Pickup tray", new Vector3(-1, 1.24f, -1), new Vector3(.65f, .035f, .4f), steel, counter, false);

            var equipment = Root("Kitchen Stations");
            var grillRoot = StationBody("GrillStation", new Vector3(-3, 0, 2), equipment);
            var grill = grillRoot.AddComponent<CookingStation>();
            grill.stationName = "Bếp nướng"; grill.itemName = "Burger"; grill.cookingTime = 5f;
            Cube("Grill surface", new Vector3(-3, 1.23f, 2), new Vector3(1.32f, .07f, .86f), dark, grillRoot.transform, false);
            for (int i = 0; i < 9; i++) Cube("Grill bars", new Vector3(-3.56f + i * .14f, 1.275f, 2), new Vector3(.035f, .025f, .8f), steel, grillRoot.transform, false);
            Cube("Extractor hood", new Vector3(-3, 2.5f, 2.35f), new Vector3(1.8f, .25f, 1.1f), steel, grillRoot.transform);
            Cube("Extractor duct", new Vector3(-3, 2.8f, 2.6f), new Vector3(.55f, .4f, .5f), dark, grillRoot.transform);
            grill.statusLight = Cube("Cooking status light", new Vector3(-2.5f, 1.05f, 1.48f), new Vector3(.15f, .12f, .025f), dark, grillRoot.transform, false).GetComponent<Renderer>();
            grill.rawFood = Burger("Raw patty", new Vector3(-3, 1.32f, 2), false, grillRoot.transform);
            grill.cookedFood = Burger("Finished burger", new Vector3(-3, 1.32f, 2), true, grillRoot.transform);
            grill.rawFood.SetActive(false); grill.cookedFood.SetActive(false);
            Sign("BẾP NƯỚNG", new Vector3(-3, .82f, 1.48f), 0, .22f, dark, grillRoot.transform);

            var fryer = StationBody("FryerStation", new Vector3(0, 0, 2), equipment);
            Cube("Fryer oil well", new Vector3(0, 1.23f, 2), new Vector3(1.15f, .06f, .72f), dark, fryer.transform, false);
            Cube("Fryer basket", new Vector3(0, 1.28f, 2), new Vector3(.8f, .09f, .55f), bun, fryer.transform, false);
            Cube("Basket handle", new Vector3(0, 1.3f, 1.55f), new Vector3(.12f, .1f, .45f), dark, fryer.transform, false);
            Sign("MÁY CHIÊN", new Vector3(0, .82f, 1.48f), 0, .22f, dark, fryer.transform);
            Sign("GIAI ĐOẠN 2", new Vector3(0, .55f, 1.48f), 0, .14f, dark, fryer.transform);

            var storage = Root("Storage", equipment).gameObject;
            Cube("Storage", new Vector3(3, .8f, 2), new Vector3(1.5f, 1.6f, 1), teal, storage.transform);
            Cube("Storage door", new Vector3(3, .85f, 1.47f), new Vector3(1.35f, 1.35f, .06f), cream, storage.transform, false);
            Cube("Storage handle", new Vector3(3.5f, .8f, 1.4f), new Vector3(.07f, .45f, .08f), steel, storage.transform, false);
            Sign("KHO", new Vector3(2.95f, 1.2f, 1.42f), 0, .25f, teal, storage.transform);
            var storageStation = storage.AddComponent<StorageStation>(); storageStation.stationName = "Kho nguyên liệu";

            Decor(room);
            var player = new GameObject("Player");
            player.layer = 2; // Ignore Raycast: interaction rays must not hit the player's capsule.
            player.transform.position = new Vector3(-2, .04f, 0);
            player.transform.rotation = Quaternion.Euler(0, -26.565f, 0);
            var controller = player.AddComponent<CharacterController>();
            controller.height = 1.8f; controller.center = new Vector3(0, .9f, 0); controller.radius = .3f;
            controller.stepOffset = .25f; controller.skinWidth = .03f;
            var fps = new GameObject("FPSCamera").AddComponent<Camera>();
            fps.transform.SetParent(player.transform, false); fps.transform.localPosition = new Vector3(0, 1.65f, 0);
            fps.transform.localRotation = Quaternion.Euler(14, 0, 0); fps.fieldOfView = 72; fps.nearClipPlane = .05f; fps.tag = "MainCamera";
            fps.gameObject.AddComponent<AudioListener>();
            var movement = player.AddComponent<FPSController>(); movement.cameraTransform = fps.transform;
            var interaction = player.AddComponent<PlayerInteraction>(); interaction.fpsCamera = fps;
            var overhead = new GameObject("BuildCamera").AddComponent<Camera>();
            overhead.transform.SetPositionAndRotation(new Vector3(0, 18, 0), Quaternion.Euler(90, 0, 0));
            overhead.orthographic = true; overhead.orthographicSize = 8; overhead.nearClipPlane = .1f;
            overhead.gameObject.AddComponent<AudioListener>(); overhead.gameObject.SetActive(false);
            var manager = new GameObject("GameManager").AddComponent<CameraModeManager>();
            manager.fpsCamera = fps; manager.buildCamera = overhead; manager.playerController = movement;
            var hud = CreateHUD(manager, interaction, grill); storageStation.hud = hud;
            var sunlight = new GameObject("Directional Light").AddComponent<Light>();
            sunlight.type = LightType.Directional; sunlight.intensity = 1.1f; sunlight.color = new Color(1f, .92f, .79f);
            sunlight.transform.rotation = Quaternion.Euler(55, -32, 0); sunlight.shadows = LightShadows.Soft;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(.62f, .71f, .75f); RenderSettings.ambientEquatorColor = new Color(.6f, .6f, .53f);
            RenderSettings.ambientGroundColor = new Color(.35f, .36f, .32f);
            Undo.RegisterCreatedObjectUndo(player, "Create restaurant prototype");
            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) }
                .Concat(EditorBuildSettings.scenes.Where(s => s.path != ScenePath)).ToArray();
            AssetDatabase.SaveAssets();
            Selection.activeGameObject = player;
            if (SceneView.lastActiveSceneView != null)
                SceneView.lastActiveSceneView.LookAt(new Vector3(0, 0, 0), Quaternion.Euler(55, 0, 0), 12);
            Debug.Log("Restaurant prototype created: " + ScenePath);
        }

        private static void PrepareFont()
        {
            const string sourcePath = "Assets/_Game/UI/Fonts/Arial.ttf";
            if (!File.Exists(sourcePath)) File.Copy(Path.Combine(System.Environment.GetFolderPath(System.Environment.SpecialFolder.Fonts), "arial.ttf"), sourcePath);
            AssetDatabase.ImportAsset(sourcePath);
            font = TMP_FontAsset.CreateFontAsset(AssetDatabase.LoadAssetAtPath<Font>(sourcePath), 72, 7,
                UnityEngine.TextCore.LowLevel.GlyphRenderMode.SDFAA, 2048, 2048, AtlasPopulationMode.Dynamic, false);
            font.name = "PrototypeVietnamese";
            string characters = new string(Enumerable.Range(32, 95).Concat(Enumerable.Range(160, 224)).Concat(Enumerable.Range(0x1E00, 256)).Select(c => (char)c).ToArray());
            font.TryAddCharacters(characters, out string missing);
            font.atlasPopulationMode = AtlasPopulationMode.Static;
            AssetDatabase.CreateAsset(font, "Assets/_Game/UI/Fonts/PrototypeVietnamese.asset");
            AssetDatabase.AddObjectToAsset(font.material, font);
            foreach (var texture in font.atlasTextures) AssetDatabase.AddObjectToAsset(texture, font);
            EditorUtility.SetDirty(font);
        }

        private static Material Material(string name, string hex)
        {
            var material = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = name };
            ColorUtility.TryParseHtmlString(hex, out var color); material.color = color;
            material.SetFloat("_Smoothness", .25f);
            AssetDatabase.CreateAsset(material, "Assets/_Game/Materials/" + name + ".mat"); return material;
        }

        private static Transform Root(string name, Transform parent = null)
        {
            var root = new GameObject(name).transform; root.SetParent(parent, false); return root;
        }

        private static GameObject Cube(string name, Vector3 position, Vector3 scale, Material material, Transform parent, bool collider = true)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube); go.name = name; go.transform.SetParent(parent, false);
            go.transform.position = position; go.transform.localScale = scale; go.GetComponent<Renderer>().sharedMaterial = material;
            if (!collider) Object.DestroyImmediate(go.GetComponent<Collider>()); return go;
        }

        private static GameObject StationBody(string name, Vector3 at, Transform parent)
        {
            var station = Root(name, parent);
            Cube("Steel cabinet", at + new Vector3(0, .6f, 0), new Vector3(1.5f, 1.2f, 1), steel, station);
            Cube("Kickboard", at + new Vector3(0, .15f, -.51f), new Vector3(1.5f, .3f, .04f), dark, station, false);
            return station.gameObject;
        }

        private static GameObject Burger(string name, Vector3 at, bool assembled, Transform parent)
        {
            var root = Root(name, parent);
            int layers = assembled ? 4 : 1;
            for (int i = 0; i < layers; i++)
            {
                var part = GameObject.CreatePrimitive(PrimitiveType.Cylinder); part.name = "Burger layer " + i;
                part.transform.SetParent(root, false); part.transform.position = at + Vector3.up * i * .075f;
                part.transform.localScale = new Vector3(.42f, i == 3 ? .065f : .035f, .42f);
                part.GetComponent<Renderer>().sharedMaterial = !assembled ? meat : i == 0 || i == 3 ? bun : i == 1 ? meat : green;
                Object.DestroyImmediate(part.GetComponent<Collider>());
            }
            return root.gameObject;
        }

        private static void Sign(string text, Vector3 position, float yaw, float size, Material color, Transform parent)
        {
            var sign = new GameObject("Sign / " + text).AddComponent<TextMeshPro>(); sign.transform.SetParent(parent, false);
            sign.transform.SetPositionAndRotation(position, Quaternion.Euler(0, yaw, 0));
            sign.font = font; sign.fontSize = 5; sign.text = text; sign.color = color.color; sign.alignment = TextAlignmentOptions.Center;
            sign.rectTransform.sizeDelta = new Vector2(24, 3); sign.transform.localScale = Vector3.one * size;
        }

        private static void Decor(Transform room)
        {
            var plaza = Root("Entrance and outdoor boundary");
            Cube("Outdoor ground", new Vector3(0, -.22f, 0), new Vector3(24, .2f, 22), steel, plaza);
            Cube("Boundary back", new Vector3(0, .6f, 11), new Vector3(24, 1.4f, .3f), teal, plaza);
            Cube("Boundary front", new Vector3(0, .6f, -11), new Vector3(24, 1.4f, .3f), teal, plaza);
            Cube("Boundary left", new Vector3(-12, .6f, 0), new Vector3(.3f, 1.4f, 22), teal, plaza);
            Cube("Boundary right", new Vector3(12, .6f, 0), new Vector3(.3f, 1.4f, 22), teal, plaza);
            Cube("Welcome mat", new Vector3(0, .015f, -4.45f), new Vector3(1.8f, .02f, .7f), orange, room, false);
            foreach (float x in new[] { -3.8f, 3.8f })
            {
                Cube("Table", new Vector3(x, .8f, -3), new Vector3(1.35f, .12f, 1.05f), wood, room);
                Cube("Table leg", new Vector3(x, .4f, -3), new Vector3(.15f, .8f, .15f), dark, room);
                foreach (float z in new[] { -3.9f, -2.1f })
                {
                    Cube("Dining stool", new Vector3(x, .45f, z), new Vector3(.55f, .12f, .55f), orange, room);
                    Cube("Stool leg", new Vector3(x, .2f, z), new Vector3(.14f, .4f, .14f), dark, room);
                }
            }
            foreach (float x in new[] { -5.3f, 5.3f })
            {
                Cube("Planter", new Vector3(x, .3f, -4), new Vector3(.6f, .6f, .6f), cream, room);
                Cube("Plant", new Vector3(x, .9f, -4), new Vector3(.55f, .7f, .55f), green, room, false);
            }
        }

        private static PrototypeHUD CreateHUD(CameraModeManager modes, PlayerInteraction interaction, CookingStation grill)
        {
            var canvas = new GameObject("GameUI", typeof(Canvas), typeof(UnityEngine.UI.CanvasScaler), typeof(UnityEngine.UI.GraphicRaycaster));
            canvas.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvas.GetComponent<UnityEngine.UI.CanvasScaler>();
            scaler.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1600, 900); scaler.matchWidthOrHeight = .5f;
            var hud = canvas.AddComponent<PrototypeHUD>(); hud.modes = modes; hud.interaction = interaction; hud.grill = grill;
            var header = Panel("Brand", canvas.transform, new Vector2(0, 1), new Vector2(28, -28), new Vector2(410, 94));
            Label("Title", header, "BẾP NHỎ", 32, new Vector2(18, -10), new Vector2(375, 44), new Color(1f, .72f, .4f));
            Label("Subtitle", header, "FAST FOOD / PROTOTYPE 01", 16, new Vector2(20, -57), new Vector2(375, 25), Color.white);
            var mode = Panel("Camera mode", canvas.transform, new Vector2(1, 1), new Vector2(-28, -28), new Vector2(380, 94));
            hud.modeText = Label("Mode", mode, "", 19, new Vector2(18, -15), new Vector2(344, 70), Color.white);
            var task = Panel("Objective", canvas.transform, new Vector2(0, 0), new Vector2(28, 116), new Vector2(470, 112));
            hud.objectiveText = Label("Objective text", task, "", 20, new Vector2(18, -15), new Vector2(434, 90), Color.white);
            var keys = Panel("Controls", canvas.transform, new Vector2(0, 0), new Vector2(28, 28), new Vector2(470, 76));
            Label("Key hints", keys, "WASD  Di chuyển    /    CHUỘT  Nhìn quanh\nE  Tương tác    /    TAB  Tổng quan    /    ESC  Mở chuột", 17, new Vector2(18, -10), new Vector2(434, 60), Color.white);
            var progress = Panel("Grill progress", canvas.transform, new Vector2(1, 0), new Vector2(-28, 28), new Vector2(370, 76));
            hud.cookingText = Label("Grill status", progress, "", 16, new Vector2(16, -10), new Vector2(340, 30), Color.white);
            var track = Panel("Track", progress, new Vector2(0, 1), new Vector2(16, -48), new Vector2(338, 8));
            track.GetComponent<UnityEngine.UI.Image>().color = new Color(.26f, .36f, .35f);
            var fill = Panel("Progress fill", track, new Vector2(0, 1), Vector2.zero, new Vector2(338, 8));
            hud.progressFill = fill.GetComponent<UnityEngine.UI.Image>(); hud.progressFill.color = new Color(1f, .62f, .27f);
            hud.progressFill.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
            hud.progressFill.type = UnityEngine.UI.Image.Type.Filled; hud.progressFill.fillMethod = UnityEngine.UI.Image.FillMethod.Horizontal; hud.progressFill.fillAmount = 0;
            var prompt = Panel("Interaction prompt", canvas.transform, new Vector2(.5f, 0), new Vector2(0, 247), new Vector2(740, 84));
            hud.promptText = Label("Prompt", prompt, "", 21, new Vector2(16, -10), new Vector2(708, 66), Color.white); hud.promptText.alignment = TextAlignmentOptions.Center;
            var cross = Panel("Crosshair", canvas.transform, new Vector2(.5f, .5f), Vector2.zero, new Vector2(5, 5));
            cross.GetComponent<UnityEngine.UI.Image>().color = Color.white; hud.crosshair = cross.gameObject;
            return hud;
        }

        private static RectTransform Panel(string name, Transform parent, Vector2 anchor, Vector2 position, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(UnityEngine.UI.Image));
            var rect = go.GetComponent<RectTransform>(); rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = anchor; rect.pivot = anchor; rect.anchoredPosition = position; rect.sizeDelta = size;
            var image = go.GetComponent<UnityEngine.UI.Image>(); image.color = new Color(.06f, .16f, .16f, .94f); image.raycastTarget = false;
            return rect;
        }

        private static TMP_Text Label(string name, Transform parent, string text, int size, Vector2 position, Vector2 bounds, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            var rect = go.GetComponent<RectTransform>(); rect.SetParent(parent, false); rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0, 1);
            rect.anchoredPosition = position; rect.sizeDelta = bounds;
            var label = go.GetComponent<TextMeshProUGUI>(); label.font = font; label.text = text; label.fontSize = size;
            label.color = color; label.enableAutoSizing = false; label.raycastTarget = false; return label;
        }
    }
}
