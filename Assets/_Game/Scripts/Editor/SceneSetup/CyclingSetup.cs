using System.Linq;
using System.IO;
using UnityEngine;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using Object=UnityEngine.Object;
namespace FastFoodPrototype.Editor
{
    public static class CyclingSetup
    {
        public const string Output="Assets/_Game/cycling/Generated/";
        static Bounds Bounds(GameObject g){var rs=g.GetComponentsInChildren<Renderer>();var b=rs[0].bounds;foreach(var r in rs.Skip(1))b.Encapsulate(r.bounds);return b;}
        [MenuItem("Fast Food Prototype/Cycling/Build IUH Cycling Preview")]
        public static void Build()
        {
            if(EditorApplication.isPlaying)throw new System.Exception("Stop Play first");
            Directory.CreateDirectory(Output);AssetDatabase.Refresh();
            string path=Output+"Cycling.controller";
            var ctrl=AssetDatabase.LoadAssetAtPath<AnimatorController>(path);
            if(!ctrl)
            {
                ctrl=AnimatorController.CreateAnimatorControllerAtPath(path);
                foreach(var p in AssetDatabase.FindAssets("t:Model",new[]{"Assets/_Game/cycling/free_cycle_animation"}).Select(AssetDatabase.GUIDToAssetPath))
                {
                    var c=AssetDatabase.LoadAllAssetsAtPath(p).OfType<AnimationClip>().First(x=>!x.name.StartsWith("__"));
                    var s=ctrl.layers[0].stateMachine.AddState(c.name);s.motion=c;
                    if(c.name.Contains("Pedal"))ctrl.layers[0].stateMachine.defaultState=s;
                }
                ctrl.layers[0].iKPass=true;
            }
            var previous=SceneManager.GetActiveScene();
            var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Additive);
            var root=new GameObject("IUH_Cyclist");
            var hero=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/IUHStudent/Prefabs/IUH_Student_Female.prefab"),root.transform);
            hero.name="Rider";var old=hero.GetComponent<IUHAnimationPreview>();if(old)Object.DestroyImmediate(old);
            var a=hero.GetComponent<Animator>();a.runtimeAnimatorController=ctrl;a.applyRootMotion=false;a.cullingMode=AnimatorCullingMode.AlwaysAnimate;
            a.Rebind();a.Play("Relaxed_Pedal_Seated_Loop",0,.25f);a.Update(.001f);
            var bikeHolder=new GameObject("Bicycle");bikeHolder.transform.SetParent(root.transform,false);
            var bike=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/cycling/cycle/source/Cycle.fbx"),bikeHolder.transform);
            var bikeAnimator=bike.GetComponent<Animator>();if(bikeAnimator)Object.DestroyImmediate(bikeAnimator);
            bike.transform.localRotation=Quaternion.Euler(0,90,0);
            var bounds=Bounds(bike);bike.transform.localScale*=1.85f/Mathf.Max(bounds.size.x,bounds.size.z);
            bounds=Bounds(bike);bike.transform.position-=new Vector3(bounds.center.x,bounds.min.y,bounds.center.z);
            foreach(var r in bike.GetComponentsInChildren<Renderer>())
            {
                r.sharedMaterials=r.sharedMaterials.Select(m=>Convert(m)).ToArray();
            }
            var preview=root.AddComponent<CyclingPreview>();preview.rider=a;
            preview.states=ctrl.layers[0].stateMachine.states.Select(s=>s.state.name).ToArray();
            PrefabUtility.SaveAsPrefabAsset(root,Output+"IUH_Cyclist.prefab");
            var cam=new GameObject("Main Camera").AddComponent<Camera>();cam.tag="MainCamera";cam.transform.position=new Vector3(3.3f,1.8f,3.1f);cam.transform.LookAt(new Vector3(0,1,0));cam.fieldOfView=38;cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=new Color(.09f,.12f,.16f);cam.gameObject.AddComponent<AudioListener>();
            var light=new GameObject("Key light").AddComponent<Light>();light.type=LightType.Directional;light.intensity=2;light.transform.rotation=Quaternion.Euler(35,-35,0);
            var fill=new GameObject("Fill light").AddComponent<Light>();fill.type=LightType.Directional;fill.intensity=.7f;fill.transform.rotation=Quaternion.Euler(30,140,0);
            var floor=GameObject.CreatePrimitive(PrimitiveType.Cube);floor.name="Preview floor";floor.transform.position=new Vector3(0,-.06f,0);floor.transform.localScale=new Vector3(8,.1f,8);
            EditorSceneManager.SaveScene(scene,Output+"Cycling_Preview.unity");
            Debug.Log("Cycling preview built; hips="+a.GetBoneTransform(HumanBodyBones.Hips).position+" leftHand="+a.GetBoneTransform(HumanBodyBones.LeftHand).position+" leftFoot="+a.GetBoneTransform(HumanBodyBones.LeftFoot).position+" bike="+Bounds(bike));
            SceneManager.SetActiveScene(previous);
        }
        static Material Convert(Material source)
        {
            if(!source)return null;
            string p=Output+source.name.Replace("/","_")+".mat";var m=AssetDatabase.LoadAssetAtPath<Material>(p);if(m)return m;
            m=new Material(Shader.Find("Universal Render Pipeline/Lit"));m.color=source.HasProperty("_Color")?source.color:Color.gray;
            if(source.mainTexture)m.mainTexture=source.mainTexture;
            AssetDatabase.CreateAsset(m,p);return m;
        }
    }
}
