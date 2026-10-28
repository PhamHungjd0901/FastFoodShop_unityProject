using System;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.UI;
using Object=UnityEngine.Object;
namespace FastFoodPrototype.Editor
{
    public static class StaffVoiceSceneBuilder
    {
        const string Materials="Assets/_Game/Stage4/Materials/";
        static Material Convert(Material source)
        {
            if(!source||source.shader.name.StartsWith("Universal Render Pipeline/"))return source;
            string path=Materials+"Voice_"+AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(source))+".mat";
            var old=AssetDatabase.LoadAssetAtPath<Material>(path);if(old)return old;
            var m=new Material(Shader.Find("Universal Render Pipeline/Lit")){name=source.name+" URP"};
            string col=source.HasProperty("_BaseColor")?"_BaseColor":source.HasProperty("_Color")?"_Color":null;if(col!=null)m.SetColor("_BaseColor",source.GetColor(col));
            string map=source.HasProperty("_BaseMap")?"_BaseMap":source.HasProperty("_MainTex")?"_MainTex":null;
            if(map!=null){m.SetTexture("_BaseMap",source.GetTexture(map));m.SetTextureScale("_BaseMap",source.GetTextureScale(map));m.SetTextureOffset("_BaseMap",source.GetTextureOffset(map));}
            m.SetFloat("_Smoothness",.25f);AssetDatabase.CreateAsset(m,path);return m;
        }
        static Bounds Bounds(GameObject go)
        {var rs=go.GetComponentsInChildren<Renderer>(true);var b=rs[0].bounds;foreach(var r in rs.Skip(1))b.Encapsulate(r.bounds);return b;}
        static void Layer(GameObject go){foreach(var t in go.GetComponentsInChildren<Transform>(true))t.gameObject.layer=2;}
        static GameObject Model(string path,Transform parent,float height=0)
        {
            var go=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(path));go.transform.SetParent(parent,false);
            foreach(var m in go.GetComponentsInChildren<MonoBehaviour>(true))Object.DestroyImmediate(m);
            foreach(var c in go.GetComponentsInChildren<Collider>(true))Object.DestroyImmediate(c);
            foreach(var r in go.GetComponentsInChildren<Rigidbody>(true))Object.DestroyImmediate(r);
            foreach(var a in go.GetComponentsInChildren<Animator>(true))a.enabled=false;
            foreach(var r in go.GetComponentsInChildren<Renderer>(true)){r.sharedMaterials=r.sharedMaterials.Select(Convert).ToArray();r.lightmapIndex=-1;}
            if(height>0){var b=Bounds(go);go.transform.localScale*=height/b.size.y;}
            var bounds=Bounds(go);go.transform.position-=new Vector3(bounds.center.x-parent.position.x,bounds.min.y-parent.position.y,bounds.center.z-parent.position.z);
            Layer(go);return go;
        }
        static NpcMotor Motor(GameObject go,TMP_FontAsset font,bool enabled)
        {
            Layer(go);var agent=go.AddComponent<NavMeshAgent>();agent.radius=.27f;agent.height=1.8f;agent.speed=2.1f;agent.acceleration=8;agent.angularSpeed=360;agent.stoppingDistance=.12f;agent.enabled=enabled;
            var motor=go.AddComponent<NpcMotor>();motor.agent=agent;
            var text=new GameObject("NPC speech",typeof(TextMeshPro)).GetComponent<TextMeshPro>();text.transform.SetParent(go.transform,false);text.transform.localPosition=new Vector3(0,2.2f,0);text.transform.localScale=Vector3.one*.12f;text.font=font;text.fontSize=13;text.alignment=TextAlignmentOptions.Center;text.rectTransform.sizeDelta=new Vector2(32,7);motor.label=text;return motor;
        }
        static GameObject HandVisual(GameObject source,Transform hand)
        {var g=Object.Instantiate(source,hand);g.transform.localPosition=Vector3.zero;foreach(var m in g.GetComponentsInChildren<MonoBehaviour>(true))Object.DestroyImmediate(m);foreach(var c in g.GetComponentsInChildren<Collider>(true))Object.DestroyImmediate(c);Layer(g);g.SetActive(false);return g;}
        static RectTransform Rect(string name,Transform parent,Vector2 pos,Vector2 size)
        {var r=new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();r.SetParent(parent,false);r.anchorMin=r.anchorMax=r.pivot=new Vector2(0,1);r.anchoredPosition=pos;r.sizeDelta=size;return r;}
        static Image Bar(Transform parent,string name,Vector2 pos,Vector2 size)
        {var r=Rect(name,parent,pos,size);r.gameObject.AddComponent<Image>().color=new Color(.12f,.18f,.23f);var fill=Rect("Fill",r,Vector2.zero,size).gameObject.AddComponent<Image>();fill.type=Image.Type.Filled;fill.fillMethod=Image.FillMethod.Horizontal;fill.fillOrigin=0;fill.fillAmount=0;fill.color=new Color(.3f,.85f,.6f);return fill;}
        [MenuItem("Fast Food Prototype/Upgrade Staff Voice and Police")]
        public static string Build()
        {
            if(EditorApplication.isPlaying)throw new Exception("Stop Play first.");
            var day=Object.FindFirstObjectByType<ShopDay>();if(!day)throw new Exception("Open Restaurant_Stage4.");if(day.employee)return "Staff voice already built";
            Directory.CreateDirectory("PrototypePreview/Backups");EditorSceneManager.SaveScene(day.gameObject.scene,"PrototypePreview/Backups/Restaurant_Stage4_BeforeStaffVoice.unity",true);
            Directory.CreateDirectory(Materials);AssetDatabase.Refresh();
            var root=new GameObject("STAFF VOICE / Lan and police response");root.transform.SetParent(day.transform,false);
            const string casual="Assets/npc_casual_set_00/Prefabs/npc_csl_00_character_01f_01.prefab";
            const string swat="Assets/Low Poly Character Series 1_SWAT/Prefabs/Characters/Character_SWAT_A_1.prefab";
            const string vehicle="Assets/Police Car & Helicopter/Prefabs/Interceptor.prefab";
            var staffGo=new GameObject("Lan / NPC Casual employee");staffGo.transform.SetParent(root.transform,false);staffGo.transform.position=new Vector3(-5.7f,.15f,18.9f);
            Model(casual,staffGo.transform,1.75f);var worker=staffGo.AddComponent<EmployeeWorker>();worker.day=day;worker.sourceAsset=AssetDatabase.LoadAssetAtPath<GameObject>(casual);worker.motor=Motor(staffGo,day.hud.modeText.font,false);
            worker.hand=new GameObject("Employee carry anchor").transform;worker.hand.SetParent(staffGo.transform,false);worker.hand.localPosition=new Vector3(0,1.05f,.55f);
            worker.rawVisual=HandVisual(day.burger.heldRaw,worker.hand);worker.trayVisual=HandVisual(day.burger.heldPattyTray,worker.hand);worker.burgerVisual=HandVisual(day.burger.heldBurgerTray,worker.hand);day.employee=worker;
            var police=root.AddComponent<PoliceResponse>();police.day=day;day.police=police;police.carSourceAsset=AssetDatabase.LoadAssetAtPath<GameObject>(vehicle);police.officerSourceAsset=AssetDatabase.LoadAssetAtPath<GameObject>(swat);
            police.car=new GameObject("Police Interceptor / road response");police.car.transform.SetParent(root.transform,false);Model(vehicle,police.car.transform);police.car.transform.position=police.roadStart;
            police.driver=Model(swat,police.car.transform,1.7f);police.driver.name="SWAT driver";police.driver.transform.localPosition=new Vector3(-.45f,-.25f,.3f);police.driver.transform.localScale*=.8f;
            police.siren=police.car.AddComponent<AudioSource>();police.siren.playOnAwake=false;
            foreach(bool red in new[]{true,false}){var g=new GameObject(red?"Red beacon":"Blue beacon");g.transform.SetParent(police.car.transform,false);g.transform.localPosition=new Vector3(red?-.5f:.5f,1.85f,0);var l=g.AddComponent<Light>();l.color=red?Color.red:Color.blue;l.intensity=3;l.range=8;l.enabled=false;if(red)police.redLight=l;else police.blueLight=l;}
            police.officer=new GameObject("Officer Minh / SWAT");police.officer.transform.SetParent(root.transform,false);Model(swat,police.officer.transform,1.82f);police.motor=Motor(police.officer,day.hud.modeText.font,false);police.officer.SetActive(false);police.car.SetActive(false);
            var ui=Object.FindFirstObjectByType<Stage4UI>();var panel=ui.voiceText.transform.parent.GetComponent<RectTransform>();panel.sizeDelta=new Vector2(520,210);panel.anchoredPosition=new Vector2(-20,110);
            ui.voiceText.rectTransform.sizeDelta=new Vector2(496,112);ui.voiceText.fontSize=16;
            ui.volumeFill=Bar(panel,"Microphone level",new Vector2(12,-126),new Vector2(300,10));ui.highHoldFill=Bar(panel,"Sustained high",new Vector2(320,-126),new Vector2(188,10));
            ui.volumeText=Rect("Three amplitude tiers",panel,new Vector2(12,-145),new Vector2(496,56)).gameObject.AddComponent<TextMeshProUGUI>();ui.volumeText.font=ui.voiceText.font;ui.volumeText.fontSize=16;ui.volumeText.color=Color.white;ui.volumeText.raycastTarget=false;
            day.placement.holdSeconds=2;day.saves.pathOverride="";day.saves.loadOnStart=true;
            EditorUtility.SetDirty(day);AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(day.gameObject.scene);EditorSceneManager.SaveScene(day.gameObject.scene);
            return "NPC Casual staff, SWAT officer/driver, Police Interceptor, microphone tiers configured.";
        }
    }
}
