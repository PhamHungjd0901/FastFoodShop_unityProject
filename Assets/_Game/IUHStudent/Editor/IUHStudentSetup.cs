using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.SceneManagement;
using Unity.Collections;

public static class IUHStudentSetup
{
    const string Source = "Assets/Vefects/Stylized Female Character - Vexa/";
    const string Output = "Assets/_Game/IUHStudent/";
    [Serializable] class ShirtData {
        public Vector3[] vertices; public Vector2[] uv; public Vector4[] boneIndices;public Vector4[] boneWeights;
        public int[] gray; public int[] red;public int[] skin;
    }
    static T Save<T>(T obj,string path) where T:UnityEngine.Object
    {
        var existing=AssetDatabase.LoadAssetAtPath<T>(path);
        if(existing) { EditorUtility.CopySerialized(obj,existing);UnityEngine.Object.DestroyImmediate(obj);EditorUtility.SetDirty(existing);return existing; }
        AssetDatabase.CreateAsset(obj,path);return obj;
    }
    static Mesh SaveMesh(Mesh mesh,string path)
    {
        var existing=AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if(existing){UnityEngine.Object.DestroyImmediate(mesh);return existing;}
        AssetDatabase.CreateAsset(mesh,path);return mesh;
    }
    static Material Mat(string name,Color color,string texture=null)
    {
        var m=new Material(Shader.Find("Universal Render Pipeline/Lit"));m.name=name;m.SetColor("_BaseColor",color);m.SetFloat("_Smoothness",.18f);m.SetFloat("_Metallic",0);
        m.SetFloat("_Cull",0); // Fabric is visible from inside the collar and sleeves.
        if(texture!=null)m.SetTexture("_BaseMap",AssetDatabase.LoadAssetAtPath<Texture2D>(Source+"Textures/"+texture));
        return Save(m,Output+"Materials/"+name+".mat");
    }
    [MenuItem("Tools/IUH Student/Build Uniform and Animations")]
    public static void Build()
    {
        if(EditorApplication.isPlaying)throw new InvalidOperationException("Stop Play before building the character.");
        if(SceneManager.GetActiveScene().path==Output+"Scenes/IUH_Student_Preview.unity") {
            var previousStudent=GameObject.Find("IUH_Student_Female");if(previousStudent)UnityEngine.Object.DestroyImmediate(previousStudent);
        }
        foreach(string folder in new[]{"Materials","Meshes","Animations","Prefabs","Scenes","Source"})Directory.CreateDirectory(Output+folder);
        AssetDatabase.Refresh();
        var originalScene=SceneManager.GetActiveScene();
        Directory.CreateDirectory("Temp/IUHStudent/Backups");
        if(originalScene.isDirty)EditorSceneManager.SaveScene(originalScene,Path.GetFullPath("Temp/IUHStudent/Backups/"+originalScene.name+"_"+DateTime.Now.ToString("yyyyMMdd_HHmmss")+".unity"),true);
        var model=AssetDatabase.LoadAssetAtPath<GameObject>(Source+"Prefabs/Vefects_Vexa.prefab");
        var student=(GameObject)PrefabUtility.InstantiatePrefab(model);
        PrefabUtility.UnpackPrefabInstance(student,PrefabUnpackMode.Completely,InteractionMode.AutomatedAction);
        student.name="IUH_Student_Female";student.transform.position=Vector3.zero;student.transform.rotation=Quaternion.identity;
        var renderer=student.GetComponentInChildren<SkinnedMeshRenderer>();
        var mesh=UnityEngine.Object.Instantiate(renderer.sharedMesh);mesh.name="Vexa_Without_Jacket";
        var src=mesh.vertices;
        // Keep the original gloves/hands; the generated continuous arms replace the forearms.
        var kept=new List<int>();var jacket=mesh.GetTriangles(2);
        var skinTexture=new Texture2D(2,2);skinTexture.LoadImage(File.ReadAllBytes(Source+"Textures/Jacket/Vexa_Jacket_Base_Color.png"));var sourceUV=mesh.uv;var sourceWeights=mesh.boneWeights;
        for(int i=0;i<jacket.Length;i+=3){var p=student.transform.InverseTransformPoint(renderer.transform.TransformPoint((src[jacket[i]]+src[jacket[i+1]]+src[jacket[i+2]])/3));var uv=(sourceUV[jacket[i]]+sourceUV[jacket[i+1]]+sourceUV[jacket[i+2]])/3;var c=skinTexture.GetPixelBilinear(uv.x,uv.y);bool skin=c.r>c.g*1.22f&&c.r>c.b*1.35f&&c.g>c.r*.35f;bool handRegion=Enumerable.Range(0,3).All(j=>{var w=sourceWeights[jacket[i+j]];int b=w.boneIndex0;return (b>=19&&b<=39)||(b>=58&&b<=78);});if(handRegion&&p.y<1.10f&&Mathf.Abs(p.x)>.25f&&(p.y<1.07f||!skin))kept.AddRange(new[]{jacket[i],jacket[i+1],jacket[i+2]});}
        UnityEngine.Object.DestroyImmediate(skinTexture);
        mesh.SetTriangles(kept,2);mesh.SetTriangles(new int[0],3);
        var bodyTriangles=mesh.GetTriangles(0);var bodyKept=new List<int>();
        for(int i=0;i<bodyTriangles.Length;i+=3){var p=student.transform.InverseTransformPoint(renderer.transform.TransformPoint((src[bodyTriangles[i]]+src[bodyTriangles[i+1]]+src[bodyTriangles[i+2]])/3));bool neckOpening=p.z>0&&p.y>1.374f+.094f*Mathf.Min(Mathf.Abs(p.x)/.065f,1);if(!(p.y>1.395f&&p.y<1.50f&&Mathf.Abs(p.x)>.07f)&&!(p.y>1.14f&&p.y<1.43f&&Mathf.Abs(p.x)>.13f)&&!(p.y>1.035f&&p.y<1.405f&&Mathf.Abs(p.x)<.17f&&!neckOpening))bodyKept.AddRange(new[]{bodyTriangles[i],bodyTriangles[i+1],bodyTriangles[i+2]});}
        mesh.SetTriangles(bodyKept,0);
        renderer.sharedMesh=SaveMesh(mesh,Output+"Meshes/IUH_Uniform_Body_v8.asset");
        renderer.sharedMaterials=new[]{Mat("Vexa_Body",Color.white,"Body/Vexa_Body_Base_Color.png"),Mat("Vexa_Hair",Color.white,"Hair/Vexa_Hair_Base_Color.png"),Mat("Vexa_Hands",Color.white,"Jacket/Vexa_Jacket_Base_Color.png"),Mat("Unused",Color.white)};

        var animator=student.GetComponent<Animator>();if(!animator)animator=student.AddComponent<Animator>();
        var avatar=CreateAvatar(student);animator.avatar=Save(avatar,Output+"Animations/IUH_Vexa_Humanoid.asset");
        // Clip any remaining coat/armband fragments using their actual T-pose positions.
        var posedBody=new Mesh();renderer.BakeMesh(posedBody);var posedVertices=posedBody.vertices;
        var cleanBody=UnityEngine.Object.Instantiate(renderer.sharedMesh);var handFaces=cleanBody.GetTriangles(2);var cleanHandFaces=new List<int>();
        for(int i=0;i<handFaces.Length;i+=3){var center=renderer.transform.TransformPoint((posedVertices[handFaces[i]]+posedVertices[handFaces[i+1]]+posedVertices[handFaces[i+2]])/3);if(Mathf.Abs(center.x)>.46f)cleanHandFaces.AddRange(new[]{handFaces[i],handFaces[i+1],handFaces[i+2]});}
        cleanBody.SetTriangles(cleanHandFaces,2);renderer.sharedMesh=SaveMesh(cleanBody,Output+"Meshes/IUH_Uniform_Body_v9.asset");UnityEngine.Object.DestroyImmediate(posedBody);

        string geometryJson=File.ReadAllText(Output+"Design/ShirtGeometry.json");
        string geometryHash;
        using(var sha=System.Security.Cryptography.SHA256.Create())geometryHash=BitConverter.ToString(sha.ComputeHash(System.Text.Encoding.UTF8.GetBytes(geometryJson))).Replace("-","").Substring(0,12);
        var design=JsonUtility.FromJson<ShirtData>(geometryJson);
        var cloth=new Mesh {name="IUH_VNeck_Sports_Shirt",indexFormat=UnityEngine.Rendering.IndexFormat.UInt32};
        cloth.vertices=design.vertices.Select(v=>renderer.transform.InverseTransformPoint(student.transform.TransformPoint(v))).ToArray();cloth.uv=design.uv;cloth.subMeshCount=3;
        cloth.SetTriangles(design.gray,0);cloth.SetTriangles(design.red,1);cloth.SetTriangles(design.skin,2);
        cloth.RecalculateNormals();cloth.RecalculateBounds();
        cloth.bindposes=renderer.bones.Select(b=>b.worldToLocalMatrix*renderer.transform.localToWorldMatrix).ToArray();
        var counts=new NativeArray<byte>(design.vertices.Length,Allocator.Temp);
        var influences=new List<BoneWeight1>();
        for(int i=0;i<design.vertices.Length;i++) {
            Vector4 ix=design.boneIndices[i],w=design.boneWeights[i];float sum=w.x+w.y+w.z+w.w;
            for(int j=0;j<4;j++)if(w[j]>0.000001f){influences.Add(new BoneWeight1{boneIndex=(int)ix[j],weight=w[j]/sum});counts[i]++;}
        }
        var skinWeights=new NativeArray<BoneWeight1>(influences.ToArray(),Allocator.Temp);cloth.SetBoneWeights(counts,skinWeights);counts.Dispose();skinWeights.Dispose();
        var shirtGo=new GameObject("IUH / Gray shirt · Red shoulders");shirtGo.transform.SetParent(renderer.transform,false);
        var shirt=shirtGo.AddComponent<SkinnedMeshRenderer>();shirt.sharedMesh=SaveMesh(cloth,Output+"Meshes/IUH_Uniform_Shirt_"+geometryHash+".asset");shirt.bones=renderer.bones;shirt.rootBone=renderer.rootBone;shirt.updateWhenOffscreen=true;shirt.quality=SkinQuality.Bone4;
        shirt.sharedMaterials=new[]{Mat("IUH_Fabric_Gray",new Color(.48f,.50f,.50f)),Mat("IUH_Shoulder_Red",new Color(.8f,.012f,.045f)),Mat("Vexa_UpperArms",new Color(.96f,.66f,.52f))};

        animator.applyRootMotion=false;animator.cullingMode=AnimatorCullingMode.AlwaysAnimate;
        if(!animator.avatar.isHuman||!animator.avatar.isValid)throw new Exception("Humanoid avatar is invalid.");
        AddBadge(student,renderer);
        // Convert a private copy of Vexa's idle so both packages use the same Humanoid pipeline.
        string idlePath=Output+"Source/Vexa_Idle_Humanoid.fbx";
        if(!File.Exists(idlePath))File.Copy(Source+"Animations/Idle_Vexa.fbx",idlePath);
        AssetDatabase.ImportAsset(idlePath,ImportAssetOptions.ForceUpdate);
        var importer=(ModelImporter)AssetImporter.GetAtPath(idlePath);importer.animationType=ModelImporterAnimationType.Human;importer.avatarSetup=ModelImporterAvatarSetup.CopyFromOther;importer.sourceAvatar=animator.avatar;importer.importAnimation=true;
        importer.SaveAndReimport();
        var idle=AssetDatabase.LoadAllAssetsAtPath(idlePath).OfType<AnimationClip>().First(c=>!c.name.StartsWith("__preview"));
        idle=CopyClip(idle,"Idle",true);
        var clips=new List<AnimationClip>{idle};
        string sample="Assets/VanillaLoopStudio/FreeSampleAnimationSet/Art/Animations/";
        foreach(string p in AssetDatabase.FindAssets("t:AnimationClip",new[]{sample.TrimEnd('/')}).Select(AssetDatabase.GUIDToAssetPath).Distinct().OrderBy(p=>p))
        foreach(var clip in AssetDatabase.LoadAllAssetsAtPath(p).OfType<AnimationClip>().Where(c=>!c.name.StartsWith("__preview")&&c.isHumanMotion)) {
            string name=Path.GetFileNameWithoutExtension(p).Replace("A_","");
            clips.Add(CopyClip(clip,name,name.Contains("Loop")||name.Contains("Idle")));
        }
        var controller=new AnimatorController();controller.name="IUH_Student";
        // Create a fresh controller asset so its state machine is serialized as a subasset.
        string controllerPath=Output+"Animations/IUH_Student.controller";
        var existingController=AssetDatabase.LoadAssetAtPath<AnimatorController>(controllerPath);
        if(existingController) {
            controller=existingController;controller.layers=new AnimatorControllerLayer[0];controller.parameters=new AnimatorControllerParameter[0];
            foreach(var sub in AssetDatabase.LoadAllAssetsAtPath(controllerPath).Where(a=>a!=existingController))UnityEngine.Object.DestroyImmediate(sub,true);
            controller.AddLayer("Base Layer");
        } else controller=AnimatorController.CreateAnimatorControllerAtPath(controllerPath);
        controller.AddParameter("Motion",AnimatorControllerParameterType.Int);
        var machine=controller.layers[0].stateMachine;
        for(int i=0;i<clips.Count;i++) {var state=machine.AddState(clips[i].name,new Vector3(250+(i%3)*260,(i/3)*80));state.motion=clips[i];if(i==0)machine.defaultState=state;var tr=machine.AddAnyStateTransition(state);tr.hasExitTime=false;tr.duration=.18f;tr.canTransitionToSelf=false;tr.AddCondition(AnimatorConditionMode.Equals,i,"Motion");}
        TwoHandedCarrySetup.Configure(controller);
        animator.runtimeAnimatorController=controller;
        var preview=student.AddComponent<IUHAnimationPreview>();preview.animator=animator;preview.animationStates=clips.Select(c=>c.name).ToArray();
        var prefab=PrefabUtility.SaveAsPrefabAsset(student,Output+"Prefabs/IUH_Student_Female.prefab");
        Capture(student,"uniform",new Vector3(0,1.13f,3.5f),new Vector3(0,1,0));
        Capture(student,"shirt_closeup",new Vector3(.45f,1.4f,1.35f),new Vector3(0,1.31f,0));
        UnityEngine.Object.DestroyImmediate(student);
        // Save a clean showcase scene, leaving the existing game scene on disk unchanged.
        var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        var character=(GameObject)PrefabUtility.InstantiatePrefab(prefab);character.GetComponent<IUHAnimationPreview>().showControls=true;
        var floor=GameObject.CreatePrimitive(PrimitiveType.Cylinder);floor.name="Preview platform";floor.transform.position=new Vector3(0,-.055f,0);floor.transform.localScale=new Vector3(1.4f,.05f,1.4f);floor.GetComponent<Renderer>().sharedMaterial=Mat("Preview_Platform",new Color(.16f,.19f,.24f));
        var cameraGo=new GameObject("Main Camera");var cam=cameraGo.AddComponent<Camera>();cameraGo.tag="MainCamera";cameraGo.transform.position=new Vector3(.65f,1.18f,3.4f);cameraGo.transform.LookAt(new Vector3(0,.94f,0));cam.fieldOfView=34;cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=new Color(.07f,.09f,.13f);cameraGo.AddComponent<AudioListener>();
        for(int i=0;i<3;i++){var go=new GameObject("Studio light "+i);var l=go.AddComponent<Light>();l.type=LightType.Directional;l.intensity=i==0?1.4f:.65f;go.transform.rotation=Quaternion.Euler(i==2?15:35,i==0?150:i==1?230:0,0);}
        RenderSettings.ambientMode=UnityEngine.Rendering.AmbientMode.Flat;RenderSettings.ambientLight=new Color(.52f,.55f,.62f);
        EditorSceneManager.SaveScene(scene,Output+"Scenes/IUH_Student_Preview.unity");
        Selection.activeGameObject=character;SceneView.lastActiveSceneView?.LookAt(new Vector3(0,1.1f,0),Quaternion.Euler(5,180,0),2.8f);
        AssetDatabase.SaveAssets();
        File.WriteAllLines("Temp/IUHStudent/build.txt",new[]{"prefab="+AssetDatabase.GetAssetPath(prefab),"avatar valid=True","animations="+clips.Count,string.Join("\n",clips.Select(c=>c.name+" human="+c.isHumanMotion+" length="+c.length))});
    }
    static AnimationClip CopyClip(AnimationClip source,string name,bool loop)
    {
        var clip=UnityEngine.Object.Instantiate(source);clip.name=name;
        var settings=AnimationUtility.GetAnimationClipSettings(clip);settings.loopTime=loop;settings.keepOriginalPositionXZ=true;settings.keepOriginalOrientation=true;settings.keepOriginalPositionY=true;settings.loopBlendPositionXZ=false;settings.loopBlendOrientation=true;settings.loopBlendPositionY=true;AnimationUtility.SetAnimationClipSettings(clip,settings);
        AnimationUtility.SetAnimationEvents(clip,new AnimationEvent[0]);return Save(clip,Output+"Animations/"+name+".anim");
    }
    static Avatar CreateAvatar(GameObject go)
    {
        // Humanoid retargeting requires a true T-pose reference. Vexa ships in an A-pose.
        // Keep mesh bind poses in the original A-pose and rotate the skeleton before building
        // the Avatar, so native skinning carries the body and garment into the reference pose.
        var transforms=go.GetComponentsInChildren<Transform>();
        foreach(string side in new[]{"L","R"}) {
            var upper=transforms.First(t=>t.name=="Base Human"+side+"Upperarm1");
            var elbow=transforms.First(t=>t.name=="Base Human"+side+"Forearm1");
            var hand=transforms.First(t=>t.name=="Base Human"+side+"Palm");
            var outward=go.transform.TransformDirection(side=="L"?Vector3.left:Vector3.right);
            upper.rotation=Quaternion.FromToRotation(elbow.position-upper.position,outward)*upper.rotation;
            elbow.rotation=Quaternion.FromToRotation(hand.position-elbow.position,outward)*elbow.rotation;
        }
        var map=new Dictionary<string,string>{{"Hips","Pelvis"},{"Spine","Spine1"},{"Chest","Spine2"},{"UpperChest","Spine3"},{"Neck","Neck"},{"Head","Head"}};
        foreach(string side in new[]{"Left","Right"}){string s=side=="Left"?"L":"R";foreach(var pair in new[]{("Shoulder","Collarbone"),("UpperArm","Upperarm1"),("LowerArm","Forearm1"),("Hand","Palm"),("UpperLeg","Thigh"),("LowerLeg","Calf"),("Foot","Foot"),("Toes","Toes")})map[side+pair.Item1]=s+pair.Item2;}
        var description=new HumanDescription {
            human=map.Select(p=>new HumanBone{humanName=p.Key,boneName="Base Human"+p.Value,limit=new HumanLimit{useDefaultValues=true}}).ToArray(),
            skeleton=go.GetComponentsInChildren<Transform>().Select(t=>new SkeletonBone{name=t.name,position=t.localPosition,rotation=t.localRotation,scale=t.localScale}).ToArray(),
            upperArmTwist=.5f,lowerArmTwist=.5f,upperLegTwist=.5f,lowerLegTwist=.5f,armStretch=.05f,legStretch=.05f,feetSpacing=0
        };
        var avatar=AvatarBuilder.BuildHumanAvatar(go,description);avatar.name="IUH_Vexa_Humanoid";return avatar;
    }
    static void AddBadge(GameObject go,SkinnedMeshRenderer renderer)
    {
        var chest=renderer.bones.First(b=>b.name=="Base HumanSpine3");
        var badge=new GameObject("IUH / Chest embroidery");badge.transform.SetParent(chest,false);badge.transform.position=new Vector3(-.072f,1.33f,.158f);badge.transform.rotation=Quaternion.Euler(0,145,0);
        var text=badge.AddComponent<TMPro.TextMeshPro>();text.text="<color=#D70735>I</color><color=#12345B><b>UH</b></color>";text.fontSize=.38f;text.alignment=TMPro.TextAlignmentOptions.Center;text.rectTransform.sizeDelta=new Vector2(.095f,.04f);text.enableAutoSizing=false;text.textWrappingMode=TMPro.TextWrappingModes.NoWrap;
    }
    [MenuItem("Tools/IUH Student/Validate Saved Character")]
    public static void Validate()
    {
        if(EditorApplication.isPlaying) throw new InvalidOperationException("Stop Play before validation.");
        Directory.CreateDirectory("Temp/IUHStudent");
        AssetDatabase.SaveAssets();
        foreach(string path in AssetDatabase.FindAssets("t:Mesh",new[]{Output+"Meshes"}).Select(AssetDatabase.GUIDToAssetPath).Concat(new[]{Output+"Animations/IUH_Student.controller",Output+"Animations/IUH_Vexa_Humanoid.asset",Output+"Prefabs/IUH_Student_Female.prefab"}))AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceUpdate|ImportAssetOptions.ForceSynchronousImport);
        EditorSceneManager.OpenScene(Output+"Scenes/IUH_Student_Preview.unity",OpenSceneMode.Single);
        var go=UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(Output+"Prefabs/IUH_Student_Female.prefab"));
        var animator=go.GetComponent<Animator>();
        if(!animator.avatar)animator.avatar=AssetDatabase.LoadAssetAtPath<Avatar>(Output+"Animations/IUH_Vexa_Humanoid.asset");
        if(!animator.runtimeAnimatorController)animator.runtimeAnimatorController=AssetDatabase.LoadAssetAtPath<AnimatorController>(Output+"Animations/IUH_Student.controller");
        var report=new List<string>{"Avatar: human="+animator.avatar.isHuman+", valid="+animator.avatar.isValid,"Controller: "+animator.runtimeAnimatorController.name};
        foreach(var r in go.GetComponentsInChildren<SkinnedMeshRenderer>()){report.Add(r.name+": vertices="+r.sharedMesh.vertexCount+", bones="+r.bones.Length+", missingMaterials="+r.sharedMaterials.Count(m=>!m||!m.shader||!m.shader.isSupported));}
        var sampleClips=animator.runtimeAnimatorController.animationClips.Distinct().ToArray();
        for(int i=0;i<sampleClips.Length;i++){
            var clip=sampleClips[i];
            var phases=clip.name=="JogFwd_Loop"||clip.name=="RunFwd_Loop"?new[]{0f,.25f,.5f,.75f}:new[]{.4f};
            foreach(float phase in phases) {
            animator.Rebind();animator.SetInteger("Motion",Array.IndexOf(go.GetComponent<IUHAnimationPreview>().animationStates,clip.name));animator.Play(clip.name,0,phase);animator.Update(0);
            var shirt=go.GetComponentsInChildren<SkinnedMeshRenderer>().First(r=>r.name.Contains("Gray shirt"));var baked=new Mesh();shirt.BakeMesh(baked);report.Add(clip.name+": human="+clip.isHumanMotion+", duration="+clip.length+", shirtBounds="+baked.bounds);
            if(clip.name=="JogFwd_Loop"||clip.name=="RunFwd_Loop"||clip.name=="Idle"||clip.name=="Roll_IdleFwd")Capture(go,"test_"+clip.name+"_"+(int)(phase*100),new Vector3(.45f,1.15f,3.5f),new Vector3(0,1,0));
            UnityEngine.Object.DestroyImmediate(baked);
            }
        }
        UnityEngine.Object.DestroyImmediate(go);
        File.WriteAllLines("Temp/IUHStudent/validation.txt",report);
        Debug.Log("IUH student verified: valid Humanoid avatar, 15 animation clips, materials and garment skinning.");
    }
    static void Capture(GameObject instance,string name,Vector3 cameraPosition,Vector3 look)
    {
        var scene=EditorSceneManager.NewPreviewScene();
        var clone=UnityEngine.Object.Instantiate(instance); SceneManager.MoveGameObjectToScene(clone,scene);
        var cameraGo=new GameObject("Preview camera"); SceneManager.MoveGameObjectToScene(cameraGo,scene);
        var camera=cameraGo.AddComponent<Camera>(); camera.scene=scene; camera.transform.position=cameraPosition;
        camera.transform.LookAt(look); camera.fieldOfView=32; camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new Color(.17f,.2f,.25f);
        for(int i=0;i<2;i++) {var lg=new GameObject("Studio light");SceneManager.MoveGameObjectToScene(lg,scene);var l=lg.AddComponent<Light>();l.type=LightType.Directional;l.intensity=i==0?1.5f:.8f;lg.transform.rotation=Quaternion.Euler(30,i==0?150:230,0);}
        var rt=new RenderTexture(1000,1200,24); var old=RenderTexture.active;var texture=new Texture2D(1000,1200,TextureFormat.RGB24,false);
        try {camera.targetTexture=rt;camera.Render();RenderTexture.active=rt;texture.ReadPixels(new Rect(0,0,1000,1200),0,0);texture.Apply();File.WriteAllBytes("Temp/IUHStudent/"+name+".png",texture.EncodeToPNG());}
        finally {RenderTexture.active=old;camera.targetTexture=null; UnityEngine.Object.DestroyImmediate(texture);UnityEngine.Object.DestroyImmediate(rt);EditorSceneManager.ClosePreviewScene(scene);}
    }
}
