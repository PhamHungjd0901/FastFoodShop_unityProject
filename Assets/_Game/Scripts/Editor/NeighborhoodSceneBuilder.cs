using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace FastFoodPrototype.Editor
{
    public static class NeighborhoodSceneBuilder
    {
        public const string ScenePath = "Assets/_Game/Scenes/Restaurant_Neighborhood.unity";
        public const string Output = "Assets/_Game/Neighborhood/";
        private const string Kitchen = "Assets/Pandazole_Ultimate_Pack/Pandazole Kitchen Food/Prefabs/";
        private const string City = "Assets/Pandazole_Ultimate_Pack/Pandazole City Town Pack/Prefabs/";
        private const string Food = "Assets/Styloo/3D Food Asset Pack/Prefabs/";
        private const string Kit = "Assets/Brick Project Studio/Fast Food Restaurant Kit/_Prefabs/Fast Food Build Kit/Floors Walls Ceiling Doors/";
        private static Transform root, pantry, office, city;
        private static KitchenCarry carry;
        private static TMP_FontAsset font;
        private static readonly Dictionary<Material, Material> converted = new Dictionary<Material, Material>();
        private static readonly List<Renderer> roofs = new List<Renderer>();
        private static readonly List<StockSlot> dry = new List<StockSlot>(), cold = new List<StockSlot>(), frozen = new List<StockSlot>(), utensils = new List<StockSlot>();

        [MenuItem("Fast Food Prototype/Create Neighborhood Expansion")]
        public static void Build()
        {
            if (EditorApplication.isPlaying || SceneManager.GetActiveScene().isDirty) throw new InvalidOperationException("Stop Play and save current scene first.");
            if (File.Exists(ScenePath)) throw new InvalidOperationException("Neighborhood already exists; open that scene instead.");
            Directory.CreateDirectory(Output + "Materials"); Directory.CreateDirectory(Output + "FoodVisuals"); AssetDatabase.Refresh();
            AssetDatabase.CopyAsset(FastFoodKitSceneBuilder.ScenePath, ScenePath);
            var scene = EditorSceneManager.OpenScene(ScenePath);
            root = new GameObject("Neighborhood Expansion").transform;
            pantry = Child("PANTRY / Pandazole Kitchen Food", root);
            office = Child("OFFICE / empty room for future online ordering", root);
            city = Child("NEIGHBORHOOD / Pandazole City Town Pack", root);
            converted.Clear(); roofs.Clear(); dry.Clear(); cold.Clear(); frozen.Clear(); utensils.Clear();
            var player = Object.FindFirstObjectByType<FPSController>();
            var flow = Object.FindFirstObjectByType<BurgerWorkflow>();
            var hud = Object.FindFirstObjectByType<PrototypeHUD>(); font = hud.modeText.font;
            carry = player.gameObject.AddComponent<KitchenCarry>(); carry.burger = flow; carry.hud = hud;
            carry.hand = Child("Stock item in hand", player.cameraTransform); carry.hand.localPosition = new Vector3(.23f, -.38f, .8f);
            hud.carry = carry; flow.carry = carry;
            var imported = Object.FindFirstObjectByType<BurgerSceneLayout>().importedRestaurant;
            // Reuse the left rear dining bay as a stock room, retaining every original vendor asset on disk.
            foreach (var t in imported.GetComponentsInChildren<Transform>(true).Where(t => t.parent && t.parent.name == "Furniture" && t.position.x < -9 && t.position.z > 14).ToArray()) t.gameObject.SetActive(false);
            EnableExistingDoors(imported);
            BuildPantry(); BuildOffice(imported); BuildNeighborhood();
            var grounds=imported.GetComponentsInChildren<Transform>(true).Where(t=>t.name.StartsWith("Concrete Plane")).ToArray();
            foreach(var t in grounds)t.gameObject.SetActive(false);
            if(grounds.Length>0){grounds[0].gameObject.SetActive(true);grounds[0].position=new Vector3(-3.75f,-.14f,15);grounds[0].localScale=new Vector3(12,1,12);}
            var modes = Object.FindFirstObjectByType<CameraModeManager>();
            modes.hideInOverview = modes.hideInOverview.Concat(roofs).ToArray();
            modes.buildCamera.transform.SetPositionAndRotation(new Vector3(-3.75f, 75, 17), Quaternion.Euler(90, 0, 0)); modes.buildCamera.orthographicSize = 43;
            hud.GetComponentsInChildren<TMP_Text>().First(t => t.name == "Subtitle").text = "KHO THỰC PHẨM / VĂN PHÒNG / KHU PHỐ";
            var controls = hud.GetComponentsInChildren<TMP_Text>().FirstOrDefault(t => t.text.Contains("WASD"));
            if (controls) controls.text = "WASD Di chuyển  /  CHUỘT Nhìn quanh\nE Tương tác  /  Q Trả đồ  /  TAB Tổng quan  /  ESC Mở chuột";
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) }.Concat(EditorBuildSettings.scenes.Where(s => s.path != ScenePath)).ToArray();
            Polish();
            AssetDatabase.SaveAssets(); EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene);
            Debug.Log("Neighborhood built: " + Object.FindObjectsByType<StockItem>(FindObjectsSortMode.None).Length + " interactive stock items, three fridges, pantry appliances, office, roads and delivery truck.");
        }

        private static Transform Child(string name, Transform parent) { var t = new GameObject(name).transform; t.SetParent(parent, false); return t; }
        public static Bounds Bounds(GameObject go)
        {
            var rs = go.GetComponentsInChildren<Renderer>(true); var b = rs[0].bounds; foreach (var r in rs.Skip(1)) b.Encapsulate(r.bounds); return b;
        }
        private static GameObject Spawn(string path, Transform parent, Vector3 floorCenter, float yaw = 0)
        {
            var source = AssetDatabase.LoadAssetAtPath<GameObject>(path); if (!source) throw new FileNotFoundException(path);
            var go = (GameObject)PrefabUtility.InstantiatePrefab(source); go.transform.SetParent(parent, false); go.transform.rotation = Quaternion.Euler(0, yaw, 0);
            foreach (var m in go.GetComponentsInChildren<MonoBehaviour>(true)) if (m) m.enabled = false;
            foreach (var r in go.GetComponentsInChildren<Renderer>(true)) { r.sharedMaterials = r.sharedMaterials.Select(ConvertMaterial).ToArray(); r.lightmapIndex = -1; }
            if(path.Contains("Prop_Fridge_")||path.Contains("Prop_StorageShelve"))
                foreach(var c in go.GetComponentsInChildren<Collider>()) { if(c is MeshCollider mc)mc.convex=false; else Object.DestroyImmediate(c); }
            var b = Bounds(go); go.transform.position += floorCenter - new Vector3(b.center.x, b.min.y, b.center.z);
            MeshColliders(go); return go;
        }
        private static void MeshColliders(GameObject go)
        {
            foreach (var mf in go.GetComponentsInChildren<MeshFilter>(true)) if (mf.sharedMesh && !mf.GetComponent<Collider>()) mf.gameObject.AddComponent<MeshCollider>().sharedMesh = mf.sharedMesh;
        }
        private static GameObject Fit(string path, Transform parent, Vector3 center, Vector3 size, float yaw = 0)
        {
            var g = Spawn(path, parent, Vector3.zero, yaw); var b = Bounds(g);
            // Fit axis-aligned objects in world space by scaling a neutral parent.
            var holder = Child(g.name + " fitted", parent); g.transform.SetParent(holder, true);
            holder.localScale = new Vector3(size.x / b.size.x, size.y / b.size.y, size.z / b.size.z);
            holder.position += center - Bounds(g).center; return holder.gameObject;
        }
        private static void Label(string text, Vector3 at, Transform parent, float yaw = 0, float width = 3, float size = 4)
        {
            var t = Child("Sign / " + text, parent); t.position = at; t.rotation = Quaternion.Euler(0, yaw, 0);
            var label = t.gameObject.AddComponent<TextMeshPro>(); label.font = font; label.text = text; label.fontSize = size; label.color = new Color(1,.82f,.4f);
            label.alignment = TextAlignmentOptions.Center; label.rectTransform.sizeDelta = new Vector2(width * 8, 6); label.transform.localScale = Vector3.one * .125f;
        }
        private static void LightAt(Vector3 at, Transform parent, float range = 7)
        {
            var light = Child("Warm work light", parent).gameObject.AddComponent<Light>(); light.transform.position = at; light.type = LightType.Point; light.range = range; light.intensity = 3; light.color = new Color(1,.91f,.78f);
        }

        private static void EnableExistingDoors(GameObject imported)
        {
            foreach (var t in imported.GetComponentsInChildren<Transform>(true).Where(t => t.name == "FFK_Door" || t.name.StartsWith("ExtInt_FFK_Door_01_01")))
            {
                var door = t.gameObject.AddComponent<InteractiveDoor>(); door.leaf = t; door.stationName = "Cửa cửa hàng";
                if(Mathf.Abs(t.position.x+8.2f)<.15f&&Mathf.Abs(t.position.z-16.19f)<.2f)door.openAngle=-100;
                var coll = t.GetComponent<Collider>(); if (!coll) MeshColliders(t.gameObject);
            }
        }
        private static StockSlot Slot(Transform parent, Vector3 at, SlotStorage storage, KitchenFridge fridge = null, float yaw = 0)
        {
            var go = Child("Stock slot " + storage, parent).gameObject; go.transform.position = at; go.transform.rotation = Quaternion.Euler(0,yaw,0);
            var slot = go.AddComponent<StockSlot>(); slot.carry = carry; slot.storage = storage; slot.fridge = fridge; slot.stationName = storage == SlotStorage.Refrigerator ? "Ngăn mát" : storage == SlotStorage.Freezer ? "Ngăn đông" : "Ô để đồ";
            var box = go.AddComponent<BoxCollider>(); box.size = new Vector3(.40f,.25f,.35f); box.center = Vector3.up * .10f;
            slot.anchor = Child("Item anchor", go.transform);
            // A native plate makes empty storage positions visible and selectable.
            var plate = Spawn(Kitchen + "Prop_Plate_01.prefab", go.transform, at);
            var b = Bounds(plate); plate.transform.localScale *= .32f / Mathf.Max(b.size.x,b.size.z); plate.transform.position += at - new Vector3(Bounds(plate).center.x, Bounds(plate).min.y, Bounds(plate).center.z);
            foreach (var c in plate.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(c);
            slot.anchor.position = at + Vector3.up * .035f; return slot;
        }
        private static void Fridge(string name, Vector3 at, SlotStorage storage, List<StockSlot> slots)
        {
            var go = Spawn(Kitchen + "Prop_Fridge_01.prefab", pantry, at, 90); go.name = name;
            var f = go.AddComponent<KitchenFridge>(); f.stationName = name;
            f.doors = new[] { go.transform.Find("Prop_Fridge_01_p02"), go.transform.Find("Prop_Fridge_01_p03") }; f.angles = new[] { 105f, -105f };
            // Slots sit inside the cabinet, facing the aisle. The cold gate also prevents ray access while closed.
            for (int row = 0; row < 3; row++) for (int col = 0; col < 3; col++)
            {
                var p = go.transform.TransformPoint(new Vector3(new[]{-.52f,-.16f,.4f}[col],new[]{.477f,.833f,1.54f}[row],.05f));
                slots.Add(Slot(go.transform,p,storage,f,90));
            }
            Label(name, at + new Vector3(.6f,2.55f,0),pantry,-90,2,5);
        }
        private static void Shelf(Vector3 at, float yaw, SlotStorage kind, List<StockSlot> slots, string name)
        {
            var g = Spawn(Kitchen+"Prop_StorageShelve.prefab",pantry,at,yaw); g.name=name;
            for(int row=0;row<3;row++) for(int col=0;col<4;col++)
            {
                var p=g.transform.TransformPoint(new Vector3((col-1.5f)*.52f,.45f+row*.55f,0)); slots.Add(Slot(g.transform,p,kind,null,yaw));
            }
            Label(name,at+Vector3.up*2.5f,pantry,yaw+180,2.5f,4);
        }
        private static void BuildPantry()
        {
            Fridge("TỦ MÁT / THỊT & TRỨNG",new Vector3(-15.45f,.1f,19.3f),SlotStorage.Refrigerator,cold);
            Fridge("TỦ MÁT / RAU & MÓN ĂN",new Vector3(-15.45f,.1f,16.7f),SlotStorage.Refrigerator,cold);
            Fridge("TỦ ĐÔNG / KEM",new Vector3(-15.45f,.1f,14.1f),SlotStorage.Freezer,frozen);
            Shelf(new Vector3(-12.9f,.1f,20.55f),180,SlotStorage.DryShelf,dry,"BÁNH / ĐỒ KHÔ");
            Shelf(new Vector3(-10.3f,.1f,20.55f),180,SlotStorage.DryShelf,dry,"BÁNH KẸO / GIA VỊ");
            Shelf(new Vector3(-9.35f,.1f,17.0f),-90,SlotStorage.Utensils,utensils,"DỤNG CỤ BẾP");
            // Preparation island, clear of the doorway into the burger kitchen.
            var table=Spawn(Kitchen+"Prop_KitchenTable_01.prefab",pantry,new Vector3(-12.3f,.1f,14.6f));
            float top=Bounds(table).max.y;
            for(int i=0;i<3;i++) Slot(pantry,new Vector3(-12.85f+i*.55f,top,14.6f),SlotStorage.Worktop);
            Label("BÀN ĐẶT ĐỒ / E đặt · Q trả lại",new Vector3(-12.3f,2.4f,14.7f),pantry,0,3,4);
            Appliance("Prop_Griller",new Vector3(-10.1f,.1f,12.5f),KitchenProcess.Heat,"BẾP NƯỚNG / HÂM");
            Appliance("Prop_Frier",new Vector3(-12.1f,.1f,12.5f),KitchenProcess.Fry,"BẾP CHIÊN");
            Appliance("Prop_Sink_01",new Vector3(-14.1f,.1f,12.5f),KitchenProcess.Wash,"RỬA DỤNG CỤ");
            var cutTable=Spawn(Kitchen+"Prop_KitchenTable_01.prefab",pantry,new Vector3(-10.3f,.1f,14.7f));
            var board=Spawn(Kitchen+"Prop_CuttingPlate.prefab",pantry,new Vector3(-10.3f,Bounds(cutTable).max.y,14.7f));
            var cut=board.AddComponent<KitchenAppliance>(); cut.carry=carry; cut.process=KitchenProcess.Cut; cut.stationName="THỚT SƠ CHẾ";
            cut.workPoint=Child("Cut food",board.transform);cut.workPoint.position=new Vector3(-10.3f,Bounds(board).max.y+.03f,14.7f);
            var cb=board.AddComponent<BoxCollider>(); cb.size=new Vector3(.8f,.2f,.6f);
            Label("SƠ CHẾ RAU",new Vector3(-10.3f,2.2f,14.7f),pantry,0,2,4);
            LightAt(new Vector3(-12.2f,3.3f,18),pantry); LightAt(new Vector3(-12.2f,3.3f,13.4f),pantry);
            // The catalogue contains real individual asset instances; moving an item never duplicates stock.
            Stock(cold[0],Food+"meatraw.prefab","Thịt sống",FoodStorage.Chilled,true,false,false,false,Food+"meatcooked.prefab");
            Stock(cold[1],Kitchen+"Food_Egg.prefab","Trứng",FoodStorage.Chilled,true,false,false,false,Kitchen+"Food_Sunny Egg.prefab");
            Stock(cold[2],Kitchen+"Food_Chicken Breast.prefab","Ức gà",FoodStorage.Chilled,true,true,false,false,Kitchen+"Food_Seared Chicken.prefab");
            Stock(cold[3],Food+"buttersingle.prefab","Bơ",FoodStorage.Chilled);
            Stock(cold[4],Food+"cheeseslice.prefab","Phô mai",FoodStorage.Chilled);
            Stock(cold[5],Kitchen+"Food_Milk Bottle.prefab","Sữa",FoodStorage.Chilled);
            Stock(cold[6],Food+"salad.prefab","Rau xà lách",FoodStorage.Chilled,false,false,true,false,null,Kitchen+"Food_Chopped Lettuce.prefab");
            Stock(cold[7],Food+"tomato.prefab","Cà chua",FoodStorage.Chilled,false,false,true,false,null,Food+"tomatoslice.prefab");
            Stock(cold[9],Food+"strawberry.prefab","Dâu tây",FoodStorage.Chilled,false,false,true,false,null,Food+"strawberryhalf.prefab");
            Stock(cold[10],Food+"lemon.prefab","Chanh",FoodStorage.Chilled,false,false,true,false,null,Food+"lemonslice.prefab");
            Stock(cold[11],Food+"cakewhite.prefab","Bánh kem",FoodStorage.Chilled);
            Stock(cold[12],Food+"eclairwtop.prefab","Bánh éclair",FoodStorage.Chilled);
            Stock(cold[13],Food+"sushisSetwithSushis.prefab","Set sushi",FoodStorage.Chilled);
            Stock(cold[14],Food+"ramenPork.prefab","Thịt ramen",FoodStorage.Chilled,true);
            Stock(cold[15],Food+"ramenEggHalf.prefab","Trứng ramen",FoodStorage.Chilled);
            Stock(cold[16],Kitchen+"Food_Carrot.prefab","Cà rốt",FoodStorage.Chilled,false,false,true,false,null,Kitchen+"Food_Chopped Carrot.prefab");
            string[] ice={"icecreamvanillawithtop","icecreamStrawberrywithtop","icecreamChocowithtop"};
            for(int i=0;i<ice.Length;i++) Stock(frozen[i],Food+ice[i]+".prefab",new[]{"Kem vani","Kem dâu","Kem chocolate"}[i],FoodStorage.Frozen);
            string[] names={"burgerall","friespocketwithFries","chipsbottle","pizzaslice","pizzabox","croissant","cookie","pancakeall","macaron","candy","chocolateBar","lollipopred","flourbag_low","sugarcubestack","paindemie","saltshaker","ramennoodles","ramenAlgue","beanscan","cafeseed","potatowithgreen","friesketchup"};
            string[] vi={"Burger mẫu","Khoai tây chiên","Snack khoai","Miếng pizza","Hộp pizza","Croissant","Bánh quy","Pancake","Macaron","Kẹo","Chocolate","Kẹo que","Túi bột","Đường viên","Bánh mì","Lọ muối","Mì ramen","Rong biển","Đậu hộp","Hạt cà phê","Khoai tây","Sốt ketchup"};
            for(int i=0;i<names.Length;i++) Stock(dry[i],Food+names[i]+".prefab",vi[i],FoodStorage.Dry,i==0||i==3||i==17,i==20,false,false,i==20?Food+"friespocketwithFries.prefab":null);
            string[] tools={"Prop_Plate_01","Prop_Bowel_01","Prop_Pan_01","Prop_Pot_01","Prop_BurgerSpatula","Prop_Knife_01","Prop_PizzaCutter","Prop_RollingPin","Prop_WhipMixer","Prop_Cup_01"};
            string[] toolNames={"Đĩa","Bát","Chảo","Nồi","Xẻng lật burger","Dao","Dao cắt pizza","Cây cán bột","Phới đánh","Cốc"};
            for(int i=0;i<tools.Length;i++) Stock(utensils[i],Kitchen+tools[i]+".prefab",toolNames[i],FoodStorage.Utensil,false,false,false,true);
        }
        private static void Appliance(string prefab,Vector3 at,KitchenProcess process,string name)
        {
            var g=Spawn(Kitchen+prefab+".prefab",pantry,at,180); var a=g.AddComponent<KitchenAppliance>();a.carry=carry;a.process=process;a.stationName=name;
            a.workPoint=Child("Processing item",g.transform);a.workPoint.position=new Vector3(at.x,Bounds(g).max.y+.08f,at.z);
            Label(name,new Vector3(at.x,2.3f,at.z+.4f),pantry,0,2,4);
        }
        private static void Stock(StockSlot slot,string path,string name,FoodStorage storage,bool heat=false,bool fry=false,bool cut=false,bool wash=false,string cooked=null,string chopped=null)
        {
            var go=Child(name,slot.anchor).gameObject; var item=go.AddComponent<StockItem>();item.displayName=name;item.storage=storage;item.canHeat=heat;item.canFry=fry;item.canCut=cut;item.canWash=wash;
            var visual=FoodVisual(path); item.visual=(GameObject)PrefabUtility.InstantiatePrefab(visual,go.transform);item.visual.transform.localPosition=Vector3.zero;
            if(cooked!=null)item.cookedVisual=FoodVisual(cooked); if(chopped!=null)item.cutVisual=FoodVisual(chopped);slot.item=item;
        }
        private static GameObject FoodVisual(string path)
        {
            string target=Output+"FoodVisuals/"+AssetDatabase.AssetPathToGUID(path)+".prefab";
            var existing=AssetDatabase.LoadAssetAtPath<GameObject>(target);if(existing)return existing;
            var wrapper=new GameObject(Path.GetFileNameWithoutExtension(path));var model=Spawn(path,wrapper.transform,Vector3.zero);
            var b=Bounds(model);model.transform.localScale*=.31f/Mathf.Max(b.size.x,b.size.y,b.size.z);
            b=Bounds(model);model.transform.position-=new Vector3(b.center.x,b.min.y,b.center.z);
            foreach(var c in model.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(c);
            foreach(var rb in model.GetComponentsInChildren<Rigidbody>()) Object.DestroyImmediate(rb);
            var prefab=PrefabUtility.SaveAsPrefabAsset(wrapper,target);Object.DestroyImmediate(wrapper);return prefab;
        }

        private static void BuildOffice(GameObject imported)
        {
            // Create a real 1.5 m doorway at the end of the existing staff corridor, away from burger benches.
            foreach(var r in imported.GetComponentsInChildren<Renderer>(true).Where(r=>r.name.Contains("Wall_01")&&Mathf.Abs(r.bounds.center.x+7.5f)<.1f&&r.bounds.center.z>21&&r.bounds.size.z<.4f).ToArray()) r.gameObject.SetActive(false);
            Doorway(-7.5f,21.25f,"CỬA VĂN PHÒNG");
            for(int x=0;x<4;x++)for(int z=0;z<3;z++)
            {
                float px=-7.5f+x*2.5f,pz=22.5f+z*2.5f;
                Fit(Kit+"Int_FFK_01_Floor_01.prefab",office,new Vector3(px,.05f,pz),new Vector3(2.5f,.1f,2.5f));
                var roof=Fit(Kit+"Int_FFK_01_Ceiling_01.prefab",office,new Vector3(px,4.05f,pz),new Vector3(2.5f,.1f,2.5f)); roofs.AddRange(roof.GetComponentsInChildren<Renderer>());
            }
            Wall(new Vector3(-8.75f,2,25),new Vector3(.2f,4,7.5f));Wall(new Vector3(1.25f,2,25),new Vector3(.2f,4,7.5f));
            Wall(new Vector3(-6.25f,2,28.75f),new Vector3(5,4,.2f));
            Wall(new Vector3(0,2,28.75f),new Vector3(2.5f,4,.2f));
            Doorway(-2.5f,28.75f,"CỬA NHẬN HÀNG");
            Label("VĂN PHÒNG\nKhu đặt hàng online trong bản sau",new Vector3(-3.75f,2.7f,28.55f),office,0,6,5);
            Label("NHẬN HÀNG",new Vector3(-2.5f,3.35f,28.95f),office,180,3,5);
            LightAt(new Vector3(-5.5f,3.5f,24.5f),office,9);LightAt(new Vector3(-1,3.5f,25.5f),office,8);
        }
        private static void Wall(Vector3 center,Vector3 size) => Fit(Kit+"Int_FFK_01_Wall_01.prefab",office,center,size,size.z>size.x?90:0);
        private static void Doorway(float x,float z,string name)
        {
            Wall(new Vector3(x-.99f,2,z),new Vector3(.52f,4,.2f));Wall(new Vector3(x+.99f,2,z),new Vector3(.52f,4,.2f));Wall(new Vector3(x,3.55f,z),new Vector3(1.46f,.9f,.2f));
            var go=Spawn(Kit+"FFK_DoorFrame_01_02.prefab",office,new Vector3(x,.1f,z));
            var leaf=go.transform.Find("FFK_Door");var door=leaf.gameObject.AddComponent<InteractiveDoor>();door.leaf=leaf;door.stationName=name;door.openAngle=100;
            Label(name,new Vector3(x,3.45f,z-.16f),office,0,2.5f,4);
        }

        private static void BuildNeighborhood()
        {
            // 10 m modules form a connected loop; intersections continue into the surrounding blocks.
            for(int x=0;x<5;x++)for(int z=0;z<6;z++)
            {
                if(x!=0&&x!=4&&z!=0&&z!=5)continue;
                bool corner=(x==0||x==4)&&(z==0||z==5);
                var p=new Vector3(-21.25f+x*10,-.1f,-8.75f+z*10);
                Spawn(City+(corner?"Env_Road_Cross_01.prefab":"Env_Road_Straight_01.prefab"),city,p,(z==0||z==5)?0:90);
            }
            // Driveway links the rear road to the office receiving door, with walkable apron.
            Fit(City+"Env_Road_Free.prefab",city,new Vector3(-2.5f,0,33.25f),new Vector3(7,.2f,9));
            for(int i=0;i<3;i++) Fit(City+"Env_Road_Side_01.prefab",city,new Vector3(-3.75f+(i-1)*10,0,-1.25f),new Vector3(10,.2f,5));
            for(int i=0;i<5;i++)
            {
                Spawn(City+"Env_ResidentBuilding_0"+(i%6+1)+".prefab",city,new Vector3(-33,.1f,-6+i*11),90);
                Spawn(City+"Env_CommercialBuilding_0"+(i%4+1)+".prefab",city,new Vector3(31,.1f,-6+i*11),-90);
            }
            for(int i=0;i<4;i++)
            {
                Spawn(City+"Env_CompanyBuilding_0"+(i%4+1)+".prefab",city,new Vector3(-18+i*11,.1f,55),180);
                Spawn(City+"Env_ResidentBuilding_0"+(i%6+1)+".prefab",city,new Vector3(-18+i*11,.1f,-22),0);
            }
            for(int i=0;i<6;i++)
            {
                Spawn(City+"Prop_Tree_0"+(i%3+1)+".prefab",city,new Vector3(i%2==0?-27:25,.1f,2+(i/2)*17));
                Spawn(City+"Prop_Bush_01.prefab",city,new Vector3(11,.1f,4+i*5));
            }
            Spawn(City+"Prop_StreetSign_Parking.prefab",city,new Vector3(3,.1f,32),180);
            for(int i=0;i<3;i++) Spawn(City+"Prop_RoadCone_01.prefab",city,new Vector3(1.5f,.1f,30.5f+i*2));
            var delivery=Child("DELIVERY / Single detailed truck",root);
            var truck=Spawn("Assets/Single_detailed_truck/Prefabs/Truck.prefab",delivery,new Vector3(-2.5f,.12f,41));
            // Trailer uses the same coupling origin as the vendor model.
            var trailer=Spawn("Assets/Single_detailed_truck/Prefabs/Trailer.prefab",delivery,Vector3.zero);
            trailer.transform.position=truck.transform.position;
            Label("LỐI XE GIAO HÀNG",new Vector3(3,2.5f,33),city,180,4,5);
            Label("KHO THỰC PHẨM\nVĂN PHÒNG →",new Vector3(-8.55f,2.5f,19),pantry,-90,3,4);
            // The vendor's broad ground plane is retained as the continuous pavement under the town.
        }

        internal static Material ConvertMaterial(Material source)
        {
            if(!source||source.shader.name.StartsWith("Universal Render Pipeline/"))return source;
            if(converted.TryGetValue(source,out var prior))return prior;
            if(source.shader.name!="Standard"&&source.shader.name!="Standard (Specular setup)")return source;
            AssetDatabase.TryGetGUIDAndLocalFileIdentifier(source,out string guid,out long localId);
            string path=Output+"Materials/"+guid+"_"+localId+".mat";
            var existing=AssetDatabase.LoadAssetAtPath<Material>(path);if(existing){converted[source]=existing;return existing;}
            var tex=source.GetTexture("_MainTex");var color=source.GetColor("_Color");var scale=source.GetTextureScale("_MainTex");var offset=source.GetTextureOffset("_MainTex");
            var m=new Material(source){shader=Shader.Find("Universal Render Pipeline/Lit"),name=source.name+" URP"};m.shaderKeywords=new string[0];
            m.SetTexture("_BaseMap",tex);m.SetColor("_BaseColor",color);m.SetTextureScale("_BaseMap",scale);m.SetTextureOffset("_BaseMap",offset);
            m.SetFloat("_WorkflowMode",source.shader.name.Contains("Specular")?0:1);
            foreach(var p in new[]{"_BumpMap","_MetallicGlossMap","_SpecGlossMap","_OcclusionMap","_EmissionMap"})if(source.HasProperty(p))m.SetTexture(p,source.GetTexture(p));
            foreach(var p in new[]{"_BumpScale","_Metallic","_OcclusionStrength","_Cutoff"})if(source.HasProperty(p))m.SetFloat(p,source.GetFloat(p));
            m.SetFloat("_Smoothness",source.GetFloat("_Glossiness"));m.SetColor("_EmissionColor",source.GetColor("_EmissionColor"));if(source.HasProperty("_SpecColor"))m.SetColor("_SpecColor",source.GetColor("_SpecColor"));
            if(source.GetTexture("_BumpMap"))m.EnableKeyword("_NORMALMAP");if(source.GetColor("_EmissionColor").maxColorComponent>0)m.EnableKeyword("_EMISSION");
            if((source.HasProperty("_MetallicGlossMap")&&source.GetTexture("_MetallicGlossMap"))||(source.HasProperty("_SpecGlossMap")&&source.GetTexture("_SpecGlossMap")))m.EnableKeyword("_METALLICSPECGLOSSMAP");
            int mode=(int)source.GetFloat("_Mode");
            if(mode==1){m.SetFloat("_AlphaClip",1);m.EnableKeyword("_ALPHATEST_ON");m.renderQueue=2450;}
            if(mode>=2){m.SetFloat("_Surface",1);m.SetFloat("_SrcBlend",(float)BlendMode.SrcAlpha);m.SetFloat("_DstBlend",(float)BlendMode.OneMinusSrcAlpha);m.SetFloat("_ZWrite",0);m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");m.renderQueue=3000;}
            AssetDatabase.CreateAsset(m,path);converted[source]=m;
            if(m.GetTexture("_BaseMap")!=tex||m.GetColor("_BaseColor")!=color||m.shader.name!="Universal Render Pipeline/Lit")throw new InvalidOperationException("Material copy mismatch");return m;
        }

        [MenuItem("Fast Food Prototype/Polish Generated Neighborhood")]
        public static void Polish()
        {
            if(EditorApplication.isPlaying || SceneManager.GetActiveScene().path!=ScenePath)throw new InvalidOperationException("Open Neighborhood in Edit mode.");
            root=GameObject.Find("Neighborhood Expansion").transform;pantry=root.Cast<Transform>().First(t=>t.name.StartsWith("PANTRY"));office=root.Cast<Transform>().First(t=>t.name.StartsWith("OFFICE"));city=root.Cast<Transform>().First(t=>t.name.StartsWith("NEIGHBORHOOD"));
            carry=Object.FindFirstObjectByType<KitchenCarry>();font=carry.hud.modeText.font;
            foreach(var t in office.Cast<Transform>().Where(t=>t.name.StartsWith("Int_FFK_01_Wall_Double_01")).ToArray())
            {var b=Bounds(t.gameObject);Wall(b.center,b.size);Object.DestroyImmediate(t.gameObject);}
            foreach(var t in office.Cast<Transform>().Where(t=>t.name.StartsWith("Int_FFK_01_Wall_01")&&Bounds(t.gameObject).size.z>3).ToArray())
            {var b=Bounds(t.gameObject);Wall(b.center,b.size);Object.DestroyImmediate(t.gameObject);}
            foreach(var t in city.Cast<Transform>().Where(t=>t.name.StartsWith("Env_Road_Straight_01")))t.rotation=Quaternion.Euler(0,Mathf.Abs(t.position.z+8.75f)<1||Mathf.Abs(t.position.z-41.25f)<1?0:90,0);
            foreach(var f in Object.FindObjectsByType<KitchenFridge>(FindObjectsSortMode.None))
            {
                if(f.GetComponentsInChildren<StockSlot>().Length>=12)continue;
                foreach(var slot in f.GetComponentsInChildren<StockSlot>())
                {
                    var p=slot.transform.localPosition;int row=Mathf.RoundToInt((p.y-.35f)/.56f);int col=Mathf.RoundToInt(p.x/.47f)+1;
                    p.y=new[]{.477f,.833f,1.54f}[Mathf.Clamp(row,0,2)];p.x=new[]{-.52f,-.16f,.4f}[Mathf.Clamp(col,0,2)];slot.transform.localPosition=p;
                    slot.GetComponent<BoxCollider>().size=new Vector3(.32f,.25f,.32f);
                }
                for(int col=0;col<3;col++)Slot(f.transform,f.transform.TransformPoint(new Vector3(new[]{-.52f,-.16f,.4f}[col],1.175f,.05f)),f.name.Contains("ĐÔNG")?SlotStorage.Freezer:SlotStorage.Refrigerator,f,90);
            }
            // Move ready meals into the second refrigerator, leaving their dry-shelf positions free.
            var readyFridge=Object.FindObjectsByType<KitchenFridge>(FindObjectsSortMode.None).First(f=>f.name.Contains("RAU"));
            foreach(var item in Object.FindObjectsByType<StockItem>(FindObjectsSortMode.None).Where(i=>i.displayName=="Burger mẫu"||i.displayName=="Miếng pizza"))
            {
                if(item.GetComponentInParent<StockSlot>().storage==SlotStorage.Refrigerator)continue;
                var from=item.GetComponentInParent<StockSlot>();var to=readyFridge.GetComponentsInChildren<StockSlot>().First(s=>!s.item);
                from.item=null;item.storage=FoodStorage.Chilled;to.Put(item);
            }
            foreach(var item in Object.FindObjectsByType<StockItem>(FindObjectsSortMode.None))if(item.storage!=FoodStorage.Utensil)item.transform.localScale=Vector3.one*.86f;
            foreach(var text in pantry.GetComponentsInChildren<TextMeshPro>())if(text.text.StartsWith("TỦ")){text.transform.rotation=Quaternion.Euler(0,-90,0);text.fontSize=5;}
            // Cover the back faces of the office ceiling with matching native floor panels as its roof.
            if(!office.Cast<Transform>().Any(t=>t.name=="Office Roof"))foreach(var t in office.Cast<Transform>().Where(t=>t.name.StartsWith("Int_FFK_01_Ceiling" )).ToArray())
            {var b=Bounds(t.gameObject);var roof=Fit(Kit+"Int_FFK_01_Floor_01.prefab",office,new Vector3(b.center.x,4.13f,b.center.z),new Vector3(2.5f,.1f,2.5f));roof.name="Office Roof";roofs.AddRange(roof.GetComponentsInChildren<Renderer>());}
            var modes=Object.FindFirstObjectByType<CameraModeManager>();modes.hideInOverview=modes.hideInOverview.Concat(roofs).Distinct().ToArray();
            AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
        }
    }
}
