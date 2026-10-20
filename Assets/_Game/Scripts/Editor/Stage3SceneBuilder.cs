using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using Object = UnityEngine.Object;

namespace FastFoodPrototype.Editor
{
    public static class Stage3SceneBuilder
    {
        public const string ScenePath = "Assets/_Game/Scenes/Restaurant_Stage3.unity";
        private const string Output = "Assets/_Game/Stage3/";
        private static TMP_FontAsset font;
        private static Transform root;
        private static ShopManagement shop;
        private static GridPlacement placement;
        private static PurchasingComputer computer;
        private static KitchenCarry carry;
        private static TruckDelivery delivery;

        [MenuItem("Fast Food Prototype/Create Stage 3 Scene")]
        public static void Build()
        {
            if (EditorApplication.isPlaying || SceneManager.GetActiveScene().isDirty) throw new InvalidOperationException("Stop Play and save current scene.");
            if (File.Exists(ScenePath)) throw new InvalidOperationException("Stage 3 already exists. Open the saved scene.");
            foreach (var name in new[] { "Materials", "Prefabs", "Data" }) Directory.CreateDirectory(Output + name); AssetDatabase.Refresh();
            AssetDatabase.CopyAsset(NeighborhoodSceneBuilder.ScenePath, ScenePath); var scene = EditorSceneManager.OpenScene(ScenePath);
            root = new GameObject("STAGE 3 / Shop management").transform;
            var hud = Object.FindFirstObjectByType<PrototypeHUD>(); var modes = hud.modes; carry = hud.carry; font = hud.modeText.font;
            shop = root.gameObject.AddComponent<ShopManagement>(); shop.hud = hud;
            placement = root.gameObject.AddComponent<GridPlacement>(); placement.shop = shop; shop.placement = placement; placement.carry = carry; placement.burger = hud.burgerWorkflow; placement.hud = hud; placement.modes = modes; placement.interaction = hud.interaction;
            placement.zones = new[] { new GridPlacement.Zone { min = new Vector2(-16.05f,1.55f), max = new Vector2(8.55f,21.05f) }, new GridPlacement.Zone { min = new Vector2(-8.55f,21.4f), max = new Vector2(1.05f,28.55f) } };
            placement.passages = Paths();
            placement.validMaterial = PreviewMaterial("Placement Green", new Color(.08f,1,.38f,.48f)); placement.invalidMaterial = PreviewMaterial("Placement Red",new Color(1,.12f,.12f,.55f)); placement.pathMaterial = PreviewMaterial("Reserved Amber",new Color(1,.65f,.12f,.23f));
            hud.shop = shop; hud.placement = placement; modes.placement = placement; hud.interaction.placement = placement;
            var pantry = GameObject.Find("Neighborhood Expansion").transform.Cast<Transform>().First(t => t.name.StartsWith("PANTRY"));
            EnableMovement(pantry); GroupBurgerStations(hud.burgerWorkflow); EnableDiningFurniture();
            FixStaffDoorSwing();
            delivery = root.gameObject.AddComponent<TruckDelivery>(); delivery.shop = shop; delivery.carry = carry;
            CreateReceivingYard();
            var catalogue = ScriptableObject.CreateInstance<ShopCatalog>(); catalogue.products = CreateProducts(); AssetDatabase.CreateAsset(catalogue, Output+"Data/ShopCatalogue.asset"); delivery.catalogue = catalogue;
            var pc = CreateOfficePC(); computer = pc.AddComponent<PurchasingComputer>(); computer.stationName = "Máy tính quản lý quán"; computer.shop = shop; computer.catalogue = catalogue; computer.delivery = delivery; computer.carry = carry; computer.modes = modes; computer.placement = placement;
            placement.computer = computer; shop.computer = computer; modes.computer = computer; hud.computer = computer; hud.interaction.computer = computer;
            CreateComputerUI(hud);
            AttachLabels();
            var sign = New("OPEN / CLOSED switch",root); sign.position = new Vector3(-1.5f,1.8f,4.3f);
            var mesh = Spawn("Assets/Pandazole_Ultimate_Pack/Pandazole Kitchen Food/Prefabs/Prop_Tray.prefab",sign,sign.position,0,.5f);
            var s = sign.gameObject.AddComponent<ShopSign>(); s.shop = shop; s.stationName = "Trạng thái cửa hàng";
            var box = sign.gameObject.AddComponent<BoxCollider>(); box.size = new Vector3(.7f,.6f,.18f);
            WorldLabel("OPEN / CLOSED\nE đổi trạng thái · O phím tắt",sign.position+new Vector3(0,.6f,0),sign,0,2.3f);
            hud.GetComponentsInChildren<TMP_Text>().First(t=>t.name=="Subtitle").text="GIAI ĐOẠN 3 / QUẢN LÝ & BỐ TRÍ";
            var controls = hud.GetComponentsInChildren<TMP_Text>().FirstOrDefault(t=>t.text.Contains("WASD")); if(controls){controls.text="WASD đi  /  E dùng đồ  /  O đóng/mở quán\nGiữ F 3s dời  /  R,T xoay  /  F đặt  /  Esc hủy";controls.fontSize=15;}
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath,true) }.Concat(EditorBuildSettings.scenes.Where(s2=>s2.path!=ScenePath)).ToArray();
            AssetDatabase.SaveAssets(); EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene);
            Debug.Log("Stage 3 saved: PC, 9 products, truck delivery and "+Object.FindObjectsByType<MovableEquipment>(FindObjectsSortMode.None).Length+" movable units.");
        }
        private static GridPlacement.Passage[] Paths()
        {
            var list = new List<GridPlacement.Passage>();
            void Add(float ax,float az,float bx,float bz,float width) => list.Add(new GridPlacement.Passage { a=new Vector3(ax,.1f,az),b=new Vector3(bx,.1f,bz),width=width });
            Add(-2.7f,1.25f,-2.7f,2.5f,1); Add(-2.7f,2.5f,.2f,2.5f,1); Add(.2f,2.5f,.2f,4.8f,1); Add(.2f,4.8f,-2.5f,4.8f,1);
            Add(-2.5f,4.8f,-2.5f,15.45f,1.2f); Add(-2.5f,15.45f,-7.5f,15.45f,.8f); Add(-7.5f,15.45f,-7.5f,23,.8f);
            Add(-7.5f,15.45f,-12.5f,15.45f,.65f); Add(-12.5f,15.45f,-12.5f,18.7f,.85f);
            Add(-7.5f,19.1f,-5.7f,19.1f,.65f); Add(-5.7f,18.65f,.6f,18.65f,.8f);
            Add(-7.5f,23,-2.5f,23,1); Add(-2.5f,23,-2.5f,30,1); return list.ToArray();
        }
        private static Transform New(string name,Transform parent) { var t=new GameObject(name).transform;t.SetParent(parent,false);return t; }
        private static Bounds Bounds(GameObject go) { var rs=go.GetComponentsInChildren<Renderer>(true).Where(r=>!r.GetComponent<TMP_Text>()).ToArray();var b=rs[0].bounds;foreach(var r in rs.Skip(1))b.Encapsulate(r.bounds);return b; }
        private static GameObject Spawn(string path,Transform parent,Vector3 floor,float yaw=0,float targetWidth=0)
        {
            var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(path);if(!prefab)throw new FileNotFoundException(path);
            var go=(GameObject)PrefabUtility.InstantiatePrefab(prefab);go.transform.SetParent(parent,false);go.transform.rotation=Quaternion.Euler(0,yaw,0);
            foreach(var mono in go.GetComponentsInChildren<MonoBehaviour>(true))if(mono)mono.enabled=false;
            foreach(var animator in go.GetComponentsInChildren<Animator>())animator.enabled=false;
            foreach(var r in go.GetComponentsInChildren<Renderer>())r.sharedMaterials=r.sharedMaterials.Select(MaterialCopy).ToArray();
            if(targetWidth>0)
            {
                var current=Bounds(go);
                if(path.Contains("Prop_KitchenTable")){var scale=go.transform.localScale;scale.x*=targetWidth/current.size.x;go.transform.localScale=scale;}
                else go.transform.localScale*=targetWidth/(path.StartsWith("Assets/JustPlay")?Mathf.Max(current.size.x,current.size.y,current.size.z):current.size.x);
            }
            var b=Bounds(go);go.transform.position+=floor-new Vector3(b.center.x,b.min.y,b.center.z);
            foreach(var f in go.GetComponentsInChildren<MeshFilter>())if(!f.GetComponent<Collider>())f.gameObject.AddComponent<MeshCollider>().sharedMesh=f.sharedMesh;
            return go;
        }
        private static Material MaterialCopy(Material source)
        {
            if(!source||source.shader.name.StartsWith("Universal Render Pipeline/"))return source;
            AssetDatabase.TryGetGUIDAndLocalFileIdentifier(source,out string guid,out long id);string path=Output+"Materials/"+guid+"_"+id+".mat";var existing=AssetDatabase.LoadAssetAtPath<Material>(path);if(existing)return existing;
            var texture=source.HasProperty("_MainTex")?source.GetTexture("_MainTex"):null;var color=source.HasProperty("_Color")?source.GetColor("_Color"):Color.white;
            var m=new Material(source){name=source.name+" URP copy",shader=Shader.Find("Universal Render Pipeline/Lit")};m.shaderKeywords=new string[0];m.SetTexture("_BaseMap",texture);m.SetColor("_BaseColor",color);
            if(source.HasProperty("_MainTex")){m.SetTextureScale("_BaseMap",source.GetTextureScale("_MainTex"));m.SetTextureOffset("_BaseMap",source.GetTextureOffset("_MainTex"));}
            foreach(var p in new[]{"_BumpMap","_MetallicGlossMap","_OcclusionMap","_EmissionMap"})if(source.HasProperty(p))m.SetTexture(p,source.GetTexture(p));
            foreach(var p in new[]{"_Metallic","_BumpScale","_OcclusionStrength"})if(source.HasProperty(p))m.SetFloat(p,source.GetFloat(p));
            if(source.HasProperty("_Glossiness"))m.SetFloat("_Smoothness",source.GetFloat("_Glossiness"));
            if(source.HasProperty("_BumpMap")&&source.GetTexture("_BumpMap"))m.EnableKeyword("_NORMALMAP");
            if(source.HasProperty("_EmissionColor")){m.SetColor("_EmissionColor",source.GetColor("_EmissionColor"));if(source.GetColor("_EmissionColor").maxColorComponent>0)m.EnableKeyword("_EMISSION");}
            AssetDatabase.CreateAsset(m,path);if(m.shader.name!="Universal Render Pipeline/Lit"||m.GetTexture("_BaseMap")!=texture||m.GetColor("_BaseColor")!=color)throw new InvalidOperationException("Computer material mapping failed.");return m;
        }
        private static Material PreviewMaterial(string name,Color color)
        {
            var m=new Material(Shader.Find("Universal Render Pipeline/Unlit")){name=name};m.SetColor("_BaseColor",color);m.SetFloat("_Surface",1);m.SetFloat("_SrcBlend",(float)UnityEngine.Rendering.BlendMode.SrcAlpha);m.SetFloat("_DstBlend",(float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);m.SetFloat("_ZWrite",0);m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");m.renderQueue=3000;AssetDatabase.CreateAsset(m,Output+"Materials/"+name+".mat");return m;
        }
        private static MovableEquipment Unit(string name,GameObject[] objects)
        {
            var b=Bounds(objects[0]);foreach(var obj in objects.Skip(1))b.Encapsulate(Bounds(obj));
            var group=New("Movable / "+name,root);group.position=new Vector3(b.center.x,.1f,b.center.z);
            foreach(var obj in objects)obj.transform.SetParent(group,true);
            var unit=group.gameObject.AddComponent<MovableEquipment>();unit.displayName=name;unit.localCenter=b.center-group.position;unit.size=b.size;return unit;
        }
        private static void EnableMovement(Transform pantry)
        {
            var fixtures=pantry.Cast<Transform>().Where(t=>t.GetComponent<MeshFilter>()&&(t.GetComponent<KitchenFridge>()||t.GetComponent<KitchenAppliance>()||t.GetComponentsInChildren<StockSlot>().Length>0||t.name.StartsWith("Prop_KitchenTable"))).ToArray();
            foreach(var fixture in fixtures)
            {
                if(fixture.GetComponentInParent<MovableEquipment>())continue;
                var objects=new List<GameObject>{fixture.gameObject};
                if(fixture.name.StartsWith("Prop_KitchenTable"))
                {
                    foreach(var s in pantry.GetComponentsInChildren<StockSlot>().Where(s=>s.storage==SlotStorage.Worktop&&s.transform.parent==pantry&&Mathf.Abs(s.transform.position.z-fixture.position.z)<.7f&&Mathf.Abs(s.transform.position.x-fixture.position.x)<1))objects.Add(s.gameObject);
                    foreach(var a in pantry.GetComponentsInChildren<KitchenAppliance>().Where(a=>a.process==KitchenProcess.Cut&&Mathf.Abs(a.transform.position.z-fixture.position.z)<.7f&&Mathf.Abs(a.transform.position.x-fixture.position.x)<1))objects.Add(a.gameObject);
                }
                Unit(fixture.GetComponent<KitchenFridge>()?fixture.name:fixture.GetComponent<KitchenAppliance>()?fixture.GetComponent<KitchenAppliance>().stationName:fixture.name.Contains("Table")?"Bàn sơ chế / để đồ":fixture.name,objects.Distinct().ToArray());
            }
        }
        private static void GroupBurgerStations(BurgerWorkflow flow)
        {
            var tables=Object.FindFirstObjectByType<BurgerSceneLayout>().importedRestaurant.GetComponentsInChildren<Transform>().Concat(flow.transform.Cast<Transform>()).Where(t=>t.name.StartsWith("FFK_TableFreestanding")).Distinct().ToArray();
            var table1=tables.OrderBy(t=>Vector3.Distance(t.position,new Vector3(-5,1,20.2f))).First();
            var table2=tables.OrderBy(t=>Vector3.Distance(t.position,new Vector3(-2.26f,1,20.2f))).First();
            var table3=tables.OrderBy(t=>Vector3.Distance(t.position,new Vector3(-.1f,1,20.2f))).First();
            var stations=flow.GetComponentsInChildren<BurgerStation>();
            Unit("Bàn nướng burger và khay",new[]{table1.gameObject}.Concat(stations.Where(s=>s.action==BurgerAction.RawPatty||s.action==BurgerAction.Grill||s.action==BurgerAction.PickupTray).Select(s=>s.gameObject)).ToArray());
            Unit("Bàn lắp burger",new[]{table2.gameObject,flow.bottomBun,flow.lettuce,flow.assembledPatty,flow.sauce,flow.topBun,flow.assemblyTray}.Concat(stations.Where(s=>s.action==BurgerAction.Workbench).Select(s=>s.gameObject)).Distinct().ToArray());
            Unit("Bàn nguyên liệu burger",new[]{table3.gameObject}.Concat(stations.Where(s=>s.action==BurgerAction.Bun||s.action==BurgerAction.Lettuce||s.action==BurgerAction.Sauce).Select(s=>s.gameObject)).ToArray());
        }
        private static void EnableDiningFurniture()
        {
            var imported=Object.FindFirstObjectByType<BurgerSceneLayout>().importedRestaurant;
            foreach(var t in imported.GetComponentsInChildren<Transform>().Where(t=>t.parent&&t.parent.name=="Furniture"&&(t.name.StartsWith("FFK_Chair")||t.name.StartsWith("FFK_Stool")||t.name.StartsWith("FFK_Table_"))).ToArray())Unit(t.name,new[]{t.gameObject});
        }
        public static void AttachLabels()
        {
            var units=Object.FindObjectsByType<MovableEquipment>(FindObjectsSortMode.None);
            foreach(var label in Object.FindObjectsByType<TextMeshPro>(FindObjectsSortMode.None))
            {
                if(label.GetComponentInParent<MovableEquipment>())continue;
                var text=label.text;
                bool ingredient=label.name.StartsWith("Label / ");
                bool equipment=text.StartsWith("TỦ")||text.StartsWith("BẾP ")||text.StartsWith("RỬA ")||text.StartsWith("SƠ CHẾ")||text.StartsWith("BÀN ĐẶT")||text.StartsWith("BÁNH /")||text.StartsWith("BÁNH KẸO")||text.StartsWith("DỤNG CỤ");
                if(!ingredient&&!equipment)continue;
                var closest=units.OrderBy(u=>Vector2.Distance(new Vector2(u.transform.position.x,u.transform.position.z),new Vector2(label.transform.position.x,label.transform.position.z))).FirstOrDefault();
                if(closest&&Vector2.Distance(new Vector2(closest.transform.position.x,closest.transform.position.z),new Vector2(label.transform.position.x,label.transform.position.z))<2.1f)label.transform.SetParent(closest.transform,true);
            }
        }
        public static void FixStaffDoorSwing()
        {
            foreach(var door in Object.FindObjectsByType<InteractiveDoor>(FindObjectsSortMode.None))
                if(Mathf.Abs(door.transform.position.x+8.2f)<.15f&&Mathf.Abs(door.transform.position.z-16.19f)<.2f)door.openAngle=-100;
        }
        private static void CreateReceivingYard()
        {
            var old=GameObject.Find("Neighborhood Expansion").transform.Cast<Transform>().First(t=>t.name.StartsWith("DELIVERY"));
            var truck=old.Cast<Transform>().First(t=>t.name.StartsWith("Truck"));var rig=New("Delivery truck rig",root);rig.position=truck.position;old.SetParent(rig,true);
            delivery.truck=rig;delivery.dock=rig.position;delivery.start=new Vector3(-31,rig.position.y,41.25f);
            var table=Spawn("Assets/Pandazole_Ultimate_Pack/Pandazole Kitchen Food/Prefabs/Prop_KitchenTable_01.prefab",root,new Vector3(-6.2f,.1f,30.5f),0,3.3f);
            var b=Bounds(table);var slots=new List<StockSlot>();
            for(int row=0;row<2;row++)for(int col=0;col<4;col++)
            {
                var t=New("Delivery ingredient slot",table.transform);t.position=new Vector3(-7.35f+col*.75f,b.max.y+.02f,30.25f+row*.45f);
                t.rotation=Quaternion.Euler(0,row==0?180:0,0);
                var s=t.gameObject.AddComponent<StockSlot>();s.carry=carry;s.storage=SlotStorage.Worktop;s.stationName="Hàng mới giao";s.anchor=New("Item anchor",t);s.anchor.localPosition=Vector3.up*.035f;
                var collider=t.gameObject.AddComponent<BoxCollider>();var scale=t.lossyScale;collider.size=new Vector3(.38f/Mathf.Abs(scale.x),.22f/Mathf.Abs(scale.y),.3f/Mathf.Abs(scale.z));collider.center=Vector3.up*(.11f/Mathf.Abs(scale.y));
                // The plate is separate geometry; slot collider owns E interaction.
                var plate=Spawn("Assets/Styloo/3D Food Asset Pack/Prefabs/plate.prefab",t,t.position,0,.35f);foreach(var c in plate.GetComponentsInChildren<Collider>())Object.DestroyImmediate(c);slots.Add(s);
            }
            delivery.receivingSlots=slots.ToArray();delivery.equipmentBays=new Transform[3];
            for(int i=0;i<3;i++){var bay=New("Equipment receiving bay "+(i+1),root);bay.position=new Vector3(-5.5f-i*3,.1f,33);delivery.equipmentBays[i]=bay;WorldLabel("THIẾT BỊ "+(i+1),bay.position+Vector3.up*2.4f,root,180,2);}
            WorldLabel("NHẬN NGUYÊN LIỆU\nE lấy đồ · Cất vào kho / tủ lạnh",new Vector3(-6.2f,2.8f,30.8f),root,180,3.5f);
        }
        private static ShopCatalog.Product[] CreateProducts()
        {
            var products=new List<ShopCatalog.Product>();
            string[] sourceNames={"Thịt sống","Rau xà lách","Bánh mì","Phô mai","Cà chua","Sốt ketchup"};string[] titles={"Thịt bò","Rau xà lách","Bánh mì burger","Phô mai","Cà chua","Sốt ketchup"};int[] prices={80,25,30,40,20,15};
            var stock=Object.FindObjectsByType<StockItem>(FindObjectsSortMode.None);
            for(int i=0;i<sourceNames.Length;i++)
            {
                var clone=Object.Instantiate(stock.First(s=>s.displayName==sourceNames[i]).gameObject);clone.name=titles[i];clone.transform.SetParent(null);clone.transform.SetPositionAndRotation(Vector3.zero,Quaternion.identity);clone.GetComponent<StockItem>().displayName=titles[i];
                if(i==2)MakeBurgerBuns(clone.GetComponent<StockItem>());
                var asset=PrefabUtility.SaveAsPrefabAsset(clone,Output+"Prefabs/Ingredient_"+i+".prefab");Object.DestroyImmediate(clone);
                products.Add(new ShopCatalog.Product{id="ingredient_"+i,title=titles[i],price=prices[i],ingredient=asset.GetComponent<StockItem>()});
            }
            var units=Object.FindObjectsByType<MovableEquipment>(FindObjectsSortMode.None);
            var sourceUnits=new[]{units.First(u=>u.GetComponentInChildren<KitchenFridge>()),units.First(u=>u.displayName=="Bàn sơ chế / để đồ"&&u.GetComponentsInChildren<StockSlot>().Length>0),units.First(u=>u.GetComponentsInChildren<KitchenAppliance>().Any(a=>a.process==KitchenProcess.Heat))};
            string[] equipmentNames={"Tủ lạnh trống","Bàn sơ chế","Bếp nướng"};int[] equipmentPrices={600,250,450};
            for(int i=0;i<sourceUnits.Length;i++)
            {
                var clone=Object.Instantiate(sourceUnits[i].gameObject);clone.name=equipmentNames[i];clone.transform.SetParent(null);clone.transform.SetPositionAndRotation(Vector3.zero,Quaternion.identity);clone.GetComponent<MovableEquipment>().displayName=equipmentNames[i];
                foreach(var s in clone.GetComponentsInChildren<StockSlot>()){if(s.item)Object.DestroyImmediate(s.item.gameObject);s.item=null;s.carry=null;s.reserved=false;}
                foreach(var a in clone.GetComponentsInChildren<KitchenAppliance>())a.carry=null;
                var asset=PrefabUtility.SaveAsPrefabAsset(clone,Output+"Prefabs/Equipment_"+i+".prefab");Object.DestroyImmediate(clone);
                products.Add(new ShopCatalog.Product{id="equipment_"+i,title=equipmentNames[i],price=equipmentPrices[i],equipment=asset.GetComponent<MovableEquipment>()});
            }
            return products.ToArray();
        }
        private static GameObject CreateOfficePC()
        {
            var desk=Spawn("Assets/Pandazole_Ultimate_Pack/Pandazole Kitchen Food/Prefabs/Prop_KitchenTable_01.prefab",root,new Vector3(-.4f,.1f,26.4f),90);var scale=desk.transform.localScale;scale.y*=.85f/Bounds(desk).size.y;desk.transform.localScale=scale;var b=Bounds(desk);desk.transform.position+=new Vector3(-.4f,.1f,26.4f)-new Vector3(b.center.x,b.min.y,b.center.z);b=Bounds(desk);
            var group=New("Office computer / Computer devices",root);
            string folder=AssetDatabase.FindAssets("t:Prefab",new[]{"Assets/JustPlay"}).Select(AssetDatabase.GUIDToAssetPath).First(p=>p.EndsWith("/Monitor.prefab"));folder=Path.GetDirectoryName(folder).Replace('\\','/')+"/";
            var monitor=Spawn(folder+"Monitor.prefab",group,new Vector3(-.1f,b.max.y,26.4f),-90,.7f);
            Spawn(folder+"Keyboard.prefab",group,new Vector3(-.65f,b.max.y+.01f,26.4f),-90,.45f);
            Spawn(folder+"Mouse.prefab",group,new Vector3(-.65f,b.max.y+.01f,26.9f),-90,.1f);
            var box=group.gameObject.AddComponent<BoxCollider>();group.position=new Vector3(-.4f,b.max.y+.25f,26.4f); // Preserve each model's world pose after moving the interaction root.
            foreach(Transform t in group)t.position-=group.position;
            box.size=new Vector3(1.1f,.7f,1.1f);
            WorldLabel("MÁY TÍNH ĐẶT HÀNG\nE truy cập",new Vector3(-.4f,2.8f,26.4f),root,90,3);
            return group.gameObject;
        }
        private static void MakeBurgerBuns(StockItem item)
        {
            if(item.visual)Object.DestroyImmediate(item.visual);
            var holder=New("Native burger buns",item.transform);item.visual=holder.gameObject;
            for(int i=0;i<2;i++)
            {
                var path="Assets/Styloo/3D Food Asset Pack/Prefabs/"+(i==0?"burgerbreaddown":"burgerbreadtop")+".prefab";
                var part=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(path),holder);
                part.transform.localPosition=Vector3.zero;var b=Bounds(part);part.transform.localScale*=.28f/Mathf.Max(b.size.x,b.size.z);b=Bounds(part);
                part.transform.position+=holder.position+Vector3.up*(i==0?0:.065f)-new Vector3(b.center.x,b.min.y,b.center.z);
                foreach(var c in part.GetComponentsInChildren<Collider>())Object.DestroyImmediate(c);
            }
        }
        public static void FixBunPrefab()
        {
            string path=Output+"Prefabs/Ingredient_2.prefab";var prefab=PrefabUtility.LoadPrefabContents(path);
            try{MakeBurgerBuns(prefab.GetComponent<StockItem>());PrefabUtility.SaveAsPrefabAsset(prefab,path);}finally{PrefabUtility.UnloadPrefabContents(prefab);}
        }
        private static void WorldLabel(string text,Vector3 position,Transform parent,float yaw,float width)
        {
            var t=new GameObject(text).AddComponent<TextMeshPro>();t.transform.SetParent(parent,false);t.transform.SetPositionAndRotation(position,Quaternion.Euler(0,yaw,0));t.font=font;t.text=text;t.fontSize=4;t.color=new Color(1,.8f,.38f);t.alignment=TextAlignmentOptions.Center;t.rectTransform.sizeDelta=new Vector2(width*8,8);t.transform.localScale=Vector3.one*.125f;
        }
        private static RectTransform Rect(string name,Transform parent,Vector2 anchor,Vector2 position,Vector2 size)
        {
            var r=new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();r.SetParent(parent,false);r.anchorMin=r.anchorMax=anchor;r.pivot=anchor;r.anchoredPosition=position;r.sizeDelta=size;return r;
        }
        private static RectTransform Panel(string name,Transform parent,Vector2 anchor,Vector2 position,Vector2 size,Color color)
        {var r=Rect(name,parent,anchor,position,size);var image=r.gameObject.AddComponent<UnityEngine.UI.Image>();image.color=color;image.raycastTarget=true;return r;}
        private static TMP_Text Text(string name,Transform parent,string text,Vector2 position,Vector2 size,int fontSize=20)
        {
            var r=Rect(name,parent,new Vector2(0,1),position,size);var t=r.gameObject.AddComponent<TextMeshProUGUI>();t.font=font;t.text=text;t.fontSize=fontSize;t.color=Color.white;t.raycastTarget=false;t.textWrappingMode=TextWrappingModes.NoWrap;return t;
        }
        private static UnityEngine.UI.Button Button(string name,Transform parent,string text,Vector2 position,Vector2 size,Color color)
        {
            var r=Panel(name,parent,new Vector2(0,1),position,size,color);var b=r.gameObject.AddComponent<UnityEngine.UI.Button>();b.targetGraphic=r.GetComponent<UnityEngine.UI.Image>();var label=Text("Label",r,text,Vector2.zero,size,19);label.alignment=TextAlignmentOptions.Center;return b;
        }
        private static void CreateComputerUI(PrototypeHUD hud)
        {
            if(!Object.FindFirstObjectByType<EventSystem>())new GameObject("EventSystem",typeof(EventSystem),typeof(InputSystemUIInputModule));
            var canvas=new GameObject("Management UI",typeof(Canvas),typeof(UnityEngine.UI.CanvasScaler),typeof(UnityEngine.UI.GraphicRaycaster));canvas.transform.SetParent(root,false);canvas.GetComponent<Canvas>().renderMode=RenderMode.ScreenSpaceOverlay;canvas.GetComponent<Canvas>().sortingOrder=20;
            var scaler=canvas.GetComponent<UnityEngine.UI.CanvasScaler>();scaler.uiScaleMode=UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;scaler.referenceResolution=new Vector2(1600,900);scaler.matchWidthOrHeight=.5f;
            var status=Panel("Wallet and shop state",canvas.transform,new Vector2(.5f,1),new Vector2(0,-25),new Vector2(430,78),new Color(.03f,.15f,.16f,.94f));
            status.GetComponent<UnityEngine.UI.Image>().raycastTarget=false;hud.managementText=Text("Management status",status,"",new Vector2(16,-10),new Vector2(400,64),18);
            computer.gameplayHUD=hud.gameObject;computer.statusPanel=status.gameObject;
            var shade=Panel("Computer screen",canvas.transform,new Vector2(.5f,.5f),Vector2.zero,new Vector2(1130,780),new Color(.035f,.09f,.105f,.99f));computer.panel=shade.gameObject;
            Text("Header",shade,"BẾP NHỎ  /  NHÀ CUNG CẤP",new Vector2(28,-20),new Vector2(800,45),30);
            computer.walletText=Text("Wallet",shade,"",new Vector2(790,-28),new Vector2(300,40),23);
            computer.toggleButton=Button("Toggle shop",shade,"",new Vector2(28,-78),new Vector2(680,42),new Color(.13f,.29f,.29f));computer.stateText=computer.toggleButton.GetComponentInChildren<TMP_Text>();
            Text("Column headers",shade,"MẶT HÀNG                                      GIÁ / MÓN             SỐ LƯỢNG",new Vector2(35,-137),new Vector2(1000,35),19);
            int count=computer.catalogue.products.Length;computer.addButtons=new UnityEngine.UI.Button[count];computer.removeButtons=new UnityEngine.UI.Button[count];computer.quantityTexts=new TMP_Text[count];
            for(int i=0;i<count;i++)
            {
                float y=-178-i*44;var product=computer.catalogue.products[i];
                var row=Panel("Product "+product.id,shade,new Vector2(0,1),new Vector2(28,y),new Vector2(1074,40),i%2==0?new Color(.08f,.17f,.19f):new Color(.06f,.13f,.15f));row.GetComponent<UnityEngine.UI.Image>().raycastTarget=false;
                Text("Name",row,product.title+(product.IsEquipment?"  /  THIẾT BỊ":"  /  NGUYÊN LIỆU"),new Vector2(12,-7),new Vector2(540,30),19);
                Text("Price",row,"$"+product.price,new Vector2(590,-7),new Vector2(150,30),20);
                computer.removeButtons[i]=Button("Minus",row,"-",new Vector2(808,-2),new Vector2(55,36),new Color(.18f,.31f,.32f));
                computer.quantityTexts[i]=Text("Quantity",row,"0",new Vector2(880,-6),new Vector2(55,30),21);
                computer.addButtons[i]=Button("Plus",row,"+",new Vector2(945,-2),new Vector2(95,36),new Color(.13f,.42f,.34f));
            }
            computer.cartText=Text("Cart",shade,"",new Vector2(28,-591),new Vector2(640,38),24);
            computer.checkoutButton=Button("Checkout",shade,"ĐẶT HÀNG",new Vector2(755,-586),new Vector2(345,48),new Color(.7f,.36f,.12f));
            computer.messageText=Text("Message",shade,"",new Vector2(28,-646),new Vector2(1070,36),19);computer.messageText.textWrappingMode=TextWrappingModes.Normal;
            computer.deliveryText=Text("Delivery status",shade,"",new Vector2(28,-690),new Vector2(760,35),18);
            computer.clearButton=Button("Clear cart",shade,"XÓA GIỎ",new Vector2(28,-730),new Vector2(200,34),new Color(.18f,.26f,.28f));
            computer.closeButton=Button("Close PC",shade,"THOÁT / ESC",new Vector2(865,-730),new Vector2(235,34),new Color(.18f,.26f,.28f));shade.gameObject.SetActive(false);
        }
    }
}
