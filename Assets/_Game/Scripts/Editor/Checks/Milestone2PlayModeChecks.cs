using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using Object = UnityEngine.Object;

namespace FastFoodPrototype.Editor
{
    [InitializeOnLoad]
    public static class Milestone2PlayModeChecks
    {
        private const string Key = "FastFood.Milestone2.Checks";
        private static string Prefix => SessionState.GetString(Key + ".Prefix", "Milestone2");
        private static string Report => "PrototypePreview/" + Prefix + (SessionState.GetBool(Key + ".Single", false) ? "_VisualChecks.txt" : "_Checks.txt");
        private static readonly BurgerAction[] Actions = { BurgerAction.RawPatty, BurgerAction.Grill, BurgerAction.Grill, BurgerAction.Grill, BurgerAction.PickupTray, BurgerAction.Workbench, BurgerAction.Bun, BurgerAction.Lettuce, BurgerAction.Patty, BurgerAction.Sauce, BurgerAction.Workbench, BurgerAction.Workbench, BurgerAction.Order };
        private static readonly BurgerStep[] Expected = { BurgerStep.RawHeld, BurgerStep.FirstSide, BurgerStep.SecondSide, BurgerStep.TrayAtGrill, BurgerStep.TrayHeld, BurgerStep.TrayOnTable, BurgerStep.Bun, BurgerStep.Lettuce, BurgerStep.Patty, BurgerStep.Sauce, BurgerStep.CompleteOnTable, BurgerStep.CompleteHeld, BurgerStep.Empty };
        private static BurgerWorkflow flow;
        private static BurgerSceneLayout layout;
        private static CameraModeManager modes;
        private static FPSController player;
        private static PlayerInteraction interaction;
        private static Keyboard keyboard;
        private static Mouse mouse;
        private static int phase, actionIndex, batch;
        private static bool queued, checkedWait;
        private static float nextTime, faceStarted, flipReadyAt;
        private static double settle, deadline;

        static Milestone2PlayModeChecks() { if (SessionState.GetBool(Key, false)) Schedule(); }

        [MenuItem("Fast Food Prototype/Run Milestone 2 Checks")]
        public static void StartChecks()
        {
            Begin(false);
        }

        [MenuItem("Fast Food Prototype/Run Burger Visual Check")]
        public static void StartVisualCheck()
        {
            Begin(true);
        }

        private static void Begin(bool singleBurger)
        {
            if (!EditorApplication.isPlaying || !Object.FindFirstObjectByType<BurgerWorkflow>()) throw new InvalidOperationException("Enter Play mode in Restaurant_Milestone2 first.");
            SessionState.SetBool(Key + ".Background", Application.runInBackground);
            Application.runInBackground = true;
            SessionState.SetBool(Key, true);
            SessionState.SetBool(Key + ".Single", singleBurger);
            SessionState.SetString(Key + ".Prefix", UnityEngine.SceneManagement.SceneManager.GetActiveScene().name.Contains("Stage3") ? "Stage3Burger" : Object.FindFirstObjectByType<BurgerSceneLayout>() ? "FastFoodKit" : "Milestone2");
            Directory.CreateDirectory("PrototypePreview"); File.WriteAllText(Report, "Milestone 2 — natural-frame gameplay checks\n"); Schedule();
        }

        private static void Schedule()
        {
            phase = 0; batch = 0; actionIndex = 0; queued = false; checkedWait = false;
            settle = EditorApplication.timeSinceStartup + 1; deadline = settle + 240;
            EditorApplication.update -= Tick; EditorApplication.update += Tick;
        }

