using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using UnityEngine.EventSystems;

namespace FastFoodPrototype
{
    [DefaultExecutionOrder(-1000)]
    public sealed class ControlsMenu : MonoBehaviour
    {
        public static ControlsMenu Current { get; private set; }
        public static bool IsOpen => Current && Current.panel && Current.panel.activeSelf;
        static int closedFrame = -10;
        public static bool BlocksGameplay => GameMenuUI.IsOpen || IsOpen || PlayerInventory.IsOpen || CityDialogueUI.IsOpen || IngredientStockUI.BlocksGameplay || Time.frameCount <= closedFrame + 1;
        public FPSController player;
        public TMP_FontAsset font;
        GameObject panel;
        GameObject settingsLauncher;
        TMP_Text status;
        TMP_Text musicLabel, musicMuteLabel;
        Button musicMuteButton;
        readonly Dictionary<GameAction, TMP_Text> buttons = new Dictionary<GameAction, TMP_Text>();
        Dictionary<GameAction, GameBinding> draft;
        GameAction? listening;
        Key modifier;
        int captureAfter;
        bool previousControl, previousCursor;
        CursorLockMode previousLock;
        float previousTimeScale;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetSession() { Current = null; closedFrame = -10; }

        public static void BlockClosingInput() => closedFrame = Time.frameCount;

