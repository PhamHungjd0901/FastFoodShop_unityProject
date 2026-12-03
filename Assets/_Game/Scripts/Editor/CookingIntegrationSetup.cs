using System;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using Object=UnityEngine.Object;

namespace FastFoodPrototype.Editor
{
    public static class CookingIntegrationSetup
    {
        public const string LibraryPath=CookingPreviewSetup.Folder+"/Generated/CookingMotions.asset";
        public static CookingTestClip[] Entries()
        {
            string[] sources={"Plating Food (serving)","Plating food (self serving)","Eat (hand bowl)","Eat (hand bowl) loop","drinking","grilling a meat","cook using pan","cook using wok","Cutting Vegetables","Cutting Vegetables (loop)","Washing Vegetables","Washing vegetables (loop)","pouring water","salt or sauces (seasoning)","black pepper (seasoning)","stiring (coffe or juice)","stiring (loop)","blend the fruit using blender"};
            string[] names={"Plate_Serving","Plate_Self","Eat_Bowl","Eat_Bowl_Loop","Drink","Grill_Meat","Cook_Pan","Cook_Wok","Cut_Vegetables","Cut_Vegetables_Loop","Wash_Vegetables","Wash_Vegetables_Loop","Pour_Water","Season_Sauce","Season_Pepper","Stir_Drink","Stir_Drink_Loop","Blend_Fruit"};
            string[] labels={"Bày món phục vụ","Tự lấy / bày món","Ăn bằng bát và thìa","Ăn liên tục (loop)","Uống nước","Nướng và lật thịt","Nấu bằng chảo","Xào bằng chảo wok","Thái rau","Thái rau (loop)","Rửa rau","Rửa rau (loop)","Rót nước","Nêm sốt / muối","Rắc tiêu","Khuấy đồ uống","Khuấy (loop)","Xay trái cây"};
            return Enumerable.Range(0,sources.Length).Select(i=>new CookingTestClip{action=(CookingTestAction)i,label=labels[i],clip=CookingPreviewSetup.CopyClip(sources[i],names[i])}).ToArray();
        }
        static Transform Group(string name,Transform parent){var go=new GameObject(name);go.transform.SetParent(parent,false);return go.transform;}
        static Transform Shape(string name,Transform parent,PrimitiveType type,Vector3 p,Vector3 scale,Material m)=>CookingPreviewSetup.Primitive(name,parent,type,p,scale,m);
        public static void BuildTools(CookingPropContact props,Transform root)
        {
            var tools=Group("Kitchen tools",root).gameObject.AddComponent<CookingActionTools>();tools.contact=props;props.tools=tools;
            var metal=CookingPreviewSetup.Material("Cookware",new Color(.17f,.19f,.20f),.7f);var steel=CookingPreviewSetup.Material("Cutlery",new Color(.58f,.62f,.65f),.8f);
            var wood=CookingPreviewSetup.Material("Board",new Color(.62f,.39f,.20f));var red=CookingPreviewSetup.Material("Vegetables",new Color(.72f,.14f,.07f));
            var green=CookingPreviewSetup.Material("Herbs",new Color(.18f,.46f,.10f));var white=CookingPreviewSetup.Material("Ceramic",new Color(.9f,.91f,.88f));var blue=CookingPreviewSetup.Material("Water",new Color(.15f,.55f,.72f));
            tools.pan=Group("Pan",tools.transform);Shape("Pan base",tools.pan,PrimitiveType.Cylinder,new Vector3(0,.02f,0),new Vector3(.28f,.018f,.28f),metal);Shape("Pan handle",tools.pan,PrimitiveType.Cube,new Vector3(-.21f,.025f,0),new Vector3(.19f,.028f,.035f),metal);
            tools.wok=Group("Wok",tools.transform);Shape("Wok bowl",tools.wok,PrimitiveType.Sphere,new Vector3(0,.03f,0),new Vector3(.32f,.09f,.32f),metal);Shape("Wok handle",tools.wok,PrimitiveType.Cube,new Vector3(-.23f,.035f,0),new Vector3(.18f,.03f,.035f),wood);
            tools.knife=Group("Knife",tools.transform);Shape("Knife grip",tools.knife,PrimitiveType.Cube,new Vector3(0,0,-.035f),new Vector3(.024f,.025f,.1f),wood);Shape("Knife blade",tools.knife,PrimitiveType.Cube,new Vector3(0,-.008f,.065f),new Vector3(.005f,.048f,.12f),steel);
            tools.board=Group("Chopping board",tools.transform);Shape("Board",tools.board,PrimitiveType.Cube,Vector3.zero,new Vector3(.34f,.025f,.24f),wood);
            tools.vegetables=Group("Food being prepared",tools.transform);for(int i=0;i<4;i++)Shape("Vegetable piece",tools.vegetables,PrimitiveType.Sphere,new Vector3((i%2-.5f)*.045f,.015f,(i/2-.5f)*.045f),new Vector3(.04f,.03f,.035f),i%2==0?red:green);
            tools.meat=Group("Meat on grill",tools.transform);Shape("Patty",tools.meat,PrimitiveType.Cylinder,Vector3.zero,new Vector3(.14f,.012f,.14f),CookingPreviewSetup.Material("Grilled meat",new Color(.27f,.1f,.045f)));
            tools.fries=Group("Potatoes in fryer",tools.transform);var potato=CookingPreviewSetup.Material("Potatoes",new Color(.94f,.65f,.18f));for(int i=0;i<12;i++)Shape("Potato strip",tools.fries,PrimitiveType.Cube,new Vector3((i%4-1.5f)*.035f,(i%3)*.008f,(i/4-1)*.04f),new Vector3(.012f,.012f,.085f),potato);
            tools.spatula=Group("Spatula",tools.transform);Shape("Spatula grip",tools.spatula,PrimitiveType.Cube,new Vector3(0,0,.025f),new Vector3(.016f,.012f,.15f),wood);Shape("Spatula blade",tools.spatula,PrimitiveType.Cube,new Vector3(0,-.012f,.145f),new Vector3(.065f,.006f,.09f),steel);
            tools.shaker=Group("Seasoning shaker",tools.transform);Shape("Shaker",tools.shaker,PrimitiveType.Cylinder,new Vector3(0,.045f,0),new Vector3(.045f,.045f,.045f),white);Shape("Shaker lid",tools.shaker,PrimitiveType.Cylinder,new Vector3(0,.093f,0),new Vector3(.048f,.008f,.048f),metal);
            tools.bottle=Group("Pouring bottle",tools.transform);Shape("Bottle",tools.bottle,PrimitiveType.Cylinder,new Vector3(0,.07f,0),new Vector3(.065f,.07f,.065f),blue);Shape("Bottle neck",tools.bottle,PrimitiveType.Cylinder,new Vector3(0,.164f,0),new Vector3(.025f,.026f,.025f),white);
            tools.mixingCup=Group("Mixing cup",tools.transform);Shape("Cup",tools.mixingCup,PrimitiveType.Cylinder,new Vector3(0,.055f,0),new Vector3(.09f,.055f,.09f),white);Shape("Drink surface",tools.mixingCup,PrimitiveType.Cylinder,new Vector3(0,.112f,0),new Vector3(.075f,.001f,.075f),blue);
            tools.blender=Group("Blender",tools.transform);Shape("Motor",tools.blender,PrimitiveType.Cube,new Vector3(0,.05f,0),new Vector3(.15f,.1f,.15f),metal);Shape("Blender jug",tools.blender,PrimitiveType.Cylinder,new Vector3(0,.2f,0),new Vector3(.13f,.1f,.13f),blue);Shape("Lid",tools.blender,PrimitiveType.Cylinder,new Vector3(0,.31f,0),new Vector3(.15f,.012f,.15f),metal);
            tools.washTub=Group("Wash basin",tools.transform);Shape("Basin",tools.washTub,PrimitiveType.Cube,new Vector3(0,.04f,0),new Vector3(.35f,.08f,.25f),steel);Shape("Water",tools.washTub,PrimitiveType.Cube,new Vector3(0,.083f,0),new Vector3(.31f,.004f,.21f),blue);
            tools.all=new[]{tools.pan,tools.wok,tools.knife,tools.board,tools.vegetables,tools.meat,tools.fries,tools.spatula,tools.shaker,tools.bottle,tools.mixingCup,tools.blender,tools.washTub};
            tools.liquid=Group("Pour stream",tools.transform).gameObject.AddComponent<LineRenderer>();tools.liquid.positionCount=2;tools.liquid.startWidth=.007f;tools.liquid.endWidth=.006f;tools.liquid.sharedMaterial=blue;tools.liquid.enabled=false;
        }
        public static void BuildLibraryAndProps(GameObject root,CookingActionPreview preview)
        {
            var library=AssetDatabase.LoadAssetAtPath<CookingMotionLibrary>(LibraryPath);
            if(!library){library=ScriptableObject.CreateInstance<CookingMotionLibrary>();AssetDatabase.CreateAsset(library,LibraryPath);}
            library.entries=preview.clips;
            library.customerBurger=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Styloo/3D Food Asset Pack/Prefabs/burgerall.prefab");
            library.customerFries=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Stage34/Prefabs/FriesMeal.prefab");
            library.motions=preview.clips.Select(entry=>
            {
                var motion=new CookingMuscleMotion{action=entry.action,clip=entry.clip,muscles=new AnimationCurve[HumanTrait.MuscleCount]};
                var bindings=AnimationUtility.GetCurveBindings(entry.clip);
                for(int i=0;i<motion.muscles.Length;i++)
                {
                    string key=HumanTrait.MuscleName[i];
                    var binding=bindings.FirstOrDefault(b=>b.type==typeof(Animator)&&b.propertyName==key);
                    if(!string.IsNullOrEmpty(binding.propertyName))motion.muscles[i]=AnimationUtility.GetEditorCurve(entry.clip,binding);
                }
                return motion;
            }).ToArray();
            var clone=Object.Instantiate(root);clone.name="Cooking_HandProps";
            var p=clone.GetComponent<CookingPropContact>();var oldActor=p.actor.gameObject;var camera=clone.GetComponentInChildren<Camera>(true).gameObject;
            p.actor=null;p.preview=null;p.npc=null;p.mouth=null;
            Object.DestroyImmediate(clone.GetComponent<CookingActionPreview>());Object.DestroyImmediate(oldActor);Object.DestroyImmediate(camera);
            foreach(var holder in new[]{p.counter,p.chair,p.receivingPlate})foreach(Transform child in holder.Cast<Transform>().ToArray())Object.DestroyImmediate(child.gameObject);
            p.servedFood=null;p.chairLegs=new Transform[0];clone.SetActive(false);
            string path=CookingPreviewSetup.Folder+"/Generated/Cooking_HandProps.prefab";PrefabUtility.SaveAsPrefabAsset(clone,path);Object.DestroyImmediate(clone);
            library.handProps=AssetDatabase.LoadAssetAtPath<GameObject>(path);EditorUtility.SetDirty(library);
        }