        private static void Tick()
        {
            if (EditorApplication.isCompiling || EditorApplication.timeSinceStartup < settle) return;
            if (!EditorApplication.isPlaying) { Finish("FAIL: Play mode stopped"); return; }
            if (EditorApplication.timeSinceStartup > deadline) { Finish("FAIL: timeout at phase " + phase + " / action " + actionIndex); return; }
            if (phase > 0 && Time.time < nextTime) return;
            try
            {
                if (phase == 0)
                {
                    flow = Object.FindFirstObjectByType<BurgerWorkflow>(); modes = Object.FindFirstObjectByType<CameraModeManager>(); player = modes.playerController; interaction = player.GetComponent<PlayerInteraction>();
                    layout = Object.FindFirstObjectByType<BurgerSceneLayout>();
                    EditorWindow.GetWindow(typeof(EditorWindow).Assembly.GetType("UnityEditor.GameView")).Focus();
                    keyboard = InputSystem.AddDevice<Keyboard>("BurgerChecksKeyboard"); mouse = InputSystem.AddDevice<Mouse>("BurgerChecksMouse");
                    Check(flow.Step == BurgerStep.Empty && flow.DeliveredCount == 0, "clean initial state");
                    Check(flow.recipe.finishedBurgerPrefab && flow.orderBurgers.Length == 3, "burger recipe and three order trays are wired");
                    if (layout)
                    {
                        foreach (var food in new[] { flow.bottomBun, flow.lettuce, flow.assembledPatty, flow.sauce, flow.topBun })
                            Check(food.GetComponentsInChildren<MeshFilter>(true).All(m => AssetDatabase.GetAssetPath(m.sharedMesh).StartsWith("Assets/Styloo/3D Food Asset Pack/")), "recipe mesh comes from 3D Food Asset Pack: " + food.name);
                        Check(!AssetDatabase.GetDependencies(UnityEngine.SceneManagement.SceneManager.GetActiveScene().path).Any(p => p.StartsWith("Assets/RetroDiner/")), "new restaurant scene has no Retro Diner asset dependencies");
                    }
                    else
                    {
                        var source = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/RetroDiner/Prefabs/CheeseBurger.prefab");
                        Check(flow.lettuce.GetComponent<MeshFilter>().sharedMesh == source.transform.Find("Circle.001").GetComponent<MeshFilter>().sharedMesh, "lettuce uses the green leaf mesh from Retro Diner");
                        Check(flow.assembledPatty.GetComponent<MeshFilter>().sharedMesh == source.transform.Find("Circle.002").GetComponent<MeshFilter>().sharedMesh, "patty uses the meat mesh from Retro Diner");
                    }
                    Check(!flow.TryAction(BurgerAction.Order) && flow.DeliveredCount == 0, "cannot deliver without a burger");
                    Check(!flow.TryAction(BurgerAction.Sauce) && flow.Step == BurgerStep.Empty, "cannot skip straight to sauce");
                    modes.SetBuildMode(true); Check(!player.CanControl && modes.hideInOverview.All(r => !r.enabled), "overview hides roof and disables FPS"); modes.SetBuildMode(false);
                    var start = layout ? layout.aisleStart : new Vector3(6.15f, .4f, -3.8f);
                    var direction = layout ? (layout.aisleEnd - layout.aisleStart).normalized : Vector3.forward;
                    MovePlayer(start); player.transform.rotation = Quaternion.LookRotation(direction); modes.fpsCamera.transform.localRotation = Quaternion.identity; player.CanControl = true; player.LockCursor();
                    Press(UnityEngine.InputSystem.Key.W); phase = 1; nextTime = Time.time + 2.9f; return;
                }
                if (phase == 1)
                {
                    Press();
                    var start = layout ? layout.aisleStart : new Vector3(6.15f, .4f, -3.8f);
                    var direction = layout ? (layout.aisleEnd - layout.aisleStart).normalized : Vector3.forward;
                    Check(Vector3.Dot(player.transform.position - start, direction) > 1.5f, "W input moves the player along the kitchen aisle");
                    MovePlayer(start);
                    float distance = layout ? Vector3.Distance(layout.aisleStart, layout.aisleEnd) : 9f;
                    player.GetComponent<CharacterController>().Move(direction * distance);
                    Check(Vector3.Dot(player.transform.position - start, direction) > distance - .4f, "kitchen aisle is traversable between supply, grill and assembly stations");
                    player.CanControl = false; phase = 2; nextTime = Time.time + .2f; return;
                }
                if (phase == 2) { RunRecipe(); return; }
                if (phase == 3)
                {
                    Press(); Check(flow.PendingOrders == 0 && flow.Step == BurgerStep.CompleteHeld && flow.heldBurgerTray.activeSelf, "clearing full order counter preserves carried burger");
                    Aim(BurgerAction.Order); Press(UnityEngine.InputSystem.Key.E); phase = 4; nextTime = Time.time + .2f; return;
                }
                if (phase == 4)
                {
                    Press(); Check(flow.Step == BurgerStep.Empty && flow.DeliveredCount == 4 && flow.PendingOrders == 1, "fourth burger can be placed after clearing counter");
                    modes.SetBuildMode(true); Capture("Overview"); phase = 5; nextTime = Time.time + .3f; return;
                }
                if (phase == 6)
                {
                    modes.SetBuildMode(true); Capture("Overview"); phase = 7; nextTime = Time.time + .3f; return;
                }
                modes.SetBuildMode(false); Aim(BurgerAction.Order); Capture("Order");
                if (SessionState.GetBool(Key + ".Single", false)) { Finish("PASS: recipe visuals, input, two-sided cooking, assembly and delivery completed."); return; }
                Finish("PASS: all milestone 2 checks completed; four full burgers prepared and delivered without customers.");
            }
            catch (Exception error) { Finish("FAIL phase " + phase + " / batch " + (batch + 1) + " / action " + actionIndex + ": " + error.Message); }
        }

