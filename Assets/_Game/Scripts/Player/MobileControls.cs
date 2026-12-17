using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.UI;

namespace FastFoodPrototype
{
    [DefaultExecutionOrder(-1900)]
    public sealed class MobileControls : MonoBehaviour
    {
        public static MobileControls Current { get; private set; }
        public Vector2 Movement { get; private set; }
        public Vector2 Look { get; private set; }
        readonly HashSet<GameAction> held = new HashSet<GameAction>();
        readonly Dictionary<GameAction, int> pressed = new Dictionary<GameAction, int>();
        readonly Dictionary<GameAction, int> released = new Dictionary<GameAction, int>();
        GameObject gameplay, extra;
        RectTransform safeArea, stick;
        Vector2 lookPending;
        Keyboard keyboard;
        bool ownsKeyboard, backRequested;
        int stickPointer = int.MinValue, lookPointer = int.MinValue;
        Vector2 stickOrigin;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Install()
        {
            if (Application.platform == RuntimePlatform.Android && !Current)
                new GameObject("Điều khiển cảm ứng").AddComponent<MobileControls>();
        }

        void Awake()
        {
            Current = this;
            DontDestroyOnLoad(gameObject);
            keyboard = Keyboard.current;
            if (keyboard == null) { keyboard = InputSystem.AddDevice<Keyboard>(); ownsKeyboard = true; }
            InputSystem.onBeforeUpdate += QueueBackKey;
            Application.targetFrameRate = 30;
            QualitySettings.vSyncCount = 0;
            QualitySettings.shadowDistance = Mathf.Min(QualitySettings.shadowDistance, 25);
            if (Screen.width > 1600)
                Screen.SetResolution(1600, Mathf.RoundToInt(1600f * Screen.height / Screen.width), true);
            Build();
        }

        public bool Held(GameAction action) => held.Contains(action);
        public bool Pressed(GameAction action) => pressed.TryGetValue(action, out int frame) && frame == Time.frameCount;
        public bool Released(GameAction action) => released.TryGetValue(action, out int frame) && frame == Time.frameCount;
        void Set(GameAction action, bool down)
        {
            if (down) { held.Add(action); pressed[action] = Time.frameCount + 1; }
            else { held.Remove(action); released[action] = Time.frameCount + 1; }
        }
        void QueueBackKey()
        {
            if (!ownsKeyboard) return;
            InputSystem.QueueStateEvent(keyboard, backRequested ? new KeyboardState(Key.Escape) : new KeyboardState());
            backRequested = false;
        }
        void Update()
        {
            var day = ShopDay.Current;
            bool visible = day && day.ready && !ControlsMenu.BlocksGameplay && !StaffTaskUI.IsModal &&
                !BuildMenuUI.IsOpenNow && !day.computer.IsVisible && day.burger.carry.GetComponent<FPSController>().CanControl;
            if (gameplay.activeSelf != visible)
            {
                gameplay.SetActive(visible);
                ClearInput();
            }
            Look = lookPending;
            lookPending = Vector2.zero;
            var safe = Screen.safeArea;
            safeArea.anchorMin = safe.position / new Vector2(Screen.width, Screen.height);
            safeArea.anchorMax = (safe.position + safe.size) / new Vector2(Screen.width, Screen.height);
        }
        void ClearInput()
        {
            held.Clear(); pressed.Clear(); released.Clear();
            Movement = Look = lookPending = Vector2.zero;
            stickPointer = lookPointer = int.MinValue;
        }
        void OnApplicationFocus(bool focus) { if (!focus) ClearInput(); }
        void OnApplicationPause(bool paused) { if (paused) ClearInput(); }
        void OnDestroy()
        {
            InputSystem.onBeforeUpdate -= QueueBackKey;
            if (ownsKeyboard && keyboard != null && keyboard.added) InputSystem.RemoveDevice(keyboard);
            if (Current == this) Current = null;
        }

