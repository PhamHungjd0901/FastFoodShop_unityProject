using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

namespace FastFoodPrototype
{
    public enum GameAction
    {
        Forward, Backward, Left, Right, Run, Crawl, Narrow, Roll, Push,
        Interact, Primary, Secondary, ContextAction = 13,
        BuildView, BuildMenu, RotateCW, RotateCCW, RotateHalf,
        StaffBoard, Sleep, Voice, GainUp, GainDown, ToggleShop, Demolish, Undo, Cancel,
        Shape1, Shape2, Shape3, Shape4, Shape5, Shape6, Shape7, Shape8, Shape9,
        UseBicycle, Inventory, StowItem, Drink, StockOverview, DropItem, Map, PickupNearby, ToggleCursor
    }

    [Serializable]
    public struct GameBinding
    {
        public Key key;
        public int mouse; // 0: none, 1: left, 2: right
        public bool ctrl, shift, alt;
        public GameBinding(Key key, bool ctrl = false, bool shift = false, bool alt = false, int mouse = 0)
        { this.key = key; this.ctrl = ctrl; this.shift = shift; this.alt = alt; this.mouse = mouse; }
        public bool Same(GameBinding other) => key == other.key && mouse == other.mouse && ctrl == other.ctrl && shift == other.shift && alt == other.alt;
        public static bool Modifier(Key key) => key == Key.LeftShift || key == Key.RightShift || key == Key.LeftCtrl || key == Key.RightCtrl || key == Key.LeftAlt || key == Key.RightAlt;
        public static string KeyName(Key key)
        {
            if (key == Key.LeftShift || key == Key.RightShift) return "Shift";
            if (key == Key.LeftCtrl || key == Key.RightCtrl) return "Ctrl";
            if (key == Key.LeftAlt || key == Key.RightAlt) return "Alt";
            if (key == Key.Escape) return "Esc";
            if (key == Key.PageUp) return "Page Up";
            if (key == Key.PageDown) return "Page Down";
            var control = Keyboard.current != null && key != Key.None ? Keyboard.current[key] : null;
            return control != null ? control.displayName : key.ToString();
        }
        public override string ToString()
        {
            var names = new List<string>();
            if (ctrl) names.Add("Ctrl"); if (shift) names.Add("Shift"); if (alt) names.Add("Alt");
            if (key != Key.None) names.Add(KeyName(key));
            if (mouse != 0) names.Add(mouse == 1 ? "Chuột trái" : "Chuột phải");
            return string.Join(" + ", names);
        }
        ButtonControl KeyControl()
        {
            var k = Keyboard.current;
            if (k == null || key == Key.None) return null;
            if (key == Key.LeftShift || key == Key.RightShift) return k.shiftKey;
            if (key == Key.LeftCtrl || key == Key.RightCtrl) return k.ctrlKey;
            if (key == Key.LeftAlt || key == Key.RightAlt) return k.altKey;
            return k[key];
        }
        ButtonControl MouseControl() => Mouse.current == null || mouse == 0 ? null : mouse == 1 ? Mouse.current.leftButton : Mouse.current.rightButton;
        public bool Held(bool allowExtraModifiers)
        {
            var k = Keyboard.current;
            bool c = k != null && k.ctrlKey.isPressed, s = k != null && k.shiftKey.isPressed, a = k != null && k.altKey.isPressed;
            if (ctrl && !c || shift && !s || alt && !a) return false;
            if (!allowExtraModifiers && !Modifier(key) && (c != ctrl || s != shift || a != alt)) return false;
            return (key == Key.None || KeyControl()?.isPressed == true) && (mouse == 0 || MouseControl()?.isPressed == true) && (key != Key.None || mouse != 0);
        }
        public bool Pressed(bool extra)
        {
            if (!Held(extra)) return false;
            var k = Keyboard.current;
            return KeyControl()?.wasPressedThisFrame == true || MouseControl()?.wasPressedThisFrame == true ||
                ctrl && k.ctrlKey.wasPressedThisFrame || shift && k.shiftKey.wasPressedThisFrame || alt && k.altKey.wasPressedThisFrame;
        }
        public bool Released() => KeyControl()?.wasReleasedThisFrame == true || MouseControl()?.wasReleasedThisFrame == true;
    }