        private static void RunRecipe()
        {
            if (queued)
            {
                Press();
                if(flow.IsPreparing)return;
                queued = false;
                if (batch == 3 && actionIndex == 12)
                {
                    Check(flow.Step == BurgerStep.CompleteHeld && flow.PendingOrders == 3 && flow.DeliveredCount == 3 && flow.heldBurgerTray.activeSelf, "full counter rejects placement without losing or duplicating burger");
                    Aim(BurgerAction.ClearOrder); Press(UnityEngine.InputSystem.Key.E); phase = 3; nextTime = Time.time + .2f; return;
                }
                Check(flow.Step == Expected[actionIndex], "burger " + (batch + 1) + ": " + Actions[actionIndex] + " -> " + flow.Step);
                if (actionIndex == 1 || actionIndex == 2) faceStarted = Time.time - flow.SideProgress * flow.recipe.secondsPerSide;
                if (batch == 0 && actionIndex == 4) Check(flow.heldPattyTray.activeSelf && !flow.pickupPatty.activeSelf, "cooked patty moves from grill tray into carried tray");
                if (batch == 0 && actionIndex == 5) Check(flow.assemblyTray.activeSelf && flow.assemblyTrayPatty.activeSelf && !flow.heldPattyTray.activeSelf, "carried tray is placed on assembly table");
                if (batch == 0 && actionIndex == 6) Check(!flow.TryAction(BurgerAction.Sauce) && flow.Step == BurgerStep.Bun, "sauce cannot bypass lettuce and cooked patty");
                if (batch == 0 && actionIndex == 8) Check(!flow.assemblyTrayPatty.activeSelf && flow.assembledPatty.activeSelf, "patty transfers from tray into burger");
                if (batch == 0 && actionIndex == 9)
                {
                    Check(flow.sauce.GetComponentInChildren<Renderer>().bounds.center.y > flow.assembledPatty.GetComponentInChildren<Renderer>().bounds.max.y, "sauce is visibly placed above the cooked patty");
                    Capture("Sauce");
                }
                if (batch == 0 && actionIndex == 10)
                {
                    Check(flow.bottomBun.activeSelf && flow.lettuce.activeSelf && flow.assembledPatty.activeSelf && flow.sauce.activeSelf && flow.topBun.activeSelf, "complete burger contains bun, lettuce, patty, sauce and top bun");
                    Capture("Assembled");
                }
                if (batch == 1 && actionIndex == 11)
                    Check(!flow.TryAction(BurgerAction.Order, 0) && flow.Step == BurgerStep.CompleteHeld && flow.PendingOrders == 1, "occupied serving tray rejects a second burger without losing it");
                actionIndex++; checkedWait = false; flipReadyAt = 0;
                if (actionIndex == Actions.Length)
                {
                    Check(flow.DeliveredCount == batch + 1 && flow.PendingOrders == batch + 1, "delivery counts one burger and occupies one serving tray");
                    batch++; actionIndex = 0;
                    if (SessionState.GetBool(Key + ".Single", false)) phase = 6;
                }
                nextTime = Time.time + .2f; return;
            }
            if (actionIndex == 2 || actionIndex == 3)
            {
                BurgerStep required = actionIndex == 2 ? BurgerStep.FlipRequired : BurgerStep.Cooked;
                if (flow.Step != required)
                {
                    if (!checkedWait)
                    {
                        BurgerStep state = flow.Step;
                        Check(!flow.TryAction(BurgerAction.Grill) && flow.Step == state, "cannot flip or remove meat before this side is cooked");
                        Check(!flow.TryAction(BurgerAction.PickupTray) && flow.Step == state, "cannot pick up raw or partly cooked meat"); checkedWait = true;
                    }
                    return;
                }
                if (actionIndex == 2)
                {
                    if (flipReadyAt == 0) { flipReadyAt = Time.time; return; }
                    if (Time.time - flipReadyAt < .6f) return;
                    Check(flow.Step == BurgerStep.FlipRequired, "grill waits for manual flip instead of auto-cooking second side");
                    if (batch == 0) { Aim(BurgerAction.Grill); Capture("Flip"); }
                }
                Check(Time.time - faceStarted >= flow.recipe.secondsPerSide - .08f, "side " + (actionIndex - 1) + " respects recipe cooking time");
            }
            Aim(Actions[actionIndex]); Press(UnityEngine.InputSystem.Key.E); queued = true; nextTime = Time.time + .2f;
        }