        static void ConfigureActor(GameObject root,CookingMotionLibrary library)
        {
            var employee=root.GetComponent<EmployeeAnimationDriver>();
            var actor=employee?employee.animator:root.GetComponentsInChildren<Animator>(true).FirstOrDefault(a=>a.avatar&&a.avatar.isHuman);
            if(!actor)throw new InvalidOperationException("No humanoid animator on "+root.name);
            var drivers=root.GetComponents<CookingNpcAnimation>();
            var animation=drivers.OrderBy(c=>PrefabUtility.IsAddedComponentOverride(c)?1:0).FirstOrDefault();
            foreach(var duplicate in drivers.Where(c=>c!=animation))Undo.DestroyObjectImmediate(duplicate);
            if(!animation)animation=Undo.AddComponent<CookingNpcAnimation>(root);
            Undo.RecordObject(animation,"Attach cooking animations");animation.animator=actor;animation.library=library;animation.worker=root.GetComponent<EmployeeWorker>();EditorUtility.SetDirty(animation);
        }

        [MenuItem("Fast Food Prototype/Cooking/Install District 1 Cooking Animations")]
        public static void InstallDistrict()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Stop Play first");
            var scene=EditorSceneManager.GetActiveScene();
            if(scene.path!="Assets/_Game/Scenes/Restaurant_District1.unity")
            {if(scene.isDirty&&!string.IsNullOrEmpty(scene.path))EditorSceneManager.SaveScene(scene);scene=EditorSceneManager.OpenScene("Assets/_Game/Scenes/Restaurant_District1.unity");}
            var library=AssetDatabase.LoadAssetAtPath<CookingMotionLibrary>(LibraryPath);
            if(!library||!library.handProps)throw new InvalidOperationException("Build Cooking Preview first");
            var tasks=Object.FindFirstObjectByType<RestaurantTasks>();
            string path=AssetDatabase.GetAssetPath(tasks.employeePrefab);var prefab=PrefabUtility.LoadPrefabContents(path);
            try{ConfigureActor(prefab,library);PrefabUtility.SaveAsPrefabAsset(prefab,path);}finally{PrefabUtility.UnloadPrefabContents(prefab);}
            foreach(var lane in Object.FindObjectsByType<CookingLane>(FindObjectsSortMode.None))
            {
                Undo.RecordObject(lane,"Fit cooking work positions");lane.fittedCookingContacts=true;
                if(lane.grillSite&&lane.assemblySite){EditorUtility.SetDirty(lane);continue;}
                var flow=lane.workflow;
                float desiredZ=lane.workSurface.position.z+(lane.compact?0:-.45f);
                var items=new[]{flow.grillPatty,flow.pickupPatty,flow.assemblyTray,flow.assemblyTrayPatty,flow.bottomBun,flow.lettuce,flow.assembledPatty,flow.sauce,flow.topBun};
                foreach(var item in items.Where(g=>g).Distinct())
                {Undo.RecordObject(item.transform,"Fit food on worktop");var p=item.transform.position;p.z=desiredZ;if(item==flow.grillPatty&&lane.compact)p.y=1.57f;item.transform.position=p;}
                // Keep the selectable trays under the food after fitting NPC contacts.
                foreach(var station in Object.FindObjectsByType<BurgerStation>(FindObjectsSortMode.None).Where(s=>s.workflow==flow&&
                    (s.action==BurgerAction.Grill||s.action==BurgerAction.PickupTray||s.action==BurgerAction.Workbench||s.action==BurgerAction.Patty)))
                {
                    var children=items.Where(g=>g&&g.transform!=station.transform&&g.transform.IsChildOf(station.transform)).Distinct().ToArray();
                    var positions=children.Select(g=>g.transform.position).ToArray();
                    Undo.RecordObject(station.transform,"Fit player interaction tray");
                    var p=station.transform.position;p.z=desiredZ;station.transform.position=p;
                    for(int i=0;i<children.Length;i++){Undo.RecordObject(children[i].transform,"Keep fitted food position");children[i].transform.position=positions[i];}
                }
                EditorUtility.SetDirty(lane);
            }
            foreach(var station in Object.FindObjectsByType<SideDishStation>(FindObjectsSortMode.None))
            {
                Undo.RecordObject(station,"Fit side dish work position");station.approachOffset.z=station.kind==MealKind.Fries?-.65f:-.75f;
                if(station.workSite){EditorUtility.SetDirty(station);continue;}
                if(station.kind==MealKind.Drink){station.approachOffset.x=-.6f;station.stationName="Pha nước uống";}
                if(station.kind==MealKind.Fries)station.cookingBaskets=station.GetComponentsInChildren<Transform>(true).Where(t=>t.name=="Prop_Frier_p02"||t.name=="Prop_Frier_p03").OrderBy(t=>t.position.x).ToArray();
                EditorUtility.SetDirty(station);
                if(station.cookingVisual)
                {Undo.RecordObject(station.cookingVisual.transform,"Fit side dish contact");var p=station.cookingVisual.transform.position;p.z=station.transform.position.z-.25f;p.y=station.kind==MealKind.Fries?1.12f:1.29f;if(station.kind==MealKind.Drink)p.x=station.transform.position.x-.6f;station.cookingVisual.transform.position=p;}
                if(station.readyVisual){Undo.RecordObject(station.readyVisual.transform,"Fit prepared food");var p=station.readyVisual.transform.position;p.y=station.kind==MealKind.Fries?1.2f:1.29f;if(station.kind==MealKind.Drink){p.x=station.transform.position.x-.6f;p.z=station.transform.position.z-.25f;}station.readyVisual.transform.position=p;}
            }
            foreach(var staff in tasks.staff.Take(3))
            {
                Undo.RecordObject(staff,"Assign cooking staff");
                string name=staff.id=="nam"?"Nam":staff.id=="lan"?"Lan":"Phong";
                staff.fixedDisplayName=staff.displayName=name;staff.worker.displayName=name;staff.gameObject.name=name+" / Restaurant staff";
                staff.openingRole=name=="Nam"?StaffRole.Order:StaffRole.Kitchen;
                if(staff.role==StaffRole.None)staff.role=staff.openingRole;
                ConfigureActor(staff.gameObject,library);EditorUtility.SetDirty(staff);EditorUtility.SetDirty(staff.worker);
            }
            var bootstrap=tasks.GetComponent<RestaurantCookingBootstrap>();if(!bootstrap)bootstrap=Undo.AddComponent<RestaurantCookingBootstrap>(tasks.gameObject);bootstrap.tasks=tasks;EditorUtility.SetDirty(bootstrap);
            var customers=tasks.day.customers;Undo.RecordObject(customers,"Enable dining animation");customers.cookingMotions=library;customers.diningSeconds=11;customers.patienceRange=new Vector2(150,240);EditorUtility.SetDirty(customers);
            AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
            Debug.Log("Cooking installed for Nam, Lan, Phong and dining customers in District1.");
        }
    }
}