        RectTransform Rect(string name, Transform parent, Vector2 anchor, Vector2 position, Vector2 size)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = anchor;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            return rect;
        }
        void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }
        void Events(GameObject target, EventTriggerType type, UnityEngine.Events.UnityAction<BaseEventData> action)
        {
            var trigger = target.GetComponent<EventTrigger>() ?? target.AddComponent<EventTrigger>();
            var entry = new EventTrigger.Entry { eventID = type };
            entry.callback.AddListener(action);
            trigger.triggers.Add(entry);
        }
        RectTransform Button(string label, Transform parent, Vector2 position, Vector2 size, System.Action down, System.Action up = null)
        {
            var rect = Rect(label, parent, Vector2.one, position, size);
            rect.gameObject.AddComponent<Image>().color = new Color(.07f, .17f, .2f, .8f);
            var textRect = Rect("Nhãn", rect, Vector2.zero, Vector2.zero, size);
            Stretch(textRect);
            var text = textRect.gameObject.AddComponent<TextMeshProUGUI>();
            text.font = TMP_Settings.defaultFontAsset; text.fontSize = 19;
            text.text = label; text.alignment = TextAlignmentOptions.Center; text.raycastTarget = false;
            Events(rect.gameObject, EventTriggerType.PointerDown, _ => down());
            Events(rect.gameObject, EventTriggerType.PointerUp, _ => up?.Invoke());
            Events(rect.gameObject, EventTriggerType.PointerExit, _ => up?.Invoke());
            return rect;
        }
        void Action(string label, GameAction action, Vector2 position, Transform parent)
        {
            Button(label, parent, position, new Vector2(112, 52), () => Set(action, true), () => Set(action, false));
        }
        void Build()
        {
            var canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 32010;
            var scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280, 720); scaler.matchWidthOrHeight = 1;
            gameObject.AddComponent<GraphicRaycaster>();
            safeArea = Rect("Vùng an toàn", transform, Vector2.zero, Vector2.zero, Vector2.zero); Stretch(safeArea);
            gameplay = Rect("Chơi", safeArea, Vector2.zero, Vector2.zero, Vector2.zero).gameObject;
            Stretch((RectTransform)gameplay.transform);
            var look = Rect("Vuốt nhìn", gameplay.transform, Vector2.zero, Vector2.zero, Vector2.zero);
            look.anchorMin = new Vector2(.35f, .18f); look.anchorMax = new Vector2(1, .8f);
            look.offsetMin = look.offsetMax = Vector2.zero;
            look.gameObject.AddComponent<Image>().color = Color.clear;
            Events(look.gameObject, EventTriggerType.PointerDown, e => { if (lookPointer == int.MinValue) lookPointer = ((PointerEventData)e).pointerId; });
            Events(look.gameObject, EventTriggerType.Drag, e =>
            {
                var pointer = (PointerEventData)e;
                if (pointer.pointerId == lookPointer) lookPending += pointer.delta * (720f / Screen.height);
            });
            Events(look.gameObject, EventTriggerType.PointerUp, e => { if (((PointerEventData)e).pointerId == lookPointer) lookPointer = int.MinValue; });
            Events(look.gameObject, EventTriggerType.InitializePotentialDrag, e => ((PointerEventData)e).useDragThreshold = false);
            stick = Rect("Di chuyển", gameplay.transform, Vector2.zero, new Vector2(130, 135), new Vector2(180, 180));
            stick.gameObject.AddComponent<Image>().color = new Color(.15f, .3f, .34f, .5f);
            Events(stick.gameObject, EventTriggerType.PointerDown, e =>
            {
                var pointer = (PointerEventData)e;
                if (stickPointer != int.MinValue) return;
                stickPointer = pointer.pointerId; stickOrigin = pointer.position;
            });
            Events(stick.gameObject, EventTriggerType.Drag, e =>
            {
                var pointer = (PointerEventData)e;
                if (pointer.pointerId == stickPointer)
                    Movement = Vector2.ClampMagnitude((pointer.position - stickOrigin) * (720f / Screen.height) / 65, 1);
            });
            Events(stick.gameObject, EventTriggerType.PointerUp, e =>
            { if (((PointerEventData)e).pointerId == stickPointer) { Movement = Vector2.zero; stickPointer = int.MinValue; } });
            Events(stick.gameObject, EventTriggerType.InitializePotentialDrag, e => ((PointerEventData)e).useDragThreshold = false);

            var actions = Rect("Thao tác", gameplay.transform, new Vector2(1, 0), new Vector2(-195, 130), new Vector2(360, 180));
            Action("Tương tác E", GameAction.Interact, new Vector2(-60,-30), actions);
            Action("Dùng", GameAction.Primary, new Vector2(-180,-30), actions);
            Action("Đặt / gỡ", GameAction.Secondary, new Vector2(-300,-30), actions);
            Action("Cầm / sửa", GameAction.ContextAction, new Vector2(-60,-90), actions);
            Action("Nhặt", GameAction.PickupNearby, new Vector2(-180,-90), actions);
            Action("Chạy", GameAction.Run, new Vector2(-300,-90), actions);
            Action("Ngủ", GameAction.Sleep, new Vector2(-60,-150), actions);
            Action("Túi đồ", GameAction.Inventory, new Vector2(-180,-150), actions);
            Button("Thêm", actions, new Vector2(-300,-150), new Vector2(112,52), () => extra.SetActive(!extra.activeSelf));
            extra = Rect("Thao tác thêm", gameplay.transform, new Vector2(.5f,.5f), Vector2.zero, new Vector2(660,310)).gameObject;
            var options = new[] { GameAction.ToggleShop, GameAction.StaffBoard, GameAction.StockOverview, GameAction.StowItem,
                GameAction.DropItem, GameAction.Drink, GameAction.Map, GameAction.UseBicycle, GameAction.BuildView,
                GameAction.BuildMenu, GameAction.RotateCW, GameAction.RotateCCW, GameAction.Demolish, GameAction.Undo,
                GameAction.Crawl, GameAction.Roll, GameAction.Push, GameAction.Voice };
            var labels = new[] { "Đóng/mở", "Nhân viên", "Kho", "Cất đồ", "Thả đồ", "Uống", "Bản đồ", "Xe đạp",
                "Góc nhìn", "Xây dựng", "Xoay +", "Xoay -", "Tháo dỡ", "Hoàn tác", "Bò", "Lộn", "Đẩy", "Nói" };
            for (int i = 0; i < options.Length; i++)
                Action(labels[i], options[i], new Vector2(-60 - (i%5)*120, -30 - (i/5)*60), extra.transform);
            extra.SetActive(false);
            Button("Menu / Về", safeArea, new Vector2(-80,-36), new Vector2(140,52), () =>
            {
                backRequested = true;
            }, () => Set(GameAction.Cancel, false));
        }
    }
}