        private static void Aim(BurgerAction action)
        {
            var candidates = Object.FindObjectsByType<BurgerStation>(FindObjectsSortMode.None).Where(s => s.action == action).OrderBy(s => s.orderSlot).ToArray();
            var station = action == BurgerAction.Order && flow.Step == BurgerStep.CompleteHeld
                ? candidates.FirstOrDefault(s => s.orderSlot >= 0 && !flow.orderBurgers[s.orderSlot].activeSelf) ?? candidates[0]
                : candidates[0];
            Vector3 target;
            if (action == BurgerAction.RawPatty && !layout) target = new Vector3(7.42f, 1.38f, -5.6f);
            else
            {
                var colliders = station.GetComponentsInChildren<Collider>();
                Check(colliders.Length > 0, "station collider exists: " + action);
                target = colliders[0].bounds.center;
            }
            MovePlayer(layout ? layout.accessPoints.First(a => a.station == station).playerPosition : new Vector3(6.15f, .4f, target.z));
            modes.fpsCamera.transform.rotation = Quaternion.LookRotation(target - modes.fpsCamera.transform.position);
            player.CanControl = false; player.LockCursor(); Physics.SyncTransforms(); interaction.RefreshTarget();
            Check(interaction.Target == station, "FPS raycast reaches " + action + " without hitting other furniture or carried food");
        }

        private static void MovePlayer(Vector3 position)
        {
            var controller = player.GetComponent<CharacterController>(); controller.enabled = false; player.transform.position = position; controller.enabled = true;
        }

        private static void Press(params UnityEngine.InputSystem.Key[] keys) { keyboard.MakeCurrent(); InputSystem.QueueStateEvent(keyboard, new KeyboardState(keys)); }
        private static void Capture(string name) => ScreenCapture.CaptureScreenshot("PrototypePreview/" + Prefix + "_" + name + ".png");
        private static void Check(bool value, string message) { if (!value) throw new Exception(message); File.AppendAllText(Report, "PASS: " + message + "\n"); }
        private static void Finish(string message)
        {
            SessionState.SetBool(Key, false); EditorApplication.update -= Tick;
            if (keyboard != null && keyboard.added) InputSystem.RemoveDevice(keyboard);
            if (mouse != null && mouse.added) InputSystem.RemoveDevice(mouse);
            if (player) player.CanControl = true;
            Application.runInBackground = SessionState.GetBool(Key + ".Background", false);
            File.AppendAllText(Report, message + "\n"); Debug.Log(message);
        }
    }
}
