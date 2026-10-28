using System;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object=UnityEngine.Object;
namespace FastFoodPrototype.Editor
{
    public static class Stage5SceneBuilder
    {
        const string Out="Assets/_Game/Stage5/";
        const string Kitchen="Assets/Pandazole_Ultimate_Pack/Pandazole Kitchen Food/Prefabs/";
        static Material Mat(Material original)
        {
            if(!original||original.shader.name.StartsWith("Universal Render Pipeline/"))return original;
            string path=Out+"Materials/"+AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(original))+".mat";var existing=AssetDatabase.LoadAssetAtPath<Material>(path);if(existing)return existing;
            var m=new Material(Shader.Find("Universal Render Pipeline/Lit")){name=original.name+" Stage5 URP"};
            if(original.HasProperty("_Color"))m.SetColor("_BaseColor",original.GetColor("_Color"));
            if(original.HasProperty("_MainTex")){m.SetTexture("_BaseMap",original.GetTexture("_MainTex"));m.SetTextureScale("_BaseMap",original.GetTextureScale("_MainTex"));m.SetTextureOffset("_BaseMap",original.GetTextureOffset("_MainTex"));}
            m.SetFloat("_Smoothness",.2f);AssetDatabase.CreateAsset(m,path);return m;
        }
        static Bounds Bounds(GameObject go){var rs=go.GetComponentsInChildren<Renderer>(true).Where(r=>!r.GetComponent<TMP_Text>()).ToArray();var b=rs[0].bounds;foreach(var r in rs.Skip(1))b.Encapsulate(r.bounds);return b;}
        static GameObject Model(string path,Transform parent,Vector3 floor,float width,bool collider=true)
        {
            var go=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(path));go.transform.SetParent(parent,false);
            foreach(var m in go.GetComponentsInChildren<MonoBehaviour>(true))Object.DestroyImmediate(m);
            foreach(var c in go.GetComponentsInChildren<Collider>(true))Object.DestroyImmediate(c);
            foreach(var r in go.GetComponentsInChildren<Renderer>(true)){r.sharedMaterials=r.sharedMaterials.Select(Mat).ToArray();r.lightmapIndex=-1;}
            var b=Bounds(go);go.transform.localScale*=width/Mathf.Max(b.size.x,b.size.z);b=Bounds(go);go.transform.position+=floor-new Vector3(b.center.x,b.min.y,b.center.z);
            if(collider){b=Bounds(go);var box=go.AddComponent<BoxCollider>();box.center=go.transform.InverseTransformPoint(b.center);box.size=new Vector3(b.size.x/go.transform.lossyScale.x,b.size.y/go.transform.lossyScale.y,b.size.z/go.transform.lossyScale.z);}
            return go;
        }
        static GameObject CopyVisual(GameObject source,Transform parent,Vector3 position)
        {
            var go=Object.Instantiate(source,parent);go.transform.position=position;go.transform.rotation=source.transform.rotation;go.transform.localScale=source.transform.lossyScale;
            foreach(var m in go.GetComponentsInChildren<MonoBehaviour>(true))Object.DestroyImmediate(m);
            foreach(var c in go.GetComponentsInChildren<Collider>(true))Object.DestroyImmediate(c);
            foreach(var t in go.GetComponentsInChildren<Transform>(true))t.gameObject.layer=2;return go;
        }
        static void Label(string value,Transform parent,Vector3 position,TMP_FontAsset font,float size=5)
        {var go=new GameObject(value);go.transform.SetParent(parent);go.transform.position=position;var text=go.AddComponent<TextMeshPro>();text.font=font;text.fontSize=size;text.color=new Color(1,.8f,.3f);text.alignment=TextAlignmentOptions.Center;text.rectTransform.sizeDelta=new Vector2(4,1);text.transform.localScale=Vector3.one*.17f;text.transform.rotation=Quaternion.Euler(0,180,0);text.text=value;}
        static CookingLane Lane(RestaurantTasks tasks,int index,float x)
        {
            var go=new GameObject("Bếp NPC "+(index+1));go.transform.SetParent(tasks.transform);var lane=go.AddComponent<CookingLane>();lane.index=index;lane.compact=true;
            var counterAnchor=new GameObject("Existing counter work surface").transform;counterAnchor.SetParent(go.transform);counterAnchor.position=new Vector3(x,1.42f,20.15f);lane.workSurface=counterAnchor;
            var stove=Model(Kitchen+"Prop_MiniStove.prefab",go.transform,new Vector3(x-.5f,1.45f,20.15f),.68f);var top=Bounds(stove).max.y;
            var source=tasks.day.burger;var flow=go.AddComponent<BurgerWorkflow>();lane.workflow=flow;flow.recipe=source.recipe;flow.hud=source.hud;flow.carry=source.carry;flow.inventory=source.inventory;flow.customers=source.customers;flow.orderOwner=source;flow.orderBurgers=new GameObject[0];flow.orderCosts=new float[0];flow.rawPattyMaterial=source.rawPattyMaterial;flow.cookedPattyMaterial=source.cookedPattyMaterial;
            flow.grillPatty=CopyVisual(source.grillPatty,go.transform,new Vector3(x-.5f,top+.04f,20.15f));flow.pickupPatty=CopyVisual(source.pickupPatty,go.transform,new Vector3(x+.12f,1.5f,20.15f));
            flow.assemblyTray=CopyVisual(source.assemblyTray,go.transform,new Vector3(x+.55f,1.46f,20.15f));flow.assemblyTrayPatty=CopyVisual(source.assemblyTrayPatty,go.transform,new Vector3(x+.45f,1.5f,20.15f));
            flow.bottomBun=CopyVisual(source.bottomBun,go.transform,new Vector3(x+.55f,1.5f,20.15f));flow.lettuce=CopyVisual(source.lettuce,go.transform,new Vector3(x+.55f,1.54f,20.15f));flow.assembledPatty=CopyVisual(source.assembledPatty,go.transform,new Vector3(x+.55f,1.58f,20.15f));flow.sauce=CopyVisual(source.sauce,go.transform,new Vector3(x+.55f,1.62f,20.15f));flow.topBun=CopyVisual(source.topBun,go.transform,new Vector3(x+.55f,1.66f,20.15f));
            flow.heldRaw=CopyVisual(source.heldRaw,go.transform,Vector3.zero);flow.heldPattyTray=CopyVisual(source.heldPattyTray,go.transform,Vector3.zero);flow.heldBurgerTray=CopyVisual(source.heldBurgerTray,go.transform,Vector3.zero);flow.heldRaw.SetActive(false);flow.heldPattyTray.SetActive(false);flow.heldBurgerTray.SetActive(false);
            Label("BẾP "+(index+1)+" / NHÂN VIÊN",go.transform,new Vector3(x,2.7f,20.75f),tasks.font,12);
            return lane;
        }
        public static string FixKitchenLayout()
        {
            if(EditorApplication.isPlaying)throw new Exception("Stop Play first");var tasks=Object.FindFirstObjectByType<RestaurantTasks>();
            for(int i=1;i<tasks.lanes.Length;i++)
            {
                var lane=tasks.lanes[i];float x=i==1?-5.2f:-.65f;
                var table=lane.GetComponentsInChildren<Transform>(true).FirstOrDefault(t=>t.name=="Prop_KitchenTable_01");if(table)Object.DestroyImmediate(table.gameObject);
                var current=lane.workflow.grillPatty.transform.position;var delta=new Vector3(x-.5f-current.x,0,17.65f-current.z);lane.transform.position+=delta;
                var anchor=lane.transform.Find("Existing counter work surface");if(!anchor){anchor=new GameObject("Existing counter work surface").transform;anchor.SetParent(lane.transform);}anchor.position=new Vector3(x,1.42f,17.65f);lane.workSurface=anchor;lane.approachOffset=Vector3.forward*1.25f;
            }
            var glass=tasks.cleaning.First(c=>c.kind==CleaningKind.Glass);glass.transform.position=new Vector3(8.69f,1.8f,4.6f);glass.approach=new Vector3(7.5f,.15f,4.6f);glass.stain.transform.localRotation=Quaternion.Euler(0,90,0);
            foreach(var spot in tasks.cleaning)spot.gameObject.layer=0;
            foreach(var slot in Object.FindObjectsByType<StockSlot>(FindObjectsSortMode.None).Where(StockArea.IsWarehouse))slot.GetComponent<Collider>().isTrigger=false;
            tasks.day.customers.patienceSeconds=300;
            if(tasks.ticketTray.position.z<19)
            {tasks.ticketTray.position=new Vector3(-3.35f,1.45f,20.12f);foreach(Transform child in tasks.ticketTray)child.localScale*=.95f/1.5f;}
            tasks.ticketApproachOffset=new Vector3(0,0,-1.25f);
            var printer=tasks.GetComponentsInChildren<Transform>(true).FirstOrDefault(t=>t.name=="FFK_ReceiptPrinter_01_01");if(printer)printer.position+=new Vector3(-3.35f-printer.position.x,0,20.68f-printer.position.z);
            EditorSceneManager.MarkSceneDirty(tasks.gameObject.scene);EditorSceneManager.SaveScene(tasks.gameObject.scene);return "Two NPC stoves moved onto the existing counter, reachable from kitchen aisle.";
        }
        static CleaningSpot Spot(RestaurantTasks tasks,string id,CleaningKind kind,Vector3 point,Vector3 approach,float dirt)
        {
            var go=new GameObject("Cleaning / "+id);go.transform.SetParent(tasks.transform);go.transform.position=point;var spot=go.AddComponent<CleaningSpot>();spot.id=id;spot.kind=kind;spot.approach=approach;spot.dirt=dirt;spot.stationName=spot.Title;
            var stain=GameObject.CreatePrimitive(PrimitiveType.Quad);stain.name="Visible dirt / "+kind;stain.transform.SetParent(go.transform,false);stain.transform.localScale=kind==CleaningKind.Glass?new Vector3(.7f,.6f,1):new Vector3(.55f,.4f,1);stain.transform.localRotation=kind==CleaningKind.Glass?Quaternion.Euler(0,180,0):Quaternion.Euler(90,0,0);Object.DestroyImmediate(stain.GetComponent<Collider>());
            var material=new Material(Shader.Find("Universal Render Pipeline/Unlit"));material.name="Dirt "+id;material.color=kind==CleaningKind.Mop?new Color(.18f,.35f,.38f):new Color(.26f,.18f,.09f);AssetDatabase.CreateAsset(material,Out+"Materials/Dirt_"+id+".mat");stain.GetComponent<Renderer>().sharedMaterial=material;spot.stain=stain;
            var box=go.AddComponent<BoxCollider>();box.isTrigger=false;box.size=kind==CleaningKind.Glass?new Vector3(.75f,.65f,.03f):new Vector3(.6f,.025f,.5f);go.layer=2;
            PersistIdentity.Ensure(go,"stage5/clean/"+id);return spot;
        }
        [MenuItem("Fast Food Prototype/Build Stage 5 Staff Tasks")]
        public static string Build()
        {
            if(EditorApplication.isPlaying)throw new Exception("Stop Play first");var day=Object.FindFirstObjectByType<ShopDay>();if(!day)throw new Exception("Open Stage4 scene");if(day.tasks)return "Stage5 already built";
            foreach(var folder in new[]{"Materials","Prefabs"})Directory.CreateDirectory(Out+folder);AssetDatabase.Refresh();
            var root=new GameObject("STAGE 5 / Restaurant jobs and staff");root.transform.SetParent(day.transform,false);var tasks=root.AddComponent<RestaurantTasks>();tasks.day=day;tasks.font=day.hud.modeText.font;day.tasks=tasks;
            var originalLane=new GameObject("Bếp 1 / Original burger line").AddComponent<CookingLane>();originalLane.transform.SetParent(root.transform);originalLane.index=0;originalLane.workflow=day.burger;originalLane.workSurface=day.burger.grillPatty.transform.parent;tasks.lanes=new[]{originalLane,Lane(tasks,1,3.1f),Lane(tasks,2,6.25f)};
            tasks.ticketTray=new GameObject("Order receipt tray").transform;tasks.ticketTray.SetParent(root.transform);tasks.ticketTray.position=new Vector3(-3.5f,1.45f,17.5f);
            Model(Kitchen+"Prop_Tray.prefab",tasks.ticketTray,new Vector3(-3.5f,1.42f,17.5f),1.5f,false);
            var printer=Model("Assets/Brick Project Studio/Fast Food Restaurant Kit/_Prefabs/Props/Electronics/FFK_ReceiptPrinter_01_01.prefab",root.transform,new Vector3(-4.35f,1.42f,17.55f),.4f,false);
            var register=new GameObject("Nhận order và in phiếu");register.transform.SetParent(root.transform);register.transform.position=new Vector3(-3.5f,1.5f,17.55f);var counter=register.AddComponent<OrderCounterStation>();counter.tasks=tasks;counter.stationName="Quầy order và khay phiếu";var rc=register.AddComponent<BoxCollider>();rc.size=new Vector3(1.2f,.22f,.55f);
            Label("ORDER / IN PHIẾU [E]",root.transform,new Vector3(-3.5f,2.25f,17.5f),tasks.font,12);
            // Real storage shelves occupy the rear stockroom; each slot is independently saved.
            for(int rack=0;rack<2;rack++)
            {
                var area=new GameObject("Warehouse rack "+(rack+1));area.transform.SetParent(root.transform);area.AddComponent<StockArea>().kind=StockAreaKind.Warehouse;
                Model(Kitchen+"Prop_StorageShelve.prefab",area.transform,new Vector3(4+rack*2.7f,.1f,27.4f),2.15f);
                for(int n=0;n<6;n++){var slot=new GameObject("Warehouse stock slot").AddComponent<StockSlot>();slot.transform.SetParent(area.transform);slot.transform.position=new Vector3(3.4f+rack*2.7f+(n%3)*.6f,.65f+(n/3)*.65f,27.1f);slot.anchor=slot.transform;slot.storage=SlotStorage.Worktop;slot.carry=day.burger.carry;slot.stationName="Ô kho sau";var c=slot.gameObject.AddComponent<BoxCollider>();c.size=new Vector3(.48f,.35f,.45f);c.isTrigger=true;PersistIdentity.Ensure(slot.gameObject,"stage5/warehouse/"+rack+"/"+n);}
                Label("KHO / NHẬN VÀ CẤT HÀNG",area.transform,new Vector3(4+rack*2.7f,2.6f,27.4f),tasks.font,11);
            }
            var spots=new[]{
                Spot(tasks,"table1",CleaningKind.Table,new Vector3(3.16f,1.31f,6.22f),new Vector3(3.16f,.15f,4.9f),.7f),
                Spot(tasks,"table2",CleaningKind.Table,new Vector3(6.15f,1.34f,9.5f),new Vector3(4.4f,.15f,8.35f),0),
                Spot(tasks,"sweep",CleaningKind.Sweep,new Vector3(-3.3f,.115f,10),new Vector3(-3.3f,.15f,10),.8f),
                Spot(tasks,"mop",CleaningKind.Mop,new Vector3(-3.3f,.118f,10.6f),new Vector3(-3.3f,.15f,10.6f),0),
                Spot(tasks,"glass",CleaningKind.Glass,new Vector3(-6.2f,1.8f,1.4f),new Vector3(-6.2f,.15f,2.65f),.65f)
            };spots[2].next=spots[3];tasks.cleaning=spots;
            var lan=day.employee.gameObject.AddComponent<StaffMember>();lan.id="lan";lan.displayName="Lan";lan.worker=day.employee;tasks.Configure(lan);tasks.staff.Add(lan);lan.transform.position=new Vector3(-5,.15f,11);
            // Store an inactive, self-contained prototype; scene references are assigned by Configure on spawn.
            var template=Object.Instantiate(lan.gameObject);template.name="NPC Casual staff template";template.SetActive(false);template.GetComponent<StaffMember>().tasks=null;template.GetComponent<EmployeeWorker>().day=null;template.GetComponent<EmployeeWorker>().workflow=null;
            tasks.employeePrefab=PrefabUtility.SaveAsPrefabAsset(template,Out+"Prefabs/CasualStaff.prefab");Object.DestroyImmediate(template);
            foreach(string name in new[]{"Nam","Hoa"})
            {var go=(GameObject)PrefabUtility.InstantiatePrefab(tasks.employeePrefab);go.transform.SetParent(root.transform);var member=go.GetComponent<StaffMember>();member.id=name.ToLowerInvariant();member.displayName=name;tasks.Configure(member);go.name=name+" / NPC Casual";go.transform.position=new Vector3(-5+tasks.staff.Count*2,.15f,11);go.SetActive(true);tasks.staff.Add(member);}
            var uiGo=new GameObject("Stage5 staff UI",typeof(RectTransform));uiGo.transform.SetParent(root.transform,false);var ui=uiGo.AddComponent<StaffTaskUI>();ui.tasks=tasks;tasks.ui=ui;ui.CreateElements();
            var events=Object.FindObjectsByType<UnityEngine.EventSystems.EventSystem>(FindObjectsSortMode.None);if(events.Length!=1)throw new Exception("Expected one EventSystem; found "+events.Length);
            var subtitle=day.hud.GetComponentsInChildren<TMP_Text>(true).FirstOrDefault(t=>t.name=="Subtitle");if(subtitle)subtitle.text="MỐC 5 / NHÂN VIÊN VÀ PHÂN CÔNG";
            FixKitchenLayout();AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(day.gameObject.scene);EditorSceneManager.SaveScene(day.gameObject.scene);
            return "Stage5: 3 cooking lanes, 3 Casual staff, physical receipts, 5 cleaning tasks, 12 warehouse slots, F conversation and Shift+V board.";
        }
    }
}
