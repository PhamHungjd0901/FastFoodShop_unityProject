using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace FastFoodPrototype.Editor
{
    // Runs against natural player frames, so key edges and cooking time are exercised
    // without manually calling InputSystem.Update several times in the same frame.
    [InitializeOnLoad]
    public static class PrototypePlayModeChecks
    {
        private const string SessionKey = "FastFoodPrototype.RunChecks";
        private const string Report = "PrototypePreview/SmokeTest.txt";
        private static CameraModeManager modes;
        private static FPSController player;
        private static CookingStation grill;
        private static PlayerInteraction interaction;
        private static Keyboard keyboard;
        private static Mouse mouse;
        private static Vector3 before;
        private static float nextTime, cookingStarted;
        private static double deadline, settleUntil;
        private static int step;

        static PrototypePlayModeChecks()
        {
            if (SessionState.GetBool(SessionKey, false)) Schedule();
        }

        [MenuItem("Fast Food Prototype/Run Play Mode Checks")]
        public static void StartChecks()
        {
            if (!EditorApplication.isPlaying) throw new System.InvalidOperationException("Enter Play mode in Restaurant first.");
            SessionState.SetBool(SessionKey + ".PreviousBackground", Application.runInBackground);
            Application.runInBackground = true;
            SessionState.SetBool(SessionKey, true);
            Directory.CreateDirectory("PrototypePreview");
            File.WriteAllText(Report, "Bếp Nhỏ — Play mode checks\n");
            Schedule();
        }

        private static void Schedule()
        {
            step = 0;
            settleUntil = EditorApplication.timeSinceStartup + 1;
            deadline = settleUntil + 45;
            EditorApplication.update -= Tick;
            EditorApplication.update += Tick;
        }

        private static void Tick()
        {
            if (EditorApplication.isCompiling || EditorApplication.timeSinceStartup < settleUntil) return;
            if (!EditorApplication.isPlaying) { Finish("FAIL: Play mode stopped."); return; }
            if (EditorApplication.timeSinceStartup > deadline) { Finish("FAIL: timed out at step " + step); return; }
            if (step > 0 && Time.time < nextTime) return;
            try
            {
                switch (step)
                {
                    case 0:
                        modes = Object.FindFirstObjectByType<CameraModeManager>();
                        player = modes.playerController;
                        interaction = player.GetComponent<PlayerInteraction>();
                        grill = Object.FindFirstObjectByType<CookingStation>();
                        EditorWindow.GetWindow(typeof(EditorWindow).Assembly.GetType("UnityEditor.GameView")).Focus();
                        keyboard = InputSystem.AddDevice<Keyboard>("PrototypeSmokeKeyboard");
                        mouse = InputSystem.AddDevice<Mouse>("PrototypeSmokeMouse");
                        modes.SetBuildMode(false); RestoreSpawn();
                        before = player.transform.position;
                        Keys(Key.W);
                        break;
                    case 1:
                        Keys();
                        Vector3 delta = player.transform.position - before;
                        Check(new Vector2(delta.x, delta.z).magnitude > .05f, "WASD moves player horizontally");
                        Keys(Key.F3);
                        break;
                    case 2:
                        Keys();
                        Check(modes.IsBuildMode && !player.CanControl && modes.buildCamera.isActiveAndEnabled && !modes.fpsCamera.gameObject.activeSelf, "F3 switches to overview and disables FPS");
                        Check(Object.FindObjectsByType<AudioListener>(FindObjectsSortMode.None).Length == 1, "one active AudioListener in overview");
                        before = player.transform.position; Keys(Key.W);
                        break;
                    case 3:
                        Keys();
                        Check(Vector3.Distance(before, player.transform.position) < .001f, "WASD cannot move FPS player in overview");
                        Keys(Key.F3);
                        break;
                    case 4:
                        Keys();
                        Check(!modes.IsBuildMode && player.CanControl && modes.fpsCamera.isActiveAndEnabled, "F3 returns to FPS");
                        Check(Object.FindObjectsByType<AudioListener>(FindObjectsSortMode.None).Length == 1, "one active AudioListener in FPS");
                        before = player.transform.eulerAngles;
                        InputSystem.QueueDeltaStateEvent(mouse.delta, new Vector2(40, -20));
                        break;
                    case 5:
                        Check(Mathf.Abs(Mathf.DeltaAngle(before.y, player.transform.eulerAngles.y)) > 1f, "mouse rotates FPS camera");
                        Keys(Key.Escape);
                        break;
                    case 6:
                        Keys();
                        Check(Cursor.lockState == CursorLockMode.None, "Esc releases cursor");
                        before = player.transform.position;
                        Keys(Key.W);
                        break;
                    case 7:
                        Keys();
                        Check(new Vector2(player.transform.position.x-before.x, player.transform.position.z-before.z).magnitude > .05f,
                            "WASD still moves while the cursor is unlocked");
                        InputSystem.QueueStateEvent(mouse, new MouseState().WithButton(MouseButton.Left));
                        break;
                    case 8:
                        InputSystem.QueueStateEvent(mouse, new MouseState());
                        Check(Cursor.lockState == CursorLockMode.Locked, "left click locks cursor again");
                        RestoreSpawn();
                        var controller = player.GetComponent<CharacterController>();
                        controller.Move(new Vector3(-20, 0, 0));
                        Check(player.transform.position.x > -5.8f, "wall collider blocks CharacterController");
                        RestoreSpawn();
                        interaction.RefreshTarget();
                        Check(interaction.Target == grill, "raycast resolves grill and ignores player capsule");
                        Keys(Key.E);
                        break;
                    case 9:
                        Keys();
                        Check(grill.State == CookingStation.CookingState.Cooking, "E starts burger cooking");
                        grill.Interact();
                        Check(grill.State == CookingStation.CookingState.Cooking && grill.CompletedBatches == 0, "busy grill rejects duplicate action");
                        cookingStarted = Time.time - grill.Progress * grill.cookingTime;
                        ScreenCapture.CaptureScreenshot("PrototypePreview/FPS.png");
                        break;
                    case 10:
                        if (grill.State != CookingStation.CookingState.Ready) return;
                        Check(Time.time - cookingStarted >= 4.9f, "cooking takes five game seconds");
                        Check(grill.cookedFood.activeSelf && !grill.rawFood.activeSelf, "finished burger replaces raw patty");
                        ScreenCapture.CaptureScreenshot("PrototypePreview/BurgerReady.png");
                        break;
                    case 11:
                        // Let the ready screenshot render before collecting the burger.
                        Keys(Key.E);
                        break;
                    case 12:
                        Keys();
                        Check(grill.State == CookingStation.CookingState.Idle && grill.CompletedBatches == 1, "E collects burger and resets grill for another batch");
                        modes.SetBuildMode(true);
                        ScreenCapture.CaptureScreenshot("PrototypePreview/Overview.png");
                        break;
                    case 13:
                        modes.SetBuildMode(false);
                        Finish("PASS: all Play mode checks completed.");
                        return;
                }
                step++;
                nextTime = Time.time + .25f;
            }
            catch (System.Exception error) { Finish("FAIL at step " + step + ": " + error.Message); }
        }

        private static void Keys(params Key[] keys)
        {
            keyboard.MakeCurrent();
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(keys));
        }

        private static void RestoreSpawn()
        {
            var controller = player.GetComponent<CharacterController>();
            controller.enabled = false;
            player.transform.SetPositionAndRotation(new Vector3(-2, .03f, 0), Quaternion.Euler(0, -26.565f, 0));
            controller.enabled = true;
            modes.fpsCamera.transform.localRotation = Quaternion.Euler(14, 0, 0);
            typeof(FPSController).GetField("pitch", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).SetValue(player, 14f);
            player.LockCursor();
        }

        private static void Check(bool condition, string message)
        {
            if (!condition) throw new System.Exception(message);
            File.AppendAllText(Report, "PASS: " + message + "\n");
        }

        private static void Finish(string message)
        {
            SessionState.SetBool(SessionKey, false);
            EditorApplication.update -= Tick;
            if (keyboard != null && keyboard.added) InputSystem.RemoveDevice(keyboard);
            if (mouse != null && mouse.added) InputSystem.RemoveDevice(mouse);
            Application.runInBackground = SessionState.GetBool(SessionKey + ".PreviousBackground", false);
            File.AppendAllText(Report, message + "\n");
            Debug.Log(message);
        }
    }
}