    public static class GameBindings
    {
        public const string PreferenceKey = "FastFood.Controls.v1";
        [Serializable] class Entry { public GameAction action; public GameBinding binding; }
        [Serializable] class SaveData { public Entry[] entries; }
        static Dictionary<GameAction, GameBinding> active;
        static int consumedFrame = -1;
        static GameBinding consumed;
        public static readonly Dictionary<GameAction, string> Names = new Dictionary<GameAction, string>
        {
            {GameAction.UseBicycle,"Lên / xuống xe đạp (đứng gần xe)"},
            {GameAction.Inventory,"Mở / đóng túi đồ"},{GameAction.StowItem,"Cất đồ đang cầm vào túi"},{GameAction.Drink,"Uống ly nước đang cầm"},
            {GameAction.PickupNearby,"Nhặt vật phẩm gần nhất vào túi"},
            {GameAction.StockOverview,"Xem nguyên liệu và số lượng trong quán"},{GameAction.DropItem,"Thả vật phẩm đang cầm"},
            {GameAction.Map,"Mở / đóng bản đồ khu phố"},
            {GameAction.ToggleCursor,"Hiện / ẩn chuột để bấm nút trên màn hình"},
            {GameAction.Forward,"Đi tới / leo lên thang / đạp xe"},{GameAction.Backward,"Đi lùi / xuống thang / phanh xe"},
            {GameAction.Left,"Đi trái / rẽ xe trái"},{GameAction.Right,"Đi phải / rẽ xe phải"},{GameAction.Run,"Chạy / đạp nhanh (giữ + hướng)"},
            {GameAction.Crawl,"Bò thấp (giữ + hướng)"},{GameAction.Narrow,"Lách khe hẹp (giữ + hướng)"},
            {GameAction.Roll,"Lộn về trước"},{GameAction.Push,"Đẩy vật khi đứng sát (giữ)"},
            {GameAction.Interact,"Tương tác với thiết bị"},{GameAction.Primary,"Dùng đồ / đèn / cuốc / đặt vật"},
            {GameAction.Secondary,"Đặt đồ xuống / gỡ vật liệu"},
            {GameAction.ContextAction,"Nói chuyện / dời thiết bị / xác nhận / tháo dỡ"},
            {GameAction.BuildView,"Đổi camera tổng quan"},{GameAction.BuildMenu,"Mở túi vật liệu xây dựng"},
            {GameAction.RotateCW,"Xoay vật +90°"},{GameAction.RotateCCW,"Xoay vật -90°"},{GameAction.RotateHalf,"Xoay vật 180°"},
            {GameAction.StaffBoard,"Bảng phân công nhân viên"},{GameAction.Sleep,"Nghỉ trên ghế sofa"},
            {GameAction.Voice,"Nói lệnh giọng nói (giữ để nói)"},
            {GameAction.ToggleShop,"Đóng / mở quán"},{GameAction.Demolish,"Bật / tắt chế độ tháo dỡ"},{GameAction.Undo,"Hoàn tác tháo dỡ"},{GameAction.Cancel,"Hủy thao tác / thả con trỏ"},
            {GameAction.Shape1,"Chọn cấu kiện xây dựng 1"},{GameAction.Shape2,"Chọn cấu kiện xây dựng 2"},{GameAction.Shape3,"Chọn cấu kiện xây dựng 3"},
            {GameAction.Shape4,"Chọn cấu kiện xây dựng 4"},{GameAction.Shape5,"Chọn cấu kiện xây dựng 5"},{GameAction.Shape6,"Chọn cấu kiện xây dựng 6"},
            {GameAction.Shape7,"Chọn cấu kiện xây dựng 7"},{GameAction.Shape8,"Chọn cấu kiện xây dựng 8"},{GameAction.Shape9,"Chọn cấu kiện xây dựng 9"}
        };
        public static Dictionary<GameAction, GameBinding> Defaults() => new Dictionary<GameAction, GameBinding>
        {
            {GameAction.UseBicycle,new GameBinding(Key.N)},
            {GameAction.PickupNearby,new GameBinding(Key.F)},
            {GameAction.Inventory,new GameBinding(Key.B)}, {GameAction.StowItem,new GameBinding(Key.Q)}, {GameAction.Drink,new GameBinding(Key.U)},
            {GameAction.StockOverview,new GameBinding(Key.K)}, {GameAction.DropItem,new GameBinding(Key.G)}, {GameAction.Map,new GameBinding(Key.M)},
            {GameAction.ToggleCursor,new GameBinding(Key.LeftAlt)},
            {GameAction.Forward,new GameBinding(Key.W)}, {GameAction.Backward,new GameBinding(Key.S)},
            {GameAction.Left,new GameBinding(Key.A)}, {GameAction.Right,new GameBinding(Key.D)},
            {GameAction.Run,new GameBinding(Key.LeftShift)}, {GameAction.Crawl,new GameBinding(Key.C)},
            {GameAction.Narrow,new GameBinding(Key.LeftShift)}, {GameAction.Roll,new GameBinding(Key.C,shift:true)},
            {GameAction.Push,new GameBinding(Key.W,shift:true,mouse:1)}, {GameAction.Interact,new GameBinding(Key.E)},
            {GameAction.Primary,new GameBinding(Key.None,mouse:1)}, {GameAction.Secondary,new GameBinding(Key.None,mouse:2)},
            {GameAction.ContextAction,new GameBinding(Key.Y)},
            {GameAction.BuildView,new GameBinding(Key.F3)}, {GameAction.BuildMenu,new GameBinding(Key.Tab,shift:true)},
            {GameAction.RotateCW,new GameBinding(Key.R)}, {GameAction.RotateCCW,new GameBinding(Key.T)}, {GameAction.RotateHalf,new GameBinding(Key.H)},
            {GameAction.StaffBoard,new GameBinding(Key.Tab)}, {GameAction.Sleep,new GameBinding(Key.F,shift:true)},
            {GameAction.Voice,new GameBinding(Key.V)}, {GameAction.GainUp,new GameBinding(Key.PageUp)}, {GameAction.GainDown,new GameBinding(Key.PageDown)},
            {GameAction.ToggleShop,new GameBinding(Key.O)}, {GameAction.Demolish,new GameBinding(Key.X)}, {GameAction.Undo,new GameBinding(Key.Z)}, {GameAction.Cancel,new GameBinding(Key.Escape)},
            {GameAction.Shape1,new GameBinding(Key.Digit1)}, {GameAction.Shape2,new GameBinding(Key.Digit2)}, {GameAction.Shape3,new GameBinding(Key.Digit3)},
            {GameAction.Shape4,new GameBinding(Key.Digit4)}, {GameAction.Shape5,new GameBinding(Key.Digit5)}, {GameAction.Shape6,new GameBinding(Key.Digit6)},
            {GameAction.Shape7,new GameBinding(Key.Digit7)}, {GameAction.Shape8,new GameBinding(Key.Digit8)}, {GameAction.Shape9,new GameBinding(Key.Digit9)}
        };
        static void EnsureLoaded() { if (active == null) Reload(); }
        public static void Reload()
        {
            active = Defaults();
            try
            {
                var data = JsonUtility.FromJson<SaveData>(PlayerPrefs.GetString(PreferenceKey, ""));
                if (data?.entries != null) foreach (var e in data.entries)
                    if (active.ContainsKey(e.action) && Valid(e.binding)) active[e.action] = e.binding;
                // Move untouched legacy defaults to the revised control layout without
                // overwriting player remaps.
                if (PlayerPrefs.GetInt(PreferenceKey + ".ControlMigration", 0) == 0)
                {
                    var old = new Dictionary<GameAction, GameBinding> {
                        {GameAction.StockOverview,new GameBinding(Key.C)}, {GameAction.Crawl,new GameBinding(Key.LeftCtrl)},
                        {GameAction.Narrow,new GameBinding(Key.LeftAlt)}, {GameAction.Roll,new GameBinding(Key.W,true,true)},
                        {GameAction.BuildView,new GameBinding(Key.Tab)}, {GameAction.StaffBoard,new GameBinding(Key.V,shift:true)},
                        {GameAction.RotateHalf,new GameBinding(Key.G)} };
                    var defaults = Defaults();
                    foreach (var pair in old) if (active[pair.Key].Same(pair.Value)) active[pair.Key] = defaults[pair.Key];
                    PlayerPrefs.SetInt(PreferenceKey + ".ControlMigration", 1);
                    PlayerPrefs.SetString(PreferenceKey, JsonUtility.ToJson(new SaveData { entries = active.Select(e => new Entry { action=e.Key, binding=e.Value }).ToArray() }));
                    PlayerPrefs.Save();
                }
                // Migrate the old default pair while retaining custom bindings.
                if (PlayerPrefs.GetInt(PreferenceKey + ".InventoryMigration", 0) == 0)
                {
                    if (data?.entries != null && active[GameAction.Inventory].Same(new GameBinding(Key.I)) && active[GameAction.StowItem].Same(new GameBinding(Key.B)))
                    { active[GameAction.Inventory] = new GameBinding(Key.B); active[GameAction.StowItem] = new GameBinding(Key.I); }
                    PlayerPrefs.SetInt(PreferenceKey + ".InventoryMigration", 1);
                    PlayerPrefs.SetString(PreferenceKey, JsonUtility.ToJson(new SaveData { entries = active.Select(e => new Entry { action=e.Key, binding=e.Value }).ToArray() }));
                    PlayerPrefs.Save();
                }
                if (PlayerPrefs.GetInt(PreferenceKey + ".StowQMigration", 0) == 0)
                {
                    if (active[GameAction.StowItem].Same(new GameBinding(Key.I))) active[GameAction.StowItem] = new GameBinding(Key.Q);
                    PlayerPrefs.SetInt(PreferenceKey + ".StowQMigration", 1);
                    PlayerPrefs.SetString(PreferenceKey, JsonUtility.ToJson(new SaveData { entries = active.Select(e => new Entry { action=e.Key, binding=e.Value }).ToArray() }));
                    PlayerPrefs.Save();
                }
                if (PlayerPrefs.GetInt(PreferenceKey + ".PickupActionMigration", 0) == 0)
                {
                    if (active[GameAction.ContextAction].Same(new GameBinding(Key.F))) active[GameAction.ContextAction] = new GameBinding(Key.Y);
                    if (active[GameAction.UseBicycle].Same(new GameBinding(Key.F))) active[GameAction.UseBicycle] = new GameBinding(Key.N);
                    active[GameAction.PickupNearby] = new GameBinding(Key.F);
                    PlayerPrefs.SetInt(PreferenceKey + ".PickupActionMigration", 1);
                    PlayerPrefs.SetString(PreferenceKey, JsonUtility.ToJson(new SaveData { entries = active.Select(e => new Entry { action=e.Key, binding=e.Value }).ToArray() }));
                    PlayerPrefs.Save();
                }
            }
            catch (Exception) { /* Keep defaults if an older or invalid setting is found. */ }
        }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetSession() { active = null; consumedFrame = -1; }
        public static bool Valid(GameBinding b) => Enum.IsDefined(typeof(Key), b.key) && b.key != Key.Enter && b.key != Key.NumpadEnter && b.mouse >= 0 && b.mouse <= 2 && (b.key != Key.None || b.mouse != 0);
        public static Dictionary<GameAction, GameBinding> Snapshot() { EnsureLoaded(); return new Dictionary<GameAction, GameBinding>(active); }
        public static void Save(Dictionary<GameAction, GameBinding> bindings)
        {
            if (Names.Keys.Any(a => !bindings.ContainsKey(a) || !Valid(bindings[a]))) throw new ArgumentException("Có phím không hợp lệ.");
            active = new Dictionary<GameAction, GameBinding>(bindings);
            PlayerPrefs.SetInt(PreferenceKey + ".ControlMigration", 1);
            PlayerPrefs.SetInt(PreferenceKey + ".InventoryMigration", 1);
            PlayerPrefs.SetInt(PreferenceKey + ".StowQMigration", 1);
            PlayerPrefs.SetInt(PreferenceKey + ".PickupActionMigration", 1);
            PlayerPrefs.SetString(PreferenceKey, JsonUtility.ToJson(new SaveData { entries = active.Select(e => new Entry { action=e.Key, binding=e.Value }).ToArray() }));
            PlayerPrefs.Save();
        }
        public static string Label(GameAction action) { EnsureLoaded(); return active[action].ToString(); }
        // Existing context prompts are authored with the default controls. Translate once per prompt,
        // so the labels continue to match the player's saved settings.
        static readonly Dictionary<string, GameAction> HintActions = new Dictionary<string, GameAction>(StringComparer.OrdinalIgnoreCase)
        {
            {"Shift + C",GameAction.Roll},{"Shift + W + chuột trái",GameAction.Push},
            {"Shift + Tab",GameAction.BuildMenu},{"Shift + V",GameAction.StaffBoard},{"Shift + F",GameAction.Sleep},
            {"Chuột trái",GameAction.Primary},{"Chuột phải",GameAction.Secondary},
            {"W",GameAction.Forward},{"S",GameAction.Backward},{"A",GameAction.Left},{"D",GameAction.Right},
            {"C",GameAction.Crawl},{"Shift",GameAction.Run},
            {"E",GameAction.Interact},{"F",GameAction.PickupNearby},{"Y",GameAction.ContextAction},{"F3",GameAction.BuildView},{"TAB",GameAction.StaffBoard},
            {"R",GameAction.RotateCW},{"T",GameAction.RotateCCW},{"H",GameAction.RotateHalf},{"G",GameAction.DropItem},{"V",GameAction.Voice},
            {"O",GameAction.ToggleShop},{"X",GameAction.Demolish},{"Z",GameAction.Undo},{"Esc",GameAction.Cancel},
            {"PgUp",GameAction.GainUp},{"PgDn",GameAction.GainDown}
        };
        static readonly Regex HintPattern = new Regex(@"(?<![\p{L}\p{N}_])(?:" + string.Join("|", HintActions.Keys.OrderByDescending(k=>k.Length).Select(Regex.Escape)) + @")(?![\p{L}\p{N}_])", RegexOptions.IgnoreCase);
        public static string FormatHint(string text) => string.IsNullOrEmpty(text) ? text : HintPattern.Replace(text, m => Label(HintActions[m.Value]));
        static bool Extra(GameAction a) => a <= GameAction.Narrow || a == GameAction.Primary || a == GameAction.Secondary;
        public static void Consume(GameAction a) { EnsureLoaded(); consumed = active[a]; consumedFrame = Time.frameCount; }
        static bool Consumed(GameAction a) => consumedFrame == Time.frameCount && active[a].Same(consumed);
        public static bool Held(GameAction a) { EnsureLoaded(); return !ControlsMenu.BlocksGameplay && !Consumed(a) && (MobileControls.Current && MobileControls.Current.Held(a) || active[a].Held(Extra(a))); }
        public static bool Pressed(GameAction a) { EnsureLoaded(); return !ControlsMenu.BlocksGameplay && !Consumed(a) && (MobileControls.Current && MobileControls.Current.Pressed(a) || active[a].Pressed(Extra(a))); }
        public static bool Released(GameAction a) { EnsureLoaded(); return !ControlsMenu.BlocksGameplay && (MobileControls.Current && MobileControls.Current.Released(a) || active[a].Released()); }
        public static Vector2 Movement
        {
            get
            {
                Vector2 best = new Vector2((Held(GameAction.Right)?1:0)-(Held(GameAction.Left)?1:0),
                    (Held(GameAction.Forward)?1:0)-(Held(GameAction.Backward)?1:0));
                var keyboard = Keyboard.current;
                if (keyboard != null)
                {
                    Vector2 arrows = new Vector2((keyboard.rightArrowKey.isPressed?1:0)-(keyboard.leftArrowKey.isPressed?1:0),
                        (keyboard.upArrowKey.isPressed?1:0)-(keyboard.downArrowKey.isPressed?1:0));
                    if (arrows.sqrMagnitude > best.sqrMagnitude) best = arrows;
                }
                var gamepad = Gamepad.current;
                if (gamepad != null)
                {
                    Vector2 stick = gamepad.leftStick.ReadValue();
                    Vector2 dpad = gamepad.dpad.ReadValue();
                    if (dpad.sqrMagnitude > stick.sqrMagnitude) stick = dpad;
                    if (stick.sqrMagnitude > best.sqrMagnitude) best = stick;
                }
                var joystick = Joystick.current;
                if (MobileControls.Current && MobileControls.Current.Movement.sqrMagnitude > best.sqrMagnitude)
                    best = MobileControls.Current.Movement;
                if (joystick != null)
                {
                    Vector2 stick = joystick.stick.ReadValue();
                    if (stick.sqrMagnitude > best.sqrMagnitude) best = stick;
                }
                return Vector2.ClampMagnitude(best, 1f);
            }
        }
    }
}
