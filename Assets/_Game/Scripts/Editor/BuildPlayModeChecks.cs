using System;
using System.Collections;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace FastFoodPrototype.Editor
{
    // Kiểm tra chế độ xây nhà trong Play: mua vật liệu, Shift + Tab, cầm vật liệu, lắp / gỡ, mặt bằng, lối đi và lưu / tải.
    // Dùng bản lưu riêng trong Temp/BuildChecks, không ghi đè tiến độ thật.
    [InitializeOnLoad]
    public static class BuildPlayModeChecks
    {
        const string Pending = "FastFood.BuildChecks.Pending", Report = "PrototypePreview/Build_Checks.txt", SavePath = "Temp/BuildChecks/save.json";
        static IEnumerator routine; static double next, deadline; static int failures;
        static Keyboard keyboard; static Mouse mouse;
        static readonly System.Collections.Generic.List<InputDevice> disabled = new System.Collections.Generic.List<InputDevice>();
        static BuildPlayModeChecks()
        {
            EditorApplication.playModeStateChanged -= Changed; EditorApplication.playModeStateChanged += Changed;
            if (EditorApplication.isPlaying && SessionState.GetBool(Pending, false)) Schedule();
        }
        static void Changed(PlayModeStateChange state)
        {
            if (state == PlayModeStateChange.EnteredPlayMode && SessionState.GetBool(Pending, false)) Schedule();
            if (state == PlayModeStateChange.EnteredEditMode && Application.isBatchMode && SessionState.GetBool(Pending + ".Done", false)) EditorApplication.Exit(SessionState.GetInt(Pending + ".Failures", 1) == 0 ? 0 : 1);
        }
        [MenuItem("Fast Food Prototype/Run House Build Checks")]
        public static void Start()
        {
            SessionState.SetBool(Pending + ".Done", false); SessionState.SetBool(Pending, true);
            if (!EditorApplication.isPlaying) EditorApplication.EnterPlaymode(); else Schedule();
        }
        // Unity.exe -batchmode -projectPath . -executeMethod FastFoodPrototype.Editor.BuildPlayModeChecks.RunBatch
        public static void RunBatch()
        {
            EditorSceneManager.OpenScene("Assets/_Game/Scenes/Restaurant_Stage4.unity");
            SessionState.SetBool(Pending + ".Done", false); SessionState.SetBool(Pending, true); EditorApplication.EnterPlaymode();
        }
        static void Schedule()
        {
            Directory.CreateDirectory("PrototypePreview"); File.WriteAllText(Report, "Xây nhà — vật liệu, Shift + Tab, lắp / gỡ cấu kiện, mặt bằng, lối đi và lưu / tải\n");
            failures = 0; routine = null; next = EditorApplication.timeSinceStartup + 1.5; deadline = next + 150;
            EditorApplication.update -= Tick; EditorApplication.update += Tick;
        }
        static void Tick()
        {
            if (EditorApplication.isCompiling || EditorApplication.timeSinceStartup < next) return;
            if (!EditorApplication.isPlaying) { Finish("FAIL: Play stopped"); return; }
            if (EditorApplication.timeSinceStartup > deadline) { failures++; Finish("FAIL: timeout"); return; }
            try { if (routine == null) routine = Run(); if (!routine.MoveNext()) { Finish(failures == 0 ? "PASS: all house build checks completed." : $"FAIL: {failures} check(s) failed."); return; } next = EditorApplication.timeSinceStartup + (routine.Current is float f ? f : .1f); }
            catch (Exception e) { failures++; Finish("FAIL: " + e.Message + "\n" + e.StackTrace); }
        }
        static void Finish(string line)
        {
            EditorApplication.update -= Tick; Note(line);
            if (keyboard != null) InputSystem.RemoveDevice(keyboard); if (mouse != null) InputSystem.RemoveDevice(mouse); keyboard = null; mouse = null;
            foreach (var d in disabled) if (d != null) InputSystem.EnableDevice(d); disabled.Clear();
            SessionState.SetBool(Pending, false); SessionState.SetBool(Pending + ".Done", true); SessionState.SetInt(Pending + ".Failures", failures);
            if (Application.isBatchMode) EditorApplication.ExitPlaymode();
        }
        static void Note(string line) { File.AppendAllText(Report, line + "\n"); Debug.Log("[BuildChecks] " + line); }
        static void Check(bool ok, string text) { if (!ok) failures++; Note((ok ? "PASS: " : "FAIL: ") + text); }
        static void Keys(params Key[] keys) => InputSystem.QueueStateEvent(keyboard, new KeyboardState(keys));
        static void Click(bool left, bool right = false) { var state = new MouseState(); if (left) state = state.WithButton(MouseButton.Left); if (right) state = state.WithButton(MouseButton.Right); InputSystem.QueueStateEvent(mouse, state); }
        static bool Locked => Cursor.lockState == CursorLockMode.Locked;
        static void Aim(ShopDay day, Vector3 feet, Vector3 look)
        {
            var carry = day.burger.carry; var cc = carry.GetComponent<CharacterController>();
            cc.enabled = false; var flat = look - feet; flat.y = 0; carry.transform.SetPositionAndRotation(feet, Quaternion.LookRotation(flat)); cc.enabled = true;
            var camera = day.hud.interaction.fpsCamera.transform; camera.rotation = Quaternion.LookRotation(look - camera.position);
            Physics.SyncTransforms(); if (BuildSystem.Current.IsHolding) BuildSystem.Current.RefreshCandidate();
        }
        // Chuột trái / phải thật qua Input System khi chuột đang khóa trong Game view; batchmode không khóa chuột nên gọi thẳng cùng hàm.
        static IEnumerator Press(BuildSystem build, bool place)
        {
            if (Locked) { Click(place, !place); yield return .1f; Click(false); yield return .25f; }
            else { if (place) build.TryPlace(); else build.TryRemove(); yield return .1f; }
        }
        static IEnumerator Run()
        {
            var day = ShopDay.Current; var build = BuildSystem.Current;
            Check(day && build && build.menu, "hệ thống xây dựng tự gắn vào scene chính");
            day.saves.pathOverride = SavePath; Directory.CreateDirectory(Path.GetDirectoryName(SavePath)); if (File.Exists(SavePath)) File.Delete(SavePath);
            day.gameMinutesPerSecond = 0; day.customers.enabled = false; day.customers.ClearForLoad(); if (day.shop.IsOpen) day.shop.SetOpen(false);
            if (day.tasks) foreach (var s in day.tasks.staff) s.SetRole(StaffRole.None);
            day.hud.modes.SetBuildMode(false); var player = day.burger.carry.GetComponent<FPSController>(); player.enabled = false; player.LockCursor();
            build.Restore(null); day.totalSales = 0; day.shop.RestoreMoney(5000);
            var catalog = build.catalog;
            Check(catalog.materials.Length >= 5 && catalog.shapes.Length >= 5 && catalog.plots.Length >= 2, "danh mục có nhiều vật liệu, cấu kiện và phần mặt bằng");
            Note("Chuột " + (Locked ? "đang khóa: thử bằng phím / chuột ảo qua Input System" : "không khóa được (batchmode): thao tác chuột gọi thẳng hàm lắp / gỡ"));

            keyboard = InputSystem.AddDevice<Keyboard>("BuildChecksKeys"); mouse = InputSystem.AddDevice<Mouse>("BuildChecksMouse"); keyboard.MakeCurrent(); mouse.MakeCurrent();
            foreach (var d in InputSystem.devices.Where(d => (d is Keyboard || d is Mouse) && d != keyboard && d != mouse && d.enabled).ToArray()) { disabled.Add(d); InputSystem.DisableDevice(d); }
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus; InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            yield return .2f;
            if (Locked)
            {
                Keys(Key.LeftShift); yield return .15f; Keys(Key.LeftShift, Key.Tab); yield return .2f; Keys(); yield return .2f;
                Check(build.menu.IsOpen, "Shift + Tab mở bảng túi vật liệu");
                Check(!day.hud.modes.IsBuildMode, "Shift + Tab không chuyển sang camera tổng quan");
            }
            if (!build.menu.IsOpen) build.menu.Open();
            Check(build.menu.IsOpen && Cursor.lockState != CursorLockMode.Locked, "bảng mở và nhả chuột để chọn vật phẩm");

            var brick = catalog.materials.First(m => m.id == "brick"); var wood = catalog.materials.First(m => m.id == "wood"); const int wall = 0, floor = 2;
            Check(!build.Hold(brick) && !build.IsHolding, "chưa mua thì không cầm được vật liệu");
            int money = day.shop.Money;
            Check(build.BuyMaterial(brick, out _) && build.Units("brick") == brick.packUnits && day.shop.Money == money - brick.packPrice && day.buildPurchases == brick.packPrice, "mua gạch trừ đúng tiền và cộng đúng số viên vào túi");
            Check(build.BuyMaterial(wood, out _) && build.Units("wood") == wood.packUnits, "người chơi tự chọn mua vật liệu khác (gỗ)");
            build.SelectShape(wall);
            build.menu.GetComponentsInChildren<UnityEngine.UI.Button>(true).First(b => b.name == "Hold brick").onClick.Invoke(); yield return .2f;
            Check(!build.menu.IsOpen && build.IsHolding && build.HeldMaterial == brick, "bấm vật liệu trong bảng để cầm và đóng bảng");
            Check(!day.burger.carry.HandsFree, "đang cầm vật liệu xây thì tay không trống");
            player.LockCursor(); yield return .2f;
            Keys(Key.Tab); yield return .15f; Keys(); yield return .15f;
            Check(day.hud.modes.IsBuildMode, "Tab riêng vẫn là camera tổng quan"); day.hud.modes.SetBuildMode(false); player.enabled = false; yield return .2f;

            var plot = catalog.plots.First(p => p.id == "east-yard"); var feet = new Vector3(11.25f, .15f, 18.4f);
            Aim(day, feet, new Vector3(11.25f, day.placement.floorHeight, 21f)); yield return .1f;
            Check(!build.CandidateValid && build.Reason.Contains("chưa mở"), "khu chưa mua không được xây: " + build.Reason);
            Check(!build.BuyPlot(plot, out string why) && !build.IsUnlocked(plot), "chưa đủ mốc phục vụ thì chưa mở được mặt bằng: " + why);
            day.totalSales = plot.requiredSales; money = day.shop.Money;
            Check(build.BuyPlot(plot, out why) && build.IsUnlocked(plot) && day.shop.Money == money - plot.price, "đủ đơn và tiền thì mua được " + plot.title);
            Aim(day, feet, new Vector3(11.25f, day.placement.floorHeight, 21f)); yield return .1f;
            Check(build.CandidateValid, "khu đã mở cho phép lắp tường: " + build.Reason);
            int bricks = build.Units("brick"), pieces = build.PieceCount;
            var pressing = Press(build, true); while (pressing.MoveNext()) yield return pressing.Current;
            Check(build.PieceCount == pieces + 1 && build.Units("brick") == bricks - catalog.shapes[wall].units, "chuột trái lắp tường gạch và trừ đúng vật liệu");
            var first = build.GetComponentsInChildren<BuiltPiece>().OrderBy(p => p.transform.position.y).FirstOrDefault();
            Check(first && first.material == "brick" && first.transform.position.y - .5f >= day.placement.floorHeight - .01f, "tường đặt trên mặt đất theo lưới");
            if (first)
            {
                var top = first.transform.position + Vector3.up * .5f + Vector3.forward * .05f;
                Aim(day, feet, top); yield return .1f;
                pressing = Press(build, true); while (pressing.MoveNext()) yield return pressing.Current;
                var upper = build.GetComponentsInChildren<BuiltPiece>().OrderByDescending(p => p.transform.position.y).First();
                Check(build.PieceCount == pieces + 2 && Mathf.Abs(upper.transform.position.y - first.transform.position.y - 1) < .02f && Mathf.Abs(upper.transform.position.x - first.transform.position.x) < .01f && Mathf.Abs(upper.transform.position.z - first.transform.position.z) < .01f, "xây chồng tầng thẳng hàng lên tường bên dưới");
                Check(!build.Remove(first) && build.PieceCount == pieces + 2, "không gỡ được tường bên dưới khi còn cấu kiện phía trên");
                bricks = build.Units("brick"); Aim(day, feet, upper.transform.position); yield return .1f;
                pressing = Press(build, false); while (pressing.MoveNext()) yield return pressing.Current;
                Check(build.PieceCount == pieces + 1 && build.Units("brick") == bricks + catalog.shapes[wall].units, "chuột phải gỡ cấu kiện và nhận lại vật liệu");
            }
            build.Hold(wood); build.SelectShape(floor); Aim(day, new Vector3(11.25f, .15f, 22.6f), new Vector3(11.25f, day.placement.floorHeight, 24.5f)); yield return .1f;
            int planks = build.Units("wood");
            Check(build.CandidateValid && build.TryPlace() && build.Units("wood") == planks - catalog.shapes[floor].units, "đổi sang gỗ và lắp sàn bằng vật liệu khác: " + build.Reason);
            if (Locked) { Keys(Key.Q); yield return .15f; Keys(); yield return .15f; } else build.StopHolding();
            Check(!build.IsHolding && day.burger.carry.HandsFree, "Q cất vật liệu, tay trống lại");

            var wallShape = catalog.shapes[wall];
            Check(!build.Validate(wallShape, new Vector3(-2.5f, day.placement.floorHeight + .5f, 10f), 90, out why) && why.Contains("lối đi"), "không cho xây chặn lối đi giữ trống: " + why);
            Check(!PlacementRouteGuard.Allows(new Bounds(new Vector3(-2.5f, 1, 15.6f), new Vector3(8, 2, .6f))), "kiểm tra đường đi chặn vùng che các vị trí order");
            Check(PlacementRouteGuard.Allows(new Bounds(new Vector3(11.4f, 1, 26.5f), new Vector3(.5f, 2, .3f))), "góc sân trống không làm mất đường tới quầy, bếp, tủ và kho");
            Check(build.InUnlockedPlot(new Bounds(new Vector3(10.5f, .5f, 15), Vector3.one)) && !build.InUnlockedPlot(new Bounds(new Vector3(6, .5f, 31), Vector3.one)), "thiết bị được phép đặt trong mặt bằng đã mở, chưa mở thì không");
            day.shop.SetOpen(true);
            Check(!build.Validate(wallShape, new Vector3(11.25f, day.placement.floorHeight + .5f, 16f), 0, out why) && why.Contains("Đóng quán"), "quán đang mở thì không xây");
            day.shop.SetOpen(false);

            int savedPieces = build.PieceCount, savedBricks = build.Units("brick"), savedWood = build.Units("wood"), savedSales = day.totalSales;
            Check(day.saves.Save("Kiểm tra xây nhà") && File.Exists(SavePath), "lưu vào bản lưu kiểm tra riêng");
            build.Restore(null); day.totalSales = 0; yield return .2f;
            Check(build.PieceCount == 0 && !build.IsUnlocked(plot), "xóa trạng thái để thử tải lại");
            Check(day.saves.Load(), "tải lại bản lưu kiểm tra"); yield return .2f;
            Check(build.PieceCount == savedPieces && build.Units("brick") == savedBricks && build.Units("wood") == savedWood && build.IsUnlocked(plot) && day.totalSales == savedSales, "tải lại giữ cấu kiện, số vật liệu, mặt bằng đã mở và số đơn đã phục vụ");
            var restored = build.GetComponentsInChildren<BuiltPiece>();
            Check(restored.Any(p => p.material == "wood" && p.shape == "floor") && restored.Any(p => p.material == "brick" && p.shape == "wall"), "cấu kiện tải lại đúng vật liệu và kiểu");
            day.customers.InvalidateNavigation();
            Check(day.customers.EnsureNavigation(), "đường vào quầy order vẫn hợp lệ sau khi xây");        }
    }
}