        void Awake()
        {
            Current = this;
            if (!player) player = FindFirstObjectByType<FPSController>();
            if (!font)
            {
                var hud = FindFirstObjectByType<PrototypeHUD>();
                font = hud ? hud.modeText.font : TMP_Settings.defaultFontAsset;
            }
            BuildUI();
        }
        void Update()
        {
            if (settingsLauncher.activeSelf == GameMenuUI.IsOpen) settingsLauncher.SetActive(!GameMenuUI.IsOpen);
            var k = Keyboard.current;
            // Đang gõ chat (nhân viên / người đi đường) thì Enter là "gửi", không phải mở menu phím
            if (k != null && (!GameMenuUI.IsOpen || IsOpen) && !StaffTaskUI.IsModal && (k.enterKey.wasPressedThisFrame || k.numpadEnterKey.wasPressedThisFrame))
            { if (IsOpen) Close(); else Open(); return; }
            if (!IsOpen) return;
            if (!listening.HasValue)
            { if (k != null && k.escapeKey.wasPressedThisFrame) Close(); return; }
            if (Time.frameCount <= captureAfter) return;
            if (k != null)
            {
                foreach (var key in k.allKeys)
                {
                    if (!key.wasPressedThisFrame) continue;
                    if (GameBinding.Modifier(key.keyCode)) { modifier = key.keyCode; continue; }
                    Assign(new GameBinding(key.keyCode, k.ctrlKey.isPressed, k.shiftKey.isPressed, k.altKey.isPressed));
                    return;
                }
                if (modifier != Key.None && !k.ctrlKey.isPressed && !k.shiftKey.isPressed && !k.altKey.isPressed)
                { Assign(new GameBinding(modifier)); return; }
            }
        }
        public void Open()
        {
            if (IsOpen) return;
            if(IngredientStockUI.Current)IngredientStockUI.Current.Close();
            if(PlayerInventory.Current)PlayerInventory.Current.Close();
            if(CityDialogueUI.Current)CityDialogueUI.Current.Close();
            draft = GameBindings.Snapshot(); listening = null;
            previousControl = player && player.CanControl; previousLock = Cursor.lockState; previousCursor = Cursor.visible; previousTimeScale = Time.timeScale;
            foreach (var voice in FindObjectsByType<VietnameseVoice>(FindObjectsSortMode.None)) if (voice.IsRecording) voice.FinishRecording();
            if (player) player.CanControl = false;
            Time.timeScale = 0; Cursor.lockState = CursorLockMode.None; Cursor.visible = true;
            panel.SetActive(true); RefreshRows(); RefreshMusicControls();
            if (EventSystem.current) EventSystem.current.SetSelectedGameObject(null);
            status.text = "Bấm ô phím rồi nhấn phím mới. Giữ Ctrl / Shift / Alt để gán tổ hợp.";
        }
        public void BeginRebind(GameAction action)
        {
            if (!IsOpen) return;
            listening = action; modifier = Key.None; captureAfter = Time.frameCount + 1;
            RefreshRows(); status.text = "Đang chờ phím cho: " + GameBindings.Names[action] + ". Enter để đóng bảng.";
        }
        public void Assign(GameBinding binding)
        {
            if (!listening.HasValue || !GameBindings.Valid(binding)) return;
            var action = listening.Value;
            draft[action] = binding; listening = null;
            string shared = string.Join(", ", draft.Where(e => e.Key != action && e.Value.Same(binding)).Select(e => GameBindings.Names[e.Key]));
            status.text = shared.Length == 0 ? "Đã đổi. Bấm LƯU để áp dụng." : "Phím cũng dùng cho: " + shared + ". Có thể dùng chung theo ngữ cảnh; bấm LƯU để áp dụng.";
            RefreshRows();
        }
        public void SaveChanges()
        {
            if (!IsOpen || listening.HasValue) { if (status) status.text = "Hãy chọn phím trước khi lưu."; return; }
            var movement = new[] { GameAction.Forward, GameAction.Backward, GameAction.Left, GameAction.Right };
            for (int a=0;a<movement.Length;a++) for(int b=a+1;b<movement.Length;b++)
                if (draft[movement[a]].Same(draft[movement[b]])) { status.text = "Các hướng di chuyển cần dùng phím khác nhau. Hãy sửa trước khi lưu."; return; }
            GameBindings.Save(draft);
            status.text = "ĐÃ LƯU · Phím mới sẽ dùng khi đóng bảng. Enter hoặc X để quay lại game.";
        }
        public void RestoreDefaults()
        {
            draft = GameBindings.Defaults(); listening = null; RefreshRows();
            status.text = "Đã chọn phím mặc định. Bấm LƯU để áp dụng.";
        }
        public void Close()
        {
            if (!IsOpen) return;
            listening = null; panel.SetActive(false); closedFrame = Time.frameCount;
            if (EventSystem.current) EventSystem.current.SetSelectedGameObject(null);
            Time.timeScale = previousTimeScale;
            if (player) player.CanControl = previousControl;
            Cursor.lockState = previousLock; Cursor.visible = previousCursor;
            if (player && previousLock == CursorLockMode.Locked) player.LockCursor();
        }
        void OnDisable() { if (Current == this) { Close(); Current = null; } }
        void OnEnable() { Current = this; }
        void RefreshRows()
        {
            foreach(var pair in buttons) pair.Value.text = listening == pair.Key ? "Nhấn phím mới…" : draft[pair.Key].ToString();
        }
        void AdjustMusic(float amount)
        {
            if (RestaurantAudio.Current) RestaurantAudio.Current.SetMusicVolume(RestaurantAudio.Current.MusicVolume + amount);
            RefreshMusicControls();
        }
        void ToggleMusic()
        {
            if (RestaurantAudio.Current) RestaurantAudio.Current.ToggleMusicMute();
            RefreshMusicControls();
        }
        void RefreshMusicControls()
        {
            var audio = RestaurantAudio.Current;
            if (musicLabel) musicLabel.text = audio ? "NHẠC QUÁN · " + Mathf.RoundToInt(audio.MusicVolume * 100) + "%" : "NHẠC QUÁN";
            if (musicMuteLabel) musicMuteLabel.text = audio && audio.MusicMuted ? "BẬT" : "TẮT";
        }
        RectTransform Rect(string name, Transform parent, Vector2 min, Vector2 max, Vector2 offsetMin, Vector2 offsetMax)
        {
            var r = new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();r.SetParent(parent,false);
            r.anchorMin=min;r.anchorMax=max;r.offsetMin=offsetMin;r.offsetMax=offsetMax;return r;
        }
        TMP_Text Text(string name,Transform parent,string value,float size,TextAlignmentOptions align=TextAlignmentOptions.MidlineLeft)
        {
            var r=Rect(name,parent,Vector2.zero,Vector2.one,new Vector2(12,0),new Vector2(-12,0));
            var t=r.gameObject.AddComponent<TextMeshProUGUI>();t.font=font;t.fontSize=size;t.color=new Color(.92f,.95f,1);t.text=value;t.alignment=align;t.raycastTarget=false;return t;
        }
        Button Button(string name,Transform parent,string label,UnityEngine.Events.UnityAction click)
        {
            var r=Rect(name,parent,Vector2.zero,Vector2.one,Vector2.zero,Vector2.zero);
            var image=r.gameObject.AddComponent<Image>();image.color=new Color(.15f,.23f,.32f);
            var b=r.gameObject.AddComponent<Button>();b.targetGraphic=image;b.onClick.AddListener(click);
            b.navigation=new Navigation { mode=Navigation.Mode.None };
            Text("Label",r,label,17,TextAlignmentOptions.Center);return b;
        }
        void BuildUI()
        {
            var canvasObject=new GameObject("Controls overlay",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));canvasObject.transform.SetParent(transform,false);
            var canvas=canvasObject.GetComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceOverlay;canvas.sortingOrder=32000;
            var scaler=canvasObject.GetComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;scaler.referenceResolution=new Vector2(1280,800);scaler.matchWidthOrHeight=.7f;
            var launcher=Rect("Settings launcher",canvasObject.transform,new Vector2(0,1),new Vector2(0,1),new Vector2(16,-54),new Vector2(176,-16));
            settingsLauncher = launcher.gameObject;
            Button("Settings",launcher,"CÀI ĐẶT [Enter]",Open);
            var dim=Rect("Controls panel",canvasObject.transform,Vector2.zero,Vector2.one,Vector2.zero,Vector2.zero);panel=dim.gameObject;
            dim.gameObject.AddComponent<Image>().color=new Color(0,0,0,.78f);
            var box=Rect("Window",dim,new Vector2(.06f,.055f),new Vector2(.94f,.945f),Vector2.zero,Vector2.zero);box.gameObject.AddComponent<Image>().color=new Color(.055f,.075f,.105f,.99f);
            var title=Rect("Title",box,new Vector2(0,1),Vector2.one,new Vector2(18,-55),new Vector2(-80,-10));Text("Title text",title,"ĐIỀU KHIỂN · ENTER ĐỂ ĐÓNG",25);
            var close=Rect("Close",box,Vector2.one,Vector2.one,new Vector2(-62,-53),new Vector2(-16,-13));Button("X",close,"X",Close);
            var note=Rect("Note",box,new Vector2(0,1),Vector2.one,new Vector2(18,-102),new Vector2(-18,-57));Text("Instructions",note,"Chọn phím hiện tại → nhấn phím mới → LƯU. Chưa lưu sẽ được bỏ khi đóng.\n"+GameBindings.Label(GameAction.ToggleCursor)+": hiện / ẩn chuột · Cuộn chuột: gần / xa · Enter mở / đóng bảng.",16);
            var headings=Rect("Columns",box,new Vector2(0,1),Vector2.one,new Vector2(18,-135),new Vector2(-30,-107));
            var h1=Rect("Action column",headings,Vector2.zero,new Vector2(.53f,1),Vector2.zero,Vector2.zero);Text("Action",h1,"CHỨC NĂNG",15);
            var h2=Rect("Default column",headings,new Vector2(.53f,0),new Vector2(.76f,1),Vector2.zero,Vector2.zero);Text("Default",h2,"MẶC ĐỊNH",15);
            var h3=Rect("Current column",headings,new Vector2(.76f,0),Vector2.one,Vector2.zero,Vector2.zero);Text("Current",h3,"PHÍM HIỆN TẠI · BẤM ĐỂ ĐỔI",14);
            var scrollRect=Rect("Scroll",box,Vector2.zero,Vector2.one,new Vector2(18,132),new Vector2(-18,-140));
            var scroll=scrollRect.gameObject.AddComponent<ScrollRect>();scroll.horizontal=false;scroll.movementType=ScrollRect.MovementType.Clamped;scroll.scrollSensitivity=30;
            var viewport=Rect("Viewport",scrollRect,Vector2.zero,Vector2.one,Vector2.zero,new Vector2(-14,0));viewport.gameObject.AddComponent<RectMask2D>();viewport.gameObject.AddComponent<Image>().color=new Color(.08f,.10f,.14f);scroll.viewport=viewport;
            var content=Rect("Content",viewport,new Vector2(0,1),Vector2.one,Vector2.zero,Vector2.zero);content.pivot=new Vector2(.5f,1);content.sizeDelta=new Vector2(0,GameBindings.Names.Count*45);scroll.content=content;
            var defaults=GameBindings.Defaults();int index=0;
            foreach(var pair in GameBindings.Names)
            {
                var row=Rect(pair.Key.ToString(),content,new Vector2(0,1),Vector2.one,new Vector2(0,-(index+1)*45),new Vector2(0,-index*45-3));
                row.gameObject.AddComponent<Image>().color=index%2==0?new Color(.10f,.13f,.18f):new Color(.07f,.09f,.13f);
                var a=Rect("Action",row,Vector2.zero,new Vector2(.53f,1),Vector2.zero,Vector2.zero);Text("Name",a,pair.Value,16);
                var d=Rect("Default",row,new Vector2(.53f,0),new Vector2(.76f,1),Vector2.zero,Vector2.zero);Text("Default key",d,defaults[pair.Key].ToString(),15);
                var cell=Rect("Binding",row,new Vector2(.76f,0),Vector2.one,new Vector2(3,3),new Vector2(-3,-3));
                var action=pair.Key;var button=Button("Change",cell,"",()=>BeginRebind(action));buttons[action]=button.GetComponentInChildren<TMP_Text>();index++;
            }
            var bar=Rect("Scrollbar",scrollRect,new Vector2(1,0),Vector2.one,new Vector2(-10,0),Vector2.zero);bar.gameObject.AddComponent<Image>().color=new Color(.10f,.14f,.19f);
            var handle=Rect("Handle",bar,Vector2.zero,Vector2.one,Vector2.zero,Vector2.zero);handle.gameObject.AddComponent<Image>().color=new Color(.4f,.53f,.66f);
            var sb=bar.gameObject.AddComponent<Scrollbar>();sb.handleRect=handle;sb.targetGraphic=handle.GetComponent<Image>();sb.direction=Scrollbar.Direction.BottomToTop;scroll.verticalScrollbar=sb;
            var statusRect=Rect("Status",box,Vector2.zero,new Vector2(1,0),new Vector2(18,68),new Vector2(-18,124));status=Text("Message",statusRect,"",16);
            var resetRect=Rect("Defaults",box,Vector2.zero,Vector2.zero,new Vector2(24,18),new Vector2(230,58));Button("Reset",resetRect,"KHÔI PHỤC MẶC ĐỊNH",RestoreDefaults);
            var saveRect=Rect("Save",box,new Vector2(1,0),new Vector2(1,0),new Vector2(-190,18),new Vector2(-24,58));Button("Save",saveRect,"LƯU",SaveChanges);
            var audioRect=Rect("Restaurant music controls",box,new Vector2(.26f,0),new Vector2(.75f,0),new Vector2(0,18),new Vector2(0,58));
            var musicName=Rect("Music volume",audioRect,Vector2.zero,new Vector2(.42f,1),Vector2.zero,Vector2.zero);musicLabel=Text("Music label",musicName,"NHẠC QUÁN",14,TextAlignmentOptions.Center);
            var lower=Rect("Lower music",audioRect,new Vector2(.43f,0),new Vector2(.58f,1),Vector2.zero,Vector2.zero);Button("Music minus",lower,"−",()=>AdjustMusic(-.05f));
            var raise=Rect("Raise music",audioRect,new Vector2(.59f,0),new Vector2(.74f,1),Vector2.zero,Vector2.zero);Button("Music plus",raise,"+",()=>AdjustMusic(.05f));
            var mute=Rect("Mute music",audioRect,new Vector2(.76f,0),Vector2.one,Vector2.zero,Vector2.zero);musicMuteButton=Button("Music mute",mute,"TẮT",ToggleMusic);musicMuteLabel=musicMuteButton.GetComponentInChildren<TMP_Text>();
            panel.SetActive(false);
        }
    }
}
