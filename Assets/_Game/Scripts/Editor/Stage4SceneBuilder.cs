using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using Unity.AI.Navigation;
using Object=UnityEngine.Object;
namespace FastFoodPrototype.Editor
{
    public static class Stage4SceneBuilder
    {
        public const string ScenePath="Assets/_Game/Scenes/Restaurant_Stage4.unity";
        const string Output="Assets/_Game/Stage4/";
        static TMP_FontAsset font;
        static Bounds Bounds(GameObject go)
        {var rs=go.GetComponentsInChildren<Renderer>(true).Where(r=>!r.GetComponent<TMP_Text>()).ToArray();var b=rs[0].bounds;foreach(var r in rs.Skip(1))b.Encapsulate(r.bounds);return b;}
        static Material Mat(Material source)
        {
            if(!source||source.shader.name.StartsWith("Universal Render Pipeline/"))return source;
            string path=Output+"Materials/"+AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(source))+".mat";
            var old=AssetDatabase.LoadAssetAtPath<Material>(path);if(old)return old;
            var m=new Material(Shader.Find("Universal Render Pipeline/Lit"));m.name=source.name+" Stage4 URP";
            string color=source.HasProperty("_BaseColor")?"_BaseColor":source.HasProperty("_Color")?"_Color":null;if(color!=null)m.SetColor("_BaseColor",source.GetColor(color));
            string map=source.HasProperty("_BaseMap")?"_BaseMap":source.HasProperty("_MainTex")?"_MainTex":null;if(map!=null){m.SetTexture("_BaseMap",source.GetTexture(map));m.SetTextureScale("_BaseMap",source.GetTextureScale(map));m.SetTextureOffset("_BaseMap",source.GetTextureOffset(map));}
            if(source.HasProperty("_BumpMap")&&source.GetTexture("_BumpMap")){m.SetTexture("_BumpMap",source.GetTexture("_BumpMap"));m.EnableKeyword("_NORMALMAP");}
            m.SetFloat("_Smoothness",.25f);AssetDatabase.CreateAsset(m,path);return m;
        }
        static GameObject Model(string path,Transform parent,Vector3 floor,float yaw,float width)
        {
            var g=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(path));g.transform.SetParent(parent,false);g.transform.rotation=Quaternion.Euler(0,yaw,0);
            foreach(var r in g.GetComponentsInChildren<Renderer>(true)){r.sharedMaterials=r.sharedMaterials.Select(Mat).ToArray();r.lightmapIndex=-1;}
            var b=Bounds(g);g.transform.localScale*=width/Mathf.Max(b.size.x,b.size.z);b=Bounds(g);g.transform.position+=floor-new Vector3(b.center.x,b.min.y,b.center.z);
            return g;
        }
        [MenuItem("Fast Food Prototype/Build Stage 4 Systems")]
        public static string Build()
        {
            if(EditorApplication.isPlaying)throw new Exception("Stop Play first.");
            if(UnityEngine.SceneManagement.SceneManager.GetActiveScene().path!=ScenePath)EditorSceneManager.OpenScene(ScenePath);
            if(Object.FindFirstObjectByType<ShopDay>())return "Stage4 already built.";
            foreach(var folder in new[]{"Materials","Prefabs","Data"})Directory.CreateDirectory(Output+folder);AssetDatabase.Refresh();
            var hud=Object.FindFirstObjectByType<PrototypeHUD>();font=hud.modeText.font;
            var root=new GameObject("STAGE 4 / Daily business and saves");var day=root.AddComponent<ShopDay>();var inventory=root.AddComponent<FoodInventory>();var saves=root.AddComponent<SceneSave>();var customers=root.AddComponent<CustomerDirector>();var demo=root.AddComponent<DemolitionTool>();var voice=root.AddComponent<VietnameseVoice>();
            day.shop=hud.shop;day.hud=hud;day.inventory=inventory;day.saves=saves;day.customers=customers;day.burger=hud.burgerWorkflow;day.placement=hud.placement;day.computer=hud.computer;day.delivery=hud.computer.delivery;
            inventory.day=day;inventory.delivery=day.delivery;saves.day=day;customers.day=day;customers.font=font;demo.day=day;demo.interaction=hud.interaction;voice.day=day;
            day.burger.inventory=inventory;day.burger.customers=customers;day.placement.holdSeconds=2;
            day.sun=Object.FindObjectsByType<Light>(FindObjectsSortMode.None).FirstOrDefault(l=>l.type==LightType.Directional);
            hud.modeText.gameObject.SetActive(false);
            // Native character is only a visual placeholder; movement comes from NavMeshAgent.
            var npc=Model("Assets/Survivalist/Prefab/Survivalist (1).prefab",null,Vector3.zero,0,1);
            foreach(var m in npc.GetComponentsInChildren<MonoBehaviour>(true))Object.DestroyImmediate(m);
            foreach(var c in npc.GetComponentsInChildren<Camera>(true))Object.DestroyImmediate(c.gameObject);
            foreach(var c in npc.GetComponentsInChildren<AudioListener>(true))Object.DestroyImmediate(c);
            foreach(var c in npc.GetComponentsInChildren<Collider>(true))Object.DestroyImmediate(c);
            foreach(var c in npc.GetComponentsInChildren<Rigidbody>(true))Object.DestroyImmediate(c);
            foreach(var a in npc.GetComponentsInChildren<Animator>(true))a.enabled=false;
            var nb=Bounds(npc);npc.transform.localScale*=1.75f/nb.size.y;nb=Bounds(npc);npc.transform.position-=new Vector3(nb.center.x,nb.min.y,nb.center.z);
            foreach(var t in npc.GetComponentsInChildren<Transform>(true))t.gameObject.layer=2;
            var prefab=PrefabUtility.SaveAsPrefabAsset(npc,Output+"Prefabs/SurvivalistCustomer.prefab");Object.DestroyImmediate(npc);customers.visualPrefab=prefab;
            var navGo=new GameObject("Customer navigation / Runtime rebuild");navGo.transform.SetParent(root.transform,false);var surface=navGo.AddComponent<NavMeshSurface>();surface.collectObjects=CollectObjects.Volume;surface.center=new Vector3(-3.75f,1.25f,9);surface.size=new Vector3(32,3,34);surface.layerMask=Physics.DefaultRaycastLayers;surface.useGeometry=NavMeshCollectGeometry.PhysicsColliders;surface.overrideTileSize=true;surface.tileSize=128;surface.overrideVoxelSize=true;surface.voxelSize=.1f;customers.surface=surface;
            var source=day.delivery.catalogue;var catalogue=Object.Instantiate(source);catalogue.name="Stage4 Shop Catalogue";AssetDatabase.CreateAsset(catalogue,Output+"Data/ShopCatalogue.asset");
            for(int i=0;i<6;i++)
            {
                var go=Object.Instantiate(source.products[i].ingredient.gameObject);var stock=go.GetComponent<StockItem>();stock.ingredient=FoodInventory.KindForProduct(i);stock.units=FoodInventory.PackSize(i);stock.portionCost=(float)source.products[i].price/stock.units;
                stock.rawVisual=PrefabUtility.GetCorrespondingObjectFromSource(stock.visual);
                var pack=PrefabUtility.SaveAsPrefabAsset(go,Output+"Prefabs/Ingredient_"+i+".prefab");catalogue.products[i].ingredient=pack.GetComponent<StockItem>();Object.DestroyImmediate(go);
            }
            day.delivery.catalogue=catalogue;day.computer.catalogue=catalogue;
            // Seed stock uses real physical packs; receiving-yard packs count only after being carried inside.
            var initial=Object.FindObjectsByType<StockItem>(FindObjectsSortMode.None);
            foreach(var item in initial)
            {
                int index=item.displayName=="Thịt sống"?0:item.displayName=="Rau xà lách"?1:item.displayName=="Sốt ketchup"?5:-1;
                if(index>=0){item.ingredient=FoodInventory.KindForProduct(index);item.units=FoodInventory.PackSize(index);item.portionCost=(float)catalogue.products[index].price/item.units;}
                item.rawVisual=PrefabUtility.GetCorrespondingObjectFromSource(item.visual);
            }
            var bread=initial.First(s=>s.displayName=="Bánh mì");var breadSlot=Object.FindObjectsByType<StockSlot>(FindObjectsSortMode.None).First(s=>s.item==bread);breadSlot.item=null;Object.DestroyImmediate(bread.gameObject);
            var bun=(GameObject)PrefabUtility.InstantiatePrefab(catalogue.products[2].ingredient.gameObject);bun.name="Bánh mì burger / 8 phần";breadSlot.Put(bun.GetComponent<StockItem>());
            var sofa=Model("Assets/GeniusCrate_Games/Chair_sofa_set(interior)/Prefab/Chair_sofa_set/Sofa_01.prefab",root.transform,new Vector3(-5.5f,.1f,27),180,2.8f);sofa.name="Office sofa / Sleep and save";
            foreach(var mono in sofa.GetComponentsInChildren<MonoBehaviour>(true))Object.DestroyImmediate(mono);
            foreach(var c in sofa.GetComponentsInChildren<Collider>(true))Object.DestroyImmediate(c);
            var sb=Bounds(sofa);var box=sofa.AddComponent<BoxCollider>();box.center=sofa.transform.InverseTransformPoint(sb.center);box.size=new Vector3(sb.size.x/sofa.transform.lossyScale.x,sb.size.y/sofa.transform.lossyScale.y,sb.size.z/sofa.transform.lossyScale.z);
            var sleep=sofa.AddComponent<SleepSofa>();sleep.day=day;sleep.interaction=hud.interaction;sleep.stationName="Sofa nghỉ trong văn phòng";
            sleep.liePoint=new GameObject("Lie point").transform;sleep.liePoint.SetParent(sofa.transform);sleep.liePoint.position=new Vector3(-5.5f,.55f,27);
            sleep.wakePoint=new GameObject("Wake point").transform;sleep.wakePoint.SetParent(root.transform);sleep.wakePoint.SetPositionAndRotation(new Vector3(-5.5f,.15f,25),Quaternion.Euler(0,180,0));
            // Only explicitly marked wall modules and nonessential furniture may be dismantled.
            var walls=Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None).Where(r=>r.name.Contains("Wall")&&!r.GetComponent<TMP_Text>()&&r.bounds.size.y>2&&r.bounds.center.y<3&&((r.bounds.center.x>8&&r.bounds.center.z>9&&r.bounds.center.z<20)||(r.bounds.center.x<-15.7f&&r.bounds.center.z>11&&r.bounds.center.z<20))).ToArray();
            foreach(var wall in walls){var target=wall.gameObject;var d=target.GetComponent<DemolitionPart>();if(!d)d=target.AddComponent<DemolitionPart>();d.wall=true;d.title="Mảng tường bên quán";}
            var storage=GameObject.Find("STORAGE / Empty stockroom");if(storage)foreach(Transform t in storage.transform)if(t.name=="Storage North Wall"||t.name=="Storage East Wall"){var d=t.gameObject.AddComponent<DemolitionPart>();d.wall=true;d.title="Tường kho";}
            foreach(var unit in Object.FindObjectsByType<MovableEquipment>(FindObjectsSortMode.None))if(!unit.GetComponentInChildren<BurgerStation>()){var d=unit.gameObject.AddComponent<DemolitionPart>();d.title=unit.displayName;}
            var ids=new HashSet<GameObject>();
            foreach(var c in Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include,FindObjectsSortMode.None))if(c is StockItem||c is StockSlot||c is KitchenAppliance||c is KitchenFridge||c is InteractiveDoor||c is MovableEquipment||c is DemolitionPart)ids.Add(c.gameObject);
            foreach(var g in ids.OrderBy(g=>Hierarchy(g.transform)))PersistIdentity.Ensure(g);
            MakeUI(root,day,voice,demo);
            foreach(var file in Directory.GetFiles("Assets/Plugins/Vosk/Windows/x86_64","*.dll"))
            {
                AssetDatabase.ImportAsset(file);var importer=(PluginImporter)AssetImporter.GetAtPath(file);importer.SetCompatibleWithAnyPlatform(false);importer.SetCompatibleWithEditor(true);importer.SetEditorData("OS","Windows");importer.SetEditorData("CPU","x86_64");importer.SetCompatibleWithPlatform(BuildTarget.StandaloneWindows64,true);importer.SetPlatformData(BuildTarget.StandaloneWindows64,"CPU","x86_64");importer.SaveAndReimport();
            }
            var subtitle=hud.GetComponentsInChildren<TMP_Text>(true).FirstOrDefault(t=>t.name=="Subtitle");if(subtitle)subtitle.text="MỐC 4 / MỘT NGÀY KINH DOANH";
            foreach(var t in hud.GetComponentsInChildren<TMP_Text>(true))if(t.text.Contains("Giữ F 3s"))t.text=t.text.Replace("Giữ F 3s","Giữ F 2s");
            EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene(ScenePath,true)}.Concat(EditorBuildSettings.scenes.Where(s=>s.path!=ScenePath)).ToArray();
            EditorUtility.SetDirty(catalogue);AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(root.scene);EditorSceneManager.SaveScene(root.scene);
            return "Stage4 built: customers, real stock, economy, day/night, sofa, JSON saves, demolition, Vietnamese Vosk. Marked wall modules="+Object.FindObjectsByType<DemolitionPart>(FindObjectsSortMode.None).Count(d=>d.wall);
        }
        static string Hierarchy(Transform t)=>t.parent?Hierarchy(t.parent)+"/"+t.name:t.name;
        static RectTransform Rect(string name,Transform parent,Vector2 anchor,Vector2 pos,Vector2 size)
        {var r=new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();r.SetParent(parent,false);r.anchorMin=r.anchorMax=anchor;r.pivot=anchor;r.anchoredPosition=pos;r.sizeDelta=size;return r;}
        static TMP_Text Text(string name,Transform parent,Vector2 anchor,Vector2 pos,Vector2 size,int fontSize)
        {var r=Rect(name,parent,anchor,pos,size);var t=r.gameObject.AddComponent<TextMeshProUGUI>();t.font=font;t.fontSize=fontSize;t.color=Color.white;t.raycastTarget=false;t.textWrappingMode=TextWrappingModes.Normal;return t;}
        static RectTransform Panel(string name,Transform parent,Vector2 anchor,Vector2 pos,Vector2 size)
        {var r=Rect(name,parent,anchor,pos,size);var im=r.gameObject.AddComponent<UnityEngine.UI.Image>();im.color=new Color(.03f,.08f,.12f,.94f);im.raycastTarget=false;return r;}
        static void MakeUI(GameObject root,ShopDay day,VietnameseVoice voice,DemolitionTool demo)
        {
            var canvas=new GameObject("Stage4 UI",typeof(Canvas),typeof(UnityEngine.UI.CanvasScaler));canvas.transform.SetParent(root.transform);canvas.GetComponent<Canvas>().renderMode=RenderMode.ScreenSpaceOverlay;canvas.GetComponent<Canvas>().sortingOrder=15;
            var scaler=canvas.GetComponent<UnityEngine.UI.CanvasScaler>();scaler.uiScaleMode=UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;scaler.referenceResolution=new Vector2(1600,900);scaler.matchWidthOrHeight=.5f;
            var ui=canvas.AddComponent<Stage4UI>();ui.day=day;ui.voice=voice;ui.demolition=demo;
            var top=Panel("Day and business",canvas.transform,new Vector2(1,1),new Vector2(-20,-20),new Vector2(390,88));ui.dayText=Text("Clock",top,new Vector2(0,1),new Vector2(14,-10),new Vector2(365,75),19);
            var bottom=Panel("Stock and orders",canvas.transform,new Vector2(.5f,1),new Vector2(0,-118),new Vector2(720,76));ui.inventoryText=Text("Stock",bottom,new Vector2(0,1),new Vector2(14,-8),new Vector2(690,65),17);
            var voicePanel=Panel("Vosk state",canvas.transform,new Vector2(1,0),new Vector2(-20,110),new Vector2(420,88));ui.voiceText=Text("Voice",voicePanel,new Vector2(0,1),new Vector2(12,-9),new Vector2(396,75),17);
            var pc=(RectTransform)day.computer.panel.transform;pc.sizeDelta=new Vector2(1500,800);ui.computerReport=Text("Daily statement",pc,new Vector2(0,1),new Vector2(1150,-90),new Vector2(325,650),19);
            var sleep=Panel("Sleep",canvas.transform,new Vector2(.5f,.5f),Vector2.zero,new Vector2(2000,1200));sleep.GetComponent<UnityEngine.UI.Image>().color=new Color(0,0,0,.98f);ui.sleepPanel=sleep.gameObject;ui.sleepText=Text("Sleeping",sleep,new Vector2(.5f,.5f),Vector2.zero,new Vector2(800,150),30);ui.sleepText.alignment=TextAlignmentOptions.Center;sleep.gameObject.SetActive(false);
        }
    }
}
