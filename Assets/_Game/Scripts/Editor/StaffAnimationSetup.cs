using System;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using Object = UnityEngine.Object;
namespace FastFoodPrototype.Editor
{
    public static class StaffAnimationSetup
    {
        const string Folder="Assets/_Game/StaffAnimations";
        static AnimationClip Clip(string file) => AssetDatabase.LoadAllAssetsAtPath("Assets/Survivalist/StarterAssets/ThirdPersonController/Character/Animations/"+file).OfType<AnimationClip>().First(c=>!c.name.StartsWith("__preview"));
        static void Configure(GameObject root,RuntimeAnimatorController controller)
        {
            var worker=root.GetComponent<EmployeeWorker>();if(!worker)return;
            var animator=root.GetComponentsInChildren<Animator>(true).FirstOrDefault(a=>a.avatar && a.avatar.isHuman);
            if(!animator || !animator.avatar.isValid)throw new InvalidOperationException("No valid humanoid rig on "+root.name);
            Undo.RecordObject(animator,"Configure staff animation");
            animator.runtimeAnimatorController=controller;animator.enabled=true;animator.applyRootMotion=false;animator.cullingMode=AnimatorCullingMode.AlwaysAnimate;
            var driver=root.GetComponent<EmployeeAnimationDriver>();if(!driver)driver=Undo.AddComponent<EmployeeAnimationDriver>(root);
            Undo.RecordObject(driver,"Connect staff animation");driver.worker=worker;driver.staff=root.GetComponent<StaffMember>();driver.animator=animator;
            if(!root.GetComponent<StaffWorkAnimation>())Undo.AddComponent<StaffWorkAnimation>(root);
            EditorUtility.SetDirty(animator);EditorUtility.SetDirty(driver);
        }
        [MenuItem("Fast Food Prototype/Staff/Configure Business Animations")]
        public static void Build()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Stop Play first");
            Directory.CreateDirectory("D:/CongNgheMoi/output/IUHStudent/Backups");
            var scene=EditorSceneManager.GetActiveScene();
            EditorSceneManager.SaveScene(scene,"D:/CongNgheMoi/output/IUHStudent/Backups/Restaurant_District1_before_staff_animation.unity",true);
            if(!AssetDatabase.IsValidFolder(Folder))AssetDatabase.CreateFolder("Assets/_Game","StaffAnimations");
            string path=Folder+"/StaffBusiness.controller";
            var controller=AssetDatabase.LoadAssetAtPath<AnimatorController>(path);
            if(!controller)
            {
                controller=AnimatorController.CreateAnimatorControllerAtPath(path);
                controller.AddParameter("MoveSpeed",AnimatorControllerParameterType.Float);
                controller.AddParameter("Carry",AnimatorControllerParameterType.Float);
                BlendTree tree;var state=controller.CreateBlendTreeInController("Locomotion",out tree);
                tree.blendParameter="MoveSpeed";tree.useAutomaticThresholds=false;
                tree.AddChild(Clip("Stand--Idle.anim.fbx"),0);
                tree.AddChild(Clip("Locomotion--Walk_N.anim.fbx"),2.1f);
                controller.layers[0].stateMachine.defaultState=state;
                EditorUtility.SetDirty(tree);EditorUtility.SetDirty(controller);
            }
            var workers=Object.FindObjectsByType<EmployeeWorker>(FindObjectsInactive.Include,FindObjectsSortMode.None);
            foreach(var w in workers)Configure(w.gameObject,controller);
            var tasks=Object.FindFirstObjectByType<RestaurantTasks>();
            if(tasks && tasks.employeePrefab)
            {
                string prefabPath=AssetDatabase.GetAssetPath(tasks.employeePrefab);
                var prefab=PrefabUtility.LoadPrefabContents(prefabPath);
                try{Configure(prefab,controller);PrefabUtility.SaveAsPrefabAsset(prefab,prefabPath);}
                finally{PrefabUtility.UnloadPrefabContents(prefab);}
            }
            AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
            Debug.Log("Configured business animations for "+workers.Length+" staff and the employee prefab.");
        }
    }
}
