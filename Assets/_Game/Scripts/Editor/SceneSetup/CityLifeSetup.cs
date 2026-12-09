using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEditor.SceneManagement;
using Object=UnityEngine.Object;
namespace FastFoodPrototype.Editor
{
    public static class CityLifeSetup
    {
        const string Folder="Assets/_Game/CityLife/Resources";
        [MenuItem("Fast Food Prototype/City Life/Install Customers and Punk Story")]
        public static void Install()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Stop Play first");Directory.CreateDirectory(Folder);AssetDatabase.Refresh();
            string path=Folder+"/CityLifeConfig.asset";var config=AssetDatabase.LoadAssetAtPath<CityLifeConfig>(path);if(!config){config=ScriptableObject.CreateInstance<CityLifeConfig>();AssetDatabase.CreateAsset(config,path);}
            config.punkPrefab=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/District1/Characters/Animated/CyberpunkCharacter_Animated.prefab");
            config.citizenPrefabs=AssetDatabase.FindAssets("t:Prefab",new[]{"Assets/_Game/District1/Characters/Animated"}).Select(AssetDatabase.GUIDToAssetPath).Where(p=>Path.GetFileName(p).StartsWith("Citizen_")).OrderBy(p=>p).Select(AssetDatabase.LoadAssetAtPath<GameObject>).ToArray();
            config.walkingController=AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>("Assets/Survivalist/StarterAssets/ThirdPersonController/Character/Animations/StarterAssetsThirdPerson.controller");
            config.threatClip=AssetDatabase.LoadAssetAtPath<AnimationClip>("Assets/_Game/IUHStudent/Animations/Mining_PickAxe_2H_01_Loop_01.anim");
            config.customerMotions=BakeCustomerMotions();EditorUtility.SetDirty(config);AssetDatabase.SaveAssets();
            Debug.Log("City life configured: 14 citizen variants, customer retargeting and Punk story.");
        }
        static CustomerHumanoidMotions BakeCustomerMotions()
        {
            var set=AssetDatabase.LoadAssetAtPath<CustomerMotionSet>("Assets/_Game/Customers/Resources/CustomerMotions.asset");
            var source=Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Stage4/Prefabs/SurvivalistCustomer.prefab"));source.transform.SetPositionAndRotation(Vector3.zero,Quaternion.identity);
            HumanPoseHandler handler=null;
            try
            {
                var animator=source.GetComponent<Animator>();var avatar=animator.avatar;animator.enabled=false;handler=new HumanPoseHandler(avatar,animator.transform);animator.avatar=null;
                set.idle.SampleAnimation(source,0);var reference=new HumanPose();handler.GetHumanPose(ref reference);
                var result=new System.Collections.Generic.List<CustomerHumanMotion>();
                foreach(var clip in new[]{set.idle,set.order,set.sitDown,set.seated,set.tableTap,set.standUp,set.angryStanding}.Where(c=>c).Distinct())
                {
                    int count=Mathf.CeilToInt(clip.length*30)+1;var frames=new CustomerHumanFrame[count];
                    for(int i=0;i<count;i++)
                    {
                        clip.SampleAnimation(source,clip.length*i/(count-1));var pose=new HumanPose();handler.GetHumanPose(ref pose);
                        frames[i]=new CustomerHumanFrame{muscles=pose.muscles.ToArray(),bodyOffset=pose.bodyPosition-reference.bodyPosition,rotation=Quaternion.Inverse(reference.bodyRotation)*pose.bodyRotation};
                    }
                    result.Add(new CustomerHumanMotion{clip=clip,frames=frames});
                }
                string path=Folder+"/CitizenCustomerMotions.asset";var asset=AssetDatabase.LoadAssetAtPath<CustomerHumanoidMotions>(path);if(!asset){asset=ScriptableObject.CreateInstance<CustomerHumanoidMotions>();AssetDatabase.CreateAsset(asset,path);}asset.motions=result.ToArray();EditorUtility.SetDirty(asset);return asset;
            }
            finally{handler?.Dispose();Object.DestroyImmediate(source);}
        }
    }
}
