#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace FastFoodPrototype.Editor
{
    public static class KitchenStorageAndGrillSetup
    {
        public const string PotatoAsset = "Assets/Pandazole_Ultimate_Pack/Pandazole Kitchen Food/Prefabs/Food_Potato.prefab";
        static void Edit(Object value) { Undo.RecordObject(value, "Refit District 1 kitchen"); EditorUtility.SetDirty(value); }

        static Bounds MeshBounds(Transform root)
        {
            var renderers = root.GetComponentsInChildren<Renderer>(true).Where(r =>
            {
                var site = r.GetComponentInParent<KitchenWorkPoint>();
                return !r.GetComponent<TMPro.TMP_Text>() && (!site || !site.transform.IsChildOf(root));
            }).ToArray();
            var bounds = renderers[0].bounds;
            foreach (var renderer in renderers.Skip(1)) bounds.Encapsulate(renderer.bounds);
            return bounds;
        }

        static void Fit(GameObject visual, float width)
        {
            var bounds = MeshBounds(visual.transform);
            visual.transform.localScale *= width / Mathf.Max(bounds.size.x, bounds.size.y, bounds.size.z);
            bounds = MeshBounds(visual.transform);
            visual.transform.position += visual.transform.parent.position - new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);
        }

        static void Recenter(MovableEquipment equipment, Transform fixture)
        {
            var bounds = MeshBounds(fixture);
            var children = equipment.transform.Cast<Transform>().ToArray();
            var poses = children.Select(t => t.position).ToArray();
            Edit(equipment.transform);
            foreach (var child in children) Edit(child);
            equipment.transform.position = new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);
            for (int i = 0; i < children.Length; i++) children[i].position = poses[i];
            Edit(equipment);
            equipment.localCenter = equipment.transform.InverseTransformPoint(bounds.center);
            equipment.size = bounds.size;
        }

        static void ConfigurePotato(ShopDay day)
        {
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(PotatoAsset);
            if (!model) throw new InvalidOperationException("Missing real potato asset: " + PotatoAsset);
            var product = day.delivery.catalogue.products.First(p => p.ingredient && p.ingredient.ingredient == IngredientKind.Potato);
            string path = AssetDatabase.GetAssetPath(product.ingredient);
            var root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                var item = root.GetComponent<StockItem>();
                if (item.visual) Object.DestroyImmediate(item.visual);
                item.visual = (GameObject)PrefabUtility.InstantiatePrefab(model, root.transform);
                item.visual.transform.localPosition = Vector3.zero;
                item.visual.transform.localRotation = Quaternion.identity;
                Fit(item.visual, .22f);
                item.rawVisual = model;
                item.canFry = true;
                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }

        static void Fill(KitchenFridge fridge, ShopDay day, string title, IngredientKind[] allowed, StockItem[] originals)
        {
            Edit(fridge); fridge.stationName = title;
            var equipment = fridge.GetComponentInParent<MovableEquipment>();
            Edit(equipment); equipment.displayName = title;
            foreach (var label in equipment.GetComponentsInChildren<TMPro.TMP_Text>(true)) { Edit(label); label.text = title; }
            var slots = fridge.GetComponentsInChildren<StockSlot>(true).OrderBy(s => s.transform.position.y).ThenBy(s => s.transform.position.z).ToArray();
            for (int i = 0; i < slots.Length; i++)
            {
                var slot = slots[i];
                Edit(slot); slot.allowedIngredients = allowed; slot.maxUnits = 64; slot.dispenseOne = true; slot.fridge = fridge;
                // Leave space for deliveries and for vegetables at different preparation stages.
                int occupied = allowed.Length == 1 && allowed[0] == IngredientKind.Lettuce ? 6 : 8;
                if (i >= occupied) continue;
                var kind = allowed.Length == 1 ? allowed[0] : allowed[i % allowed.Length];
                var product = day.delivery.catalogue.products.First(p => p.ingredient && p.ingredient.ingredient == kind);
                var existing = originals.FirstOrDefault(s => s && s.ingredient == kind && !s.GetComponentInParent<StockSlot>());
                var stock = existing ? existing : Object.Instantiate(product.ingredient.gameObject).GetComponent<StockItem>();
                if (!existing) Undo.RegisterCreatedObjectUndo(stock.gameObject, "Stock dedicated fridge");
                Edit(stock); stock.units = product.ingredient.units; stock.processed = stock.washed = false; stock.visualState = 0;
                stock.name = product.title; stock.displayName = product.title;
                PersistIdentity.Ensure(stock.gameObject, "district-kitchen/stock/" + kind + "/" + i);
                var identity = stock.GetComponent<PersistIdentity>(); Edit(identity); identity.productId = product.id; identity.spawned = false;
                Undo.SetTransformParent(stock.transform, slot.anchor ? slot.anchor : slot.transform, "Place dedicated fridge stock");
                slot.Put(stock);
                if (stock.visual) { Edit(stock.visual.transform); Fit(stock.visual, .23f); }
                if (kind == IngredientKind.Beef)
                {
                    var pile = slot.GetComponent<StockStackDisplay>();
                    if (!pile) pile = Undo.AddComponent<StockStackDisplay>(slot.gameObject);
                    Edit(pile); pile.slot = slot;
                }
            }
        }

        static void MoveSite(KitchenWorkPoint site, Transform fixture, Vector3 contact, Vector3 stand)
        {
            Undo.SetTransformParent(site.transform, fixture, "Bind work contact to actual oven");
            Edit(site.transform); site.transform.SetPositionAndRotation(contact, Quaternion.identity);
            Edit(site); site.SetStandPosition(stand);
        }

        static void MoveVisual(GameObject visual, KitchenWorkPoint site, Vector3 offset)
        {
            if (!visual || visual.transform.IsChildOf(site.transform)) return;
            Undo.SetTransformParent(visual.transform, site.transform, "Move cooking visual with the actual oven");
            Edit(visual.transform); visual.transform.position += offset;
        }

        [MenuItem("Fast Food Prototype/Cooking/Move Meat Trays To Prep Table")]
        public static void MoveTraysToPrepTable()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Stop Play before moving the tray table.");
            var scene = EditorSceneManager.GetActiveScene();
            if (scene.name != "Restaurant_District1") throw new InvalidOperationException("Open District 1 first.");
            var day = Object.FindFirstObjectByType<ShopDay>();
            var table = Object.FindObjectsByType<Transform>(FindObjectsSortMode.None)
                .Where(t => t.name == "Prop_KitchenTable_01" && !t.GetComponentsInChildren<KitchenAppliance>(true).Any())
                .OrderBy(t => Vector3.Distance(t.position, new Vector3(-10.85f, .16f, 18.52f))).First();
            var bounds = MeshBounds(table);
            var mainLane = day.tasks.lanes.First(l => l.workflow == day.burger);
            var template = mainLane.workflow.pickupTray ? mainLane.workflow.pickupTray.transform :
                mainLane.grillSite.GetComponentsInChildren<Transform>(true).Single(t => t.name == "Tray_01");
            foreach (var lane in day.tasks.lanes.OrderBy(l => l.index))
            {
                var flow = lane.workflow;
                var contact = new Vector3(bounds.center.x + (lane.index - 1) * .56f, bounds.max.y + .075f, bounds.center.z);
                var stand = new Vector3(contact.x, .15f, bounds.min.z - .55f);
                MoveSite(lane.pickupSite, table, contact, stand);
                var tray = flow.pickupTray ? flow.pickupTray.transform : lane.index == mainLane.index ? template : Object.Instantiate(template.gameObject).transform;
                if (!flow.pickupTray && lane != mainLane) Undo.RegisterCreatedObjectUndo(tray.gameObject, "Create table tray");
                Undo.SetTransformParent(tray, lane.pickupSite.transform, "Move tray to empty prep table");
                Edit(tray);
                tray.SetPositionAndRotation(contact, Quaternion.identity);
                tray.localScale = Vector3.one * .85f;
                var trayBounds = MeshBounds(tray);
                tray.localScale *= .5f / Mathf.Max(trayBounds.size.x, trayBounds.size.z);
                trayBounds = MeshBounds(tray);
                tray.position += new Vector3(contact.x - trayBounds.center.x, bounds.max.y + .005f - trayBounds.min.y, contact.z - trayBounds.center.z);
                Edit(flow);
                flow.pickupTray = tray.gameObject;
                tray.gameObject.SetActive(flow.Step <= BurgerStep.TrayAtGrill);
                // The table, carried and assembly representations show one complete tray at a time.
                EditorUtility.SetDirty(flow);
            }
            Edit(day.saves);
            day.saves.sceneLayoutRevision++;
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("Meat pickup trays are attached to the empty prep table.");
        }

        [MenuItem("Fast Food Prototype/Cooking/Refit Dedicated Fridges and Actual Grill")]
        public static void Apply()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Stop Play Mode before refitting the kitchen.");
            var scene = EditorSceneManager.GetActiveScene();
            if (scene.name != "Restaurant_District1") throw new InvalidOperationException("Open District 1 first.");
            var day = Object.FindFirstObjectByType<ShopDay>();
            var oven = Object.FindObjectsByType<KitchenAppliance>(FindObjectsSortMode.None).SingleOrDefault(a => a.process == KitchenProcess.Heat && a.name == "Prop_Griller");
            if (!oven && day && day.burger.requireCarriedMeat)
            {
                MoveTraysToPrepTable();
                return;
            }
            if (!oven || !day) throw new InvalidOperationException("The original District 1 kitchen could not be found.");
            var fridges = Object.FindObjectsByType<KitchenFridge>(FindObjectsSortMode.None).OrderByDescending(f => f.transform.position.z).ToArray();
            if (fridges.Length != 3) throw new InvalidOperationException("Expected exactly three existing kitchen fridges.");
            string folder = Path.GetFullPath("../../output/KitchenRefit");
            Directory.CreateDirectory(folder);
            EditorSceneManager.SaveScene(scene, Path.Combine(folder, "Restaurant_District1_before_refit.unity"), true);
            ConfigurePotato(day);

            var originals = fridges.SelectMany(f => f.GetComponentsInChildren<StockSlot>()).Where(s => s.item).Select(s => s.item).ToArray();
            foreach (var slot in fridges.SelectMany(f => f.GetComponentsInChildren<StockSlot>())) { Edit(slot); slot.item = null; }
            foreach (var item in originals)
            {
                if (item.ingredient == IngredientKind.Beef || item.ingredient == IngredientKind.Lettuce)
                    Undo.SetTransformParent(item.transform, day.transform, "Keep existing ingredient identity");
                else Undo.DestroyObjectImmediate(item.gameObject);
            }
            Fill(fridges[0], day, "TỦ THỊT · XẾP CHỒNG", new[] { IngredientKind.Beef }, originals);
            Fill(fridges[1], day, "TỦ RAU", new[] { IngredientKind.Lettuce }, originals);
            Fill(fridges[2], day, "TỦ VỎ BÁNH / KHOAI", new[] { IngredientKind.Bun, IngredientKind.Potato }, originals);

            var fixture = oven.transform;
            var ovenEquipment = oven.GetComponentInParent<MovableEquipment>();
            var bounds = MeshBounds(fixture);
            Recenter(ovenEquipment, fixture);
            Undo.DestroyObjectImmediate(oven);
            var rootStation = fixture.GetComponent<BurgerStation>();
            if (!rootStation) rootStation = Undo.AddComponent<BurgerStation>(fixture.gameObject);
            Edit(rootStation); rootStation.workflow = day.burger; rootStation.action = BurgerAction.Grill; rootStation.stationName = "BẾP NƯỚNG THỊT";
            foreach (var lane in day.tasks.lanes.OrderBy(l => l.index))
            {
                var flow = lane.workflow;
                Edit(flow); flow.requireCarriedMeat = true; flow.rawSourceName = "TỦ THỊT";
                float x = bounds.center.x + (lane.index - 1) * .37f;
                var contact = new Vector3(x, bounds.max.y + .02f, bounds.center.z - .07f);
                var stand = new Vector3(bounds.center.x + (lane.index - 1) * .65f, .15f, bounds.min.z - .55f);
                Vector3 delta = contact - lane.grillSite.transform.position;
                MoveSite(lane.grillSite, fixture, contact, stand);
                MoveVisual(flow.grillPatty, lane.grillSite, delta);
                foreach (var station in Object.FindObjectsByType<BurgerStation>(FindObjectsInactive.Include, FindObjectsSortMode.None).Where(s => s.workflow == flow && s.action == BurgerAction.Grill && s != rootStation).ToArray())
                    MoveVisual(station.gameObject, lane.grillSite, delta);
                if (flow.grillLamp)
                {
                    Undo.SetTransformParent(flow.grillLamp.transform, fixture, "Move cooking indicator off the old counter");
                    Edit(flow.grillLamp.transform); flow.grillLamp.transform.position = new Vector3(x, bounds.center.y, bounds.min.z - .02f);
                }
                var pickup = contact + new Vector3(0, .025f, -.1f);
                var pickupDelta = pickup - lane.pickupSite.transform.position;
                MoveSite(lane.pickupSite, fixture, pickup, stand);
                MoveVisual(flow.pickupPatty, lane.pickupSite, pickupDelta);
                foreach (var station in Object.FindObjectsByType<BurgerStation>(FindObjectsInactive.Include, FindObjectsSortMode.None).Where(s => s.workflow == flow && s.action == BurgerAction.PickupTray).ToArray())
                    MoveVisual(station.gameObject, lane.pickupSite, pickupDelta);
                // Old grill trays had an additional world-space offset inside the station.
                // Moving the station preserves that offset unless the tray itself is aligned.
                foreach (var station in fixture.GetComponentsInChildren<BurgerStation>(true).Where(s => s.workflow == flow && s.action == BurgerAction.Grill))
                foreach (var tray in station.GetComponentsInChildren<Transform>(true).Where(t => t.name == "Tray_01"))
                {
                    Edit(tray);
                    var local = tray.localPosition;
                    tray.localPosition = new Vector3(0, local.y, 0);
                }
                Edit(lane); lane.fittedCookingContacts = true;
            }
            foreach (var station in Object.FindObjectsByType<BurgerStation>(FindObjectsInactive.Include, FindObjectsSortMode.None).Where(s => s.action == BurgerAction.RawPatty))
            { Edit(station.gameObject); station.gameObject.SetActive(false); }
            foreach (var stove in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None).Where(t => t.name == "Prop_MiniStove" && t.GetComponent<Renderer>()))
            { Edit(stove.gameObject); stove.gameObject.SetActive(false); }
            foreach (var fryer in Object.FindObjectsByType<SideDishStation>(FindObjectsSortMode.None).Where(s => s.kind == MealKind.Fries))
            { Edit(fryer); fryer.requireCarriedPotato = true; }
            Edit(day.saves); day.saves.sceneLayoutRevision++;
            day.saves.revisedSceneLayoutIds = day.saves.revisedSceneLayoutIds.Concat(new[] { PersistIdentity.Id(ovenEquipment) }).Distinct().ToArray();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            MoveTraysToPrepTable();
            Debug.Log("District 1 refitted: three dedicated fridges, real potato asset, physical ingredient loading and all three cooking lanes at the actual oven.");
        }
    }
}
#endif
