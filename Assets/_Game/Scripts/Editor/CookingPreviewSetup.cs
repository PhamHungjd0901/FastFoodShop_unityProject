using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace FastFoodPrototype.Editor
{
    public static class CookingPreviewSetup
    {
        public const string Folder = "Assets/_Game/CookingPreview";
        public const string ScenePath = Folder + "/Generated/Cooking_Preview.unity";
        const string Vendor = "Assets/EEJANAI_Team/CookingAnimations/Animations/";
        const string Kitchen = "Assets/Pandazole_Ultimate_Pack/Pandazole Kitchen Food/Prefabs/";

        [MenuItem("Fast Food Prototype/Cooking/Open Cooking Preview")]
        public static void Open()
        {
            if (EditorApplication.isPlaying) { Debug.LogWarning("Dừng Play trước khi mở scene thử nấu ăn."); return; }
            if (!AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath)) { Build(); return; }
            var current = SceneManager.GetActiveScene(); if (current.isDirty && !string.IsNullOrEmpty(current.path)) EditorSceneManager.SaveScene(current);
            EditorSceneManager.OpenScene(ScenePath);
            Selection.activeObject = AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath);
        }

        [MenuItem("Fast Food Prototype/Cooking/Show Cooking Preview Folder")]
        public static void ShowFolder()
        {
            Selection.activeObject = AssetDatabase.LoadAssetAtPath<DefaultAsset>(Folder);
            EditorGUIUtility.PingObject(Selection.activeObject);
        }

        internal static void Directory(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            int at = path.LastIndexOf('/'); Directory(path.Substring(0, at));
            AssetDatabase.CreateFolder(path.Substring(0, at), path.Substring(at + 1));
        }

        internal static Material Material(string name, Color color, float metallic = 0)
        {
            string path = Folder + "/Generated/" + name + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!m) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, path); }
            m.SetColor("_BaseColor", color); m.SetFloat("_Metallic", metallic); m.SetFloat("_Smoothness", metallic > 0 ? .65f : .3f);
            return m;
        }

        internal static Transform Primitive(string name, Transform parent, PrimitiveType type, Vector3 position, Vector3 scale, Material material)
        {
            var go = GameObject.CreatePrimitive(type); Undo.RegisterCreatedObjectUndo(go, "Build cooking preview"); go.name = name;
            go.transform.SetParent(parent, false); go.transform.localPosition = position; go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = material; Object.DestroyImmediate(go.GetComponent<Collider>());
            return go.transform;
        }

        static Bounds Bounds(GameObject go)
        {
            var renderers = go.GetComponentsInChildren<Renderer>(true);
            var b = renderers[0].bounds; foreach (var r in renderers) b.Encapsulate(r.bounds); return b;
        }

        static Transform Model(string name, string path, Transform parent, float size, bool fitHeight, Material material)
        {
            var root = new GameObject(name).transform; root.SetParent(parent, false);
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (!prefab) throw new InvalidOperationException("Missing prop: " + path);
            var model = (GameObject)PrefabUtility.InstantiatePrefab(prefab, root); model.transform.localPosition = Vector3.zero;
            var b = Bounds(model); model.transform.localScale *= size / (fitHeight ? b.size.y : Mathf.Max(b.size.x, b.size.z));
            b = Bounds(model); model.transform.position -= new Vector3(b.center.x - root.position.x, b.min.y - root.position.y, b.center.z - root.position.z);
            foreach (var c in model.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);
            if (material) foreach (var r in model.GetComponentsInChildren<Renderer>(true)) r.sharedMaterials = r.sharedMaterials.Select(_ => material).ToArray();
            return root;
        }

        internal static AnimationClip CopyClip(string source, string target)
        {
            string path = Folder + "/Animations/" + target + ".anim";
            if (!AssetDatabase.LoadAssetAtPath<AnimationClip>(path) && !AssetDatabase.CopyAsset(Vendor + source + ".anim", path)) throw new InvalidOperationException("Cannot copy " + source);
            return AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
        }

        static void GripData(CookingPropContact props)
        {
            var source = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/EEJANAI_Team/CookingAnimations/FBX/Plating Food (serving).fbx");
            var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(Vendor + "Plating Food (serving).anim");
            foreach (bool left in new[] { true, false })
            {
                string side = left ? "Left" : "Right";
                var all = source.GetComponentsInChildren<Transform>(true);
                var hand = all.First(t => t.name.EndsWith(":" + side + "Hand"));
                var middle = all.First(t => t.name.EndsWith(":" + side + "HandMiddle1"));
                var index = all.First(t => t.name.EndsWith(":" + side + "HandIndex1"));
                var pinky = all.First(t => t.name.EndsWith(":" + side + "HandPinky1"));
                var forward = hand.InverseTransformDirection(middle.position - hand.position).normalized;
                var across = hand.InverseTransformDirection(pinky.position - index.position).normalized;
                var normal = left ? Vector3.Cross(across, forward) : Vector3.Cross(forward, across);
                var frame = Quaternion.LookRotation(forward, normal);
                string node = left ? "Bowl_Apt_01" : "Toothbrush_01";
                Func<string, float, float> value = (property, fallback) =>
                {
                    var binding = AnimationUtility.GetCurveBindings(clip).FirstOrDefault(b => b.path.EndsWith("/" + node) && b.propertyName == property);
                    return string.IsNullOrEmpty(binding.path) ? fallback : AnimationUtility.GetEditorCurve(clip, binding).Evaluate(0);
                };
                var position = new Vector3(value("m_LocalPosition.x", 0), value("m_LocalPosition.y", 0), value("m_LocalPosition.z", 0));
                var rotation = new Quaternion(value("m_LocalRotation.x", 0), value("m_LocalRotation.y", 0), value("m_LocalRotation.z", 0), value("m_LocalRotation.w", 1));
                if (left) props.bowlGrip = Quaternion.Inverse(frame) * position;
                else { props.spoonGrip = Quaternion.Inverse(frame) * position; props.spoonRotation = Quaternion.Inverse(frame) * rotation; }
            }
        }

        [MenuItem("Fast Food Prototype/Cooking/Rebuild Cooking Preview")]
        public static void Build()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Dừng Play trước.");
            var old = SceneManager.GetActiveScene(); if (old.isDirty && !string.IsNullOrEmpty(old.path)) EditorSceneManager.SaveScene(old);
            Directory(Folder + "/Animations"); Directory(Folder + "/Generated");
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var root = new GameObject("IUH_Cooking_TestRig"); Undo.RegisterCreatedObjectUndo(root, "Build cooking test rig");
            var hero = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/IUHStudent/Prefabs/IUH_Student_Female.prefab"), root.transform);
            PrefabUtility.UnpackPrefabInstance(hero, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            hero.name = "IUH_CookingCharacter"; hero.transform.localPosition = new Vector3(0, .02f, 0);
            foreach (var p in hero.GetComponentsInChildren<IUHAnimationPreview>(true)) Object.DestroyImmediate(p);
            var actor = hero.GetComponent<Animator>(); actor.runtimeAnimatorController = null; actor.applyRootMotion = false; actor.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            var preview = root.AddComponent<CookingActionPreview>(); preview.actor = actor;
            var props = root.AddComponent<CookingPropContact>(); props.preview = preview; props.actor = actor; preview.props = props;
            preview.clips = CookingIntegrationSetup.Entries();
            var white = Material("Ceramic", new Color(.9f,.91f,.88f)); var metal = Material("Cutlery", new Color(.58f,.62f,.65f), .8f);
            var dark = Material("Furniture", new Color(.12f,.16f,.18f)); var wood = Material("Countertop", new Color(.53f,.34f,.20f));
            var riceMat = Material("Rice", new Color(.91f,.77f,.43f)); var coffee = Material("Drink", new Color(.22f,.08f,.025f));
            props.bowl = Model("Left hand bowl", "Assets/Styloo/3D Food Asset Pack/Prefabs/ramenbowl.prefab", root.transform, .21f, false, white);
            var rice = Model("Food in bowl", Kitchen + "Food_Cooked Rice.prefab", props.bowl, .13f, false, riceMat); rice.localPosition = new Vector3(0,.042f,0);
            props.spoon = new GameObject("Right hand spoon").transform; props.spoon.SetParent(root.transform, false);
            Primitive("Spoon handle", props.spoon, PrimitiveType.Cube, new Vector3(0,0,.015f), new Vector3(.014f,.008f,.13f), metal);
            Primitive("Spoon bowl", props.spoon, PrimitiveType.Sphere, new Vector3(0,0,.11f), new Vector3(.043f,.009f,.065f), metal);
            props.cup = Model("Right hand cup", Kitchen + "Prop_Cup_03.prefab", root.transform, .12f, true, white);
            Primitive("Liquid", props.cup, PrimitiveType.Cylinder, new Vector3(0,.103f,0), new Vector3(.06f,.001f,.06f), coffee);
            props.counter = new GameObject("Serving counter").transform; props.counter.SetParent(root.transform, false);
            Primitive("Countertop", props.counter, PrimitiveType.Cube, new Vector3(.15f,.98f,.68f), new Vector3(1.15f,.06f,.6f), wood);
            foreach (float x in new[]{-.3f,.6f}) foreach(float z in new[]{.45f,.9f}) Primitive("Counter leg",props.counter,PrimitiveType.Cube,new Vector3(x,.47f,z),new Vector3(.055f,.94f,.055f),dark);
            props.counter.localPosition=new Vector3(0,0,-.08f);
            props.receivingPlate = Model("Receiving plate", Kitchen + "Prop_Plate_01.prefab", root.transform, .25f, false, white); props.receivingPlate.localPosition = new Vector3(.20f,1.01f,.44f);
            props.servedFood = Model("Food on receiving plate", Kitchen + "Food_Cooked Rice.prefab", props.receivingPlate, .12f, false, riceMat); props.servedFood.localPosition = new Vector3(0,.012f,0);
            props.chair = new GameObject("Eating chair").transform; props.chair.SetParent(root.transform, false);
            Primitive("Seat",props.chair,PrimitiveType.Cube,Vector3.zero,new Vector3(.43f,.055f,.43f),wood);
            Primitive("Backrest",props.chair,PrimitiveType.Cube,new Vector3(0,.22f,-.19f),new Vector3(.43f,.42f,.045f),wood);
            props.chairLegs = new[]{new Vector3(-.17f,-.25f,-.17f),new Vector3(.17f,-.25f,-.17f),new Vector3(-.17f,-.25f,.17f),new Vector3(.17f,-.25f,.17f)}.Select(at=>Primitive("Chair leg",props.chair,PrimitiveType.Cube,at,new Vector3(.045f,.5f,.045f),dark)).ToArray();
            GripData(props);
            props.spoonGrip=Vector3.zero; props.spoonEulerOffset=new Vector3(0,180,0);
            CookingIntegrationSetup.BuildTools(props,root.transform);
            var cameraObject = new GameObject("Cooking Preview Camera"); cameraObject.transform.SetParent(root.transform,false); var camera=cameraObject.AddComponent<Camera>();cameraObject.AddComponent<AudioListener>();camera.tag="MainCamera";camera.fieldOfView=42;camera.nearClipPlane=.05f;camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new Color(.08f,.105f,.13f);camera.rect=new Rect(.28f,0,.72f,1);preview.previewCamera=camera;
            camera.transform.position=new Vector3(2,1.65f,3);camera.transform.LookAt(new Vector3(0,.9f,.1f));
            Primitive("Studio floor",null,PrimitiveType.Cube,new Vector3(0,-.055f,0),new Vector3(8,.1f,8),Material("Studio",new Color(.17f,.21f,.24f)));
            Light("Studio key",new Vector3(35,-35,0),1.3f,Color.white);Light("Studio fill",new Vector3(25,140,0),.7f,new Color(.65f,.8f,1));
            RenderSettings.ambientMode=UnityEngine.Rendering.AmbientMode.Flat;RenderSettings.ambientLight=new Color(.48f,.49f,.52f);
            preview.Select(4); preview.Scrub(preview.Duration*.5f);
            var mouth=new GameObject("Mouth contact").transform;mouth.SetParent(actor.GetBoneTransform(HumanBodyBones.Head),false);
            mouth.position=actor.GetBoneTransform(HumanBodyBones.Head).position+actor.transform.up*-.025f+actor.transform.forward*.13f;props.mouth=mouth;
            preview.Select(0);
            props.bowl.position=actor.GetBoneTransform(HumanBodyBones.LeftHand).position+props.PalmFrame(true)*props.bowlGrip;
            props.spoon.SetPositionAndRotation(actor.GetBoneTransform(HumanBodyBones.RightHand).position+props.PalmFrame(false)*props.spoonGrip,props.PalmFrame(false)*props.spoonRotation);
            preview.ReleaseGraph();
            CookingIntegrationSetup.BuildLibraryAndProps(root,preview);
            PrefabUtility.SaveAsPrefabAsset(root,Folder+"/Generated/IUH_Cooking_TestRig.prefab");
            EditorSceneManager.SaveScene(scene,ScenePath);AssetDatabase.SaveAssets();
            Selection.activeGameObject=root;if(SceneView.lastActiveSceneView)SceneView.lastActiveSceneView.FrameSelected();
            Debug.Log("Cooking preview created: "+ScenePath+"; "+preview.clips.Length+" clips in "+Folder+"/Animations");
        }

        static void Light(string name,Vector3 euler,float intensity,Color color)
        {
            var light=new GameObject(name).AddComponent<Light>();light.type=LightType.Directional;light.transform.rotation=Quaternion.Euler(euler);light.intensity=intensity;light.color=color;
        }
    }
}
