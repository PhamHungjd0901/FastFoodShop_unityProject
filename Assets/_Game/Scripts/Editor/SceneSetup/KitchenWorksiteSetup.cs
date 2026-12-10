using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace FastFoodPrototype.Editor
{
    public static class KitchenWorksiteSetup
    {
        static Bounds Bounds(Transform t)
        {
            var rr = t.GetComponentsInChildren<Renderer>(true).Where(r => !r.GetComponent<TMPro.TMP_Text>() &&
                !r.GetComponentInParent<KitchenWorkPoint>() && !r.GetComponentInParent<StockSlot>() &&
                !r.GetComponentsInParent<Transform>().Any(p => p != t && p.IsChildOf(t) &&
                    (p.name.StartsWith("Prop_CuttingPlate") || p.name == "Prop_MiniStove"))).ToArray();
            var b = rr[0].bounds;
            foreach (var r in rr.Skip(1)) b.Encapsulate(r.bounds);
            return b;
        }
        static void Parent(Transform child, Transform parent)
        {
            if (child.parent != parent) Undo.SetTransformParent(child, parent, "Bind fixture contents");
        }
        static KitchenWorkPoint Site(string name, Transform fixture, Vector3 contact, Vector3 stand, Vector3 inward)
        {
            var old = fixture.Find(name);
            var go = old ? old.gameObject : new GameObject(name);
            if (!old) Undo.RegisterCreatedObjectUndo(go, "Create fixture work point");
            Parent(go.transform, fixture);
            Undo.RecordObject(go.transform, "Fit work point");
            go.transform.SetPositionAndRotation(contact, Quaternion.LookRotation(inward, Vector3.up));
            var site = go.GetComponent<KitchenWorkPoint>();
            if (!site) site = Undo.AddComponent<KitchenWorkPoint>(go);
            Undo.RecordObject(site, "Fit NPC standing position");
            site.SetStandPosition(stand);
            EditorUtility.SetDirty(site);
            return site;
        }
        static Vector3 FrontPoint(Transform table, float side, float inset, float height)
        {
            var b = Bounds(table);
            var forward = Vector3.ProjectOnPlane(table.forward, Vector3.up).normalized;
            float depth = Mathf.Abs(forward.x) * b.extents.x + Mathf.Abs(forward.z) * b.extents.z;
            var p = b.center - forward * (depth - inset) + table.right * side;
            p.y = b.max.y + height;
            return p;
        }
        static Vector3 Stand(Transform table, Vector3 contact)
        {
            var p = FrontPoint(table, Vector3.Dot(contact - Bounds(table).center, table.right), -.35f, 0);
            p.y = .15f;
            return p;
        }
        static void MoveItems(GameObject[] items, Transform parent, Vector3 from, Vector3 to)
        {
            var all = items.Where(g => g).Select(g => g.transform).Distinct().ToArray();
            var roots = all.Where(t => !all.Any(other => other != t && t.IsChildOf(other))).ToArray();
            foreach (var t in roots)
            {
                Parent(t, parent);
                Undo.RecordObject(t, "Move recipe visuals to real worktop");
                t.position += to - from;
            }
        }
        static void Recenter(MovableEquipment unit, Transform model)
        {
            var b = Bounds(model);
            var children = unit.transform.Cast<Transform>().ToArray();
            var positions = children.Select(t => t.position).ToArray();
            Undo.RecordObject(unit.transform, "Align movable equipment pivot");
            foreach (var t in children) Undo.RecordObject(t, "Keep model placement");
            unit.transform.position = new Vector3(b.center.x, b.min.y, b.center.z);
            for (int i = 0; i < children.Length; i++) children[i].position = positions[i];
            Undo.RecordObject(unit, "Refresh equipment footprint");
            unit.localCenter = unit.transform.InverseTransformPoint(b.center);
            unit.size = b.size;
            EditorUtility.SetDirty(unit);
        }

        [MenuItem("Fast Food Prototype/Cooking/Bind Moved Kitchen Workstations")]
        public static void Bind()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Stop Play first");
            var tasks = Object.FindFirstObjectByType<RestaurantTasks>();
            var units = Object.FindObjectsByType<MovableEquipment>(FindObjectsSortMode.None);
            var assemblyUnit = units.Single(u => u.displayName == "Bàn lắp burger");
            var grillUnit = units.Single(u => u.displayName == "Bàn nướng burger và khay");
            var assemblyTable = assemblyUnit.transform.Cast<Transform>().First(t => t.name.StartsWith("FFK_TableFreestanding"));
            var grillTable = grillUnit.transform.Cast<Transform>().First(t => t.name.StartsWith("FFK_TableFreestanding"));
            var all = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            var boards = all.Where(t => t.name.StartsWith("Prop_CuttingPlate") && t.GetComponent<Renderer>()).OrderBy(t => t.position.x).ToArray();
            var prepTable = all.Where(t => t.name == "Prop_KitchenTable_01" && t.GetComponent<Renderer>())
                .OrderBy(t => Vector3.SqrMagnitude(Vector3.ProjectOnPlane(Bounds(t).center - boards[0].position, Vector3.up))).First();
            var prepBounds = Bounds(prepTable);
            for (int i = 0; i < boards.Length; i++)
            {
                Parent(boards[i], prepTable);
                Undo.RecordObject(boards[i], "Place chopping boards on moved preparation table");
                float side = Mathf.Lerp(-.62f, .62f, boards.Length > 1 ? (float)i / (boards.Length - 1) : .5f);
                var at = FrontPoint(prepTable, side, .2f, .008f);
                var b = Bounds(boards[i]);
                boards[i].position += at - new Vector3(b.center.x, b.min.y, b.center.z);
                foreach (var box in boards[i].GetComponents<BoxCollider>())
                {
                    Undo.RecordObject(box, "Fit chopping board selection bounds");
                    var bb = Bounds(boards[i]); var scale = boards[i].lossyScale;
                    box.center = boards[i].InverseTransformPoint(bb.center);
                    box.size = new Vector3(bb.size.x / Mathf.Abs(scale.x), .04f / Mathf.Abs(scale.y), bb.size.z / Mathf.Abs(scale.z));
                }
            }
            var slots = prepTable.GetComponentInParent<MovableEquipment>().GetComponentsInChildren<StockSlot>(true)
                .Where(s => s.storage == SlotStorage.Worktop).OrderBy(s => s.transform.position.x).ToArray();
            for (int i = 0; i < slots.Length; i++)
            {
                Parent(slots[i].transform, prepTable);
                Undo.RecordObject(slots[i].transform, "Bind tabletop stock slots");
                var p = prepBounds.center + prepTable.right * ((i - (slots.Length - 1) * .5f) * .55f);
                p.y = prepBounds.max.y;
                slots[i].transform.position = p;
                slots[i].transform.rotation = prepTable.rotation;
            }
            foreach (var lane in tasks.lanes)
            {
                Undo.RecordObject(lane, "Bind cooking lane to real fixtures");
                var f = lane.workflow;
                var oldAssembly = new Vector3(f.bottomBun.transform.position.x, lane.workSurface.position.y, f.bottomBun.transform.position.z);
                var oldGrill = f.grillPatty.transform.position;
                if (!lane.assemblySite)
                {
                    float side = lane.index == 0 ? -.15f : lane.index == 1 ? -.65f : .65f;
                    var at = FrontPoint(assemblyTable, side, .24f, 0);
                    lane.assemblySite = Site("Assembly contact lane " + lane.index, assemblyTable, at, Stand(assemblyTable, at), assemblyTable.forward);
                    var stations = Object.FindObjectsByType<BurgerStation>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                        .Where(s => s.workflow == f && (s.action == BurgerAction.Workbench || s.action == BurgerAction.Patty)).Select(s => s.gameObject);
                    MoveItems(new[] { f.assemblyTray, f.assemblyTrayPatty, f.bottomBun, f.lettuce, f.assembledPatty, f.sauce, f.topBun }.Concat(stations).ToArray(), lane.assemblySite.transform, oldAssembly, at);
                }
                else
                {
                    Undo.RecordObject(lane.assemblySite, "Refresh standing clearance");
                    lane.assemblySite.SetStandPosition(Stand(assemblyTable, lane.assemblySite.transform.position));
                    EditorUtility.SetDirty(lane.assemblySite);
                }
                // Explicit grill contacts now belong to the real oven, not the old counter or mini stoves.
                if (lane.compact&&!f.requireCarriedMeat)
                {
                    bool alreadyBound = lane.grillSite;
                    var stove = alreadyBound ? lane.grillSite.transform.parent : lane.GetComponentsInChildren<Transform>(true).First(t => t.name == "Prop_MiniStove");
                    Parent(stove, grillTable);
                    // The burner must fit on the reachable front edge of the worktop.
                    var b = Bounds(stove); var table = Bounds(grillTable);
                    var direction = Vector3.ProjectOnPlane(grillTable.forward, Vector3.up).normalized;
                    float halfDepth = Mathf.Abs(direction.x) * b.extents.x + Mathf.Abs(direction.z) * b.extents.z;
                    var edge = FrontPoint(grillTable, Vector3.Dot(b.center - table.center, grillTable.right), halfDepth + .015f, 0);
                    Undo.RecordObject(stove, "Fit burner within reachable worktop edge");
                    stove.position += new Vector3(edge.x - b.center.x, table.max.y + .005f - b.min.y, edge.z - b.center.z);
                    b = Bounds(stove);
                    var at = new Vector3(b.center.x, b.max.y + .025f, b.center.z);
                    lane.grillSite = Site("Grill contact lane " + lane.index, stove, at, Stand(grillTable, at), grillTable.forward);
                    if (!alreadyBound) MoveItems(new[] { f.grillPatty }, lane.grillSite.transform, oldGrill, at);
                }
                else if (!lane.grillSite)
                {
                    var side = Vector3.Dot(oldGrill - Bounds(grillTable).center, grillTable.right);
                    var at = FrontPoint(grillTable, side, .25f, .06f);
                    lane.grillSite = Site("Grill contact lane 0", grillTable, at, Stand(grillTable, at), grillTable.forward);
                    var grillStation = Object.FindObjectsByType<BurgerStation>(FindObjectsInactive.Include, FindObjectsSortMode.None).FirstOrDefault(s => s.workflow == f && s.action == BurgerAction.Grill);
                    MoveItems(new[] { grillStation ? grillStation.gameObject : f.grillPatty }, lane.grillSite.transform, oldGrill, lane.grillSite.transform.position);
                }
                if (!lane.pickupSite)
                {
                    var side = Mathf.Clamp(Vector3.Dot(f.pickupPatty.transform.position - Bounds(grillTable).center, grillTable.right), -.6f, .65f);
                    var at = FrontPoint(grillTable, side, .25f, .06f);
                    lane.pickupSite = Site("Pickup contact lane " + lane.index, grillTable, at, Stand(grillTable, at), grillTable.forward);
                    var pickup = Object.FindObjectsByType<BurgerStation>(FindObjectsInactive.Include, FindObjectsSortMode.None).FirstOrDefault(s => s.workflow == f && s.action == BurgerAction.PickupTray);
                    MoveItems(new[] { pickup ? pickup.gameObject : f.pickupPatty }, lane.pickupSite.transform, f.pickupPatty.transform.position, at);
                }
                int boardIndex = lane.index == 1 ? 0 : lane.index == 2 ? boards.Length - 1 : boards.Length / 2;
                var board = boards[boardIndex]; var bounds = Bounds(board);
                var contact = new Vector3(bounds.center.x, bounds.max.y + .025f, bounds.center.z);
                lane.prepSite = Site("Preparation contact lane " + lane.index, board, contact, Stand(prepTable, contact), prepTable.forward);
                lane.workSurface = lane.assemblySite.transform;
                lane.fittedCookingContacts = true;
                EditorUtility.SetDirty(lane);
            }
            foreach (var station in Object.FindObjectsByType<SideDishStation>(FindObjectsSortMode.None))
            {
                Undo.RecordObject(station, "Bind side dish station to moved model");
                if(station.kind==MealKind.Drink&&station.name.StartsWith("FFK_DrinkMachine"))
                {EditorUtility.SetDirty(station);continue;}
                var fixture = station.GetComponentsInChildren<Transform>(true).First(t => t.name == (station.kind == MealKind.Fries ? "Prop_Frier" : "Prop_KitchenTable_01"));
                if (!station.workSite)
                {
                    var b = Bounds(fixture);
                    Vector3 contact, stand, inward;
                    if (station.kind == MealKind.Fries)
                    {
                        var control = fixture.Find("Prop_Frier_p04");
                        var front = Vector3.ProjectOnPlane(control.position - b.center, Vector3.up).normalized;
                        front = Mathf.Abs(front.x) > Mathf.Abs(front.z) ? new Vector3(Mathf.Sign(front.x), 0, 0) : new Vector3(0, 0, Mathf.Sign(front.z));
                        inward = -front;
                        contact = b.center + front * .30f; contact.y = b.max.y - .12f;
                        stand = b.center + front * (.3f + (Mathf.Abs(front.x) * b.extents.x + Mathf.Abs(front.z) * b.extents.z)); stand.y = .15f;
                        station.cookingBaskets = fixture.GetComponentsInChildren<Transform>(true).Where(t => t.name == "Prop_Frier_p02" || t.name == "Prop_Frier_p03").OrderBy(t => t.position.x).ToArray();
                    }
                    else
                    {
                        contact = FrontPoint(fixture, -.55f, .14f, .05f);
                        stand = Stand(fixture, contact); inward = fixture.forward;
                    }
                    station.workSite = Site("Side dish work contact", fixture, contact, stand, inward);
                    foreach (var visual in new[] { station.cookingVisual, station.readyVisual }.Where(g => g))
                    {
                        Parent(visual.transform, station.workSite.transform);
                        Undo.RecordObject(visual.transform, "Align side dish visuals");
                        visual.transform.SetPositionAndRotation(contact - Vector3.up * (station.kind == MealKind.Fries ? .17f : 0), Quaternion.LookRotation(inward));
                    }
                }
                if (station.kind == MealKind.Fries)
                {
                    var b = Bounds(fixture);var inward = station.workSite.transform.forward;
                    float depth = Mathf.Abs(inward.x) * b.extents.x + Mathf.Abs(inward.z) * b.extents.z;
                    var stand = b.center - inward * (depth + .3f);stand.y = .15f;
                    Undo.RecordObject(station.workSite, "Keep basket handles within arm reach");
                    station.workSite.SetStandPosition(stand);EditorUtility.SetDirty(station.workSite);
                }
                if (station.kind == MealKind.Drink)
                {
                    // This open prep table is served from the kitchen aisle on its north side.
                    var b = Bounds(fixture);var forward = fixture.forward;
                    float depth = Mathf.Abs(forward.x) * b.extents.x + Mathf.Abs(forward.z) * b.extents.z;
                    var contact = b.center + forward * (depth - .14f) - fixture.right * .55f;contact.y = b.max.y + .05f;
                    var stand = b.center + forward * (depth + .35f) - fixture.right * .55f;stand.y = .15f;
                    station.workSite = Site("Side dish work contact", fixture, contact, stand, -forward);
                    foreach (var visual in new[] { station.cookingVisual, station.readyVisual }.Where(g => g))
                    {
                        Undo.RecordObject(visual.transform, "Align drink to accessible work face");
                        visual.transform.SetPositionAndRotation(contact, Quaternion.LookRotation(-forward));
                    }
                }
                Recenter(station.GetComponent<MovableEquipment>(), fixture);
                EditorUtility.SetDirty(station);
            }
            Recenter(assemblyUnit, assemblyTable);
            Recenter(grillUnit, grillTable);
            Recenter(prepTable.GetComponentInParent<MovableEquipment>(), prepTable);
            Physics.SyncTransforms();
            EditorSceneManager.MarkSceneDirty(tasks.gameObject.scene);
            EditorSceneManager.SaveScene(tasks.gameObject.scene);
            Debug.Log("Kitchen contacts bound to actual moved tables, chopping boards, stoves and fryer; local standing points follow translation and rotation.");
        }
    }
}
