using UnityEngine;
using TMPro;
using System;
using System.Collections.Generic;

namespace FastFoodPrototype
{
    public sealed class PrototypeHUD : MonoBehaviour
    {
        sealed class Toast
        {
            public string title, message;
            public float queuedAt, began, endsAt;
        }

        const int MaxVisibleToasts = 3;
        const int MaxQueuedToasts = 3;
        const float ToastDuration = 3.2f;
        const float ToastFade = .24f;
        static readonly Color ToastBackground = new Color(.035f, .055f, .075f, .9f);
        static readonly Color ToastAccent = new Color(.23f, .78f, .7f, 1f);
        readonly List<Toast> queuedToasts = new List<Toast>();
        readonly List<Toast> visibleToasts = new List<Toast>();
        GUIStyle toastPanelStyle, toastTitleStyle, toastMessageStyle;
        Texture2D roundedToastTexture;

        public CameraModeManager modes;
        public PlayerInteraction interaction;
        public CookingStation grill;
        public BurgerWorkflow burgerWorkflow;
        public KitchenCarry carry;
        public ShopManagement shop;
        public GridPlacement placement;
        public PurchasingComputer computer;
        public TMP_Text managementText;
        public TMP_Text heldText;
        public TMP_Text modeText;
        public TMP_Text objectiveText;
        public TMP_Text promptText;
        public TMP_Text cookingText;
        public GameObject crosshair;
        public UnityEngine.UI.Image progressFill;
        private string notification;
        private float notificationUntil;
        string feedback;
        float feedbackUntil;
        public string ActiveFeedback => Time.unscaledTime < feedbackUntil ? feedback : null;

        public void Notify(string message)
        {
            notificationUntil = 0f;
            feedback = message;
            feedbackUntil = Time.unscaledTime + 3.5f;
            QueueToast(message);
        }

        // NPC chatter remains available to the legacy HUD and staff board without
        // replacing the player's short, actionable feedback in the minimal HUD.
        public void NotifyBackground(string message){notification=message;notificationUntil=Time.unscaledTime+5f;}
        public void DismissFeedback(){feedbackUntil=0;}

        public void ClearNotification() => notificationUntil = 0f;

        private void LateUpdate()
        {
            UpdateToasts();
            bool build = modes.IsBuildMode;
            bool locked = Cursor.lockState == CursorLockMode.Locked;
            if (managementText && shop) managementText.text = $"{(shop.IsOpen ? "MỞ QUÁN" : "ĐÓNG QUÁN")}   ·   ${shop.Money:N0}\nO đổi trạng thái · Giữ {GameBindings.Label(GameAction.ContextAction)} {(placement ? placement.holdSeconds : 2):0}s để dời đồ";
            modeText.text = build ? "02 / TỔNG QUAN QUÁN\nF3  Quay về góc nhìn thứ nhất" : "01 / GÓC NHÌN THỨ NHẤT\nF3  Xem quán từ trên xuống";
            crosshair.SetActive(!build && locked);
            var third = interaction ? interaction.GetComponent<IUHThirdPerson>() : null;
            if (third) modeText.text = build ? "02 / TỔNG QUAN QUÁN\nF3  Quay về nhân vật" : "01 / GÓC NHÌN THỨ BA\nF3  Xem quán từ trên xuống";
            if (burgerWorkflow)
            {
                objectiveText.text = burgerWorkflow.Objective;
                cookingText.text = burgerWorkflow.CookingDescription;
                progressFill.fillAmount = burgerWorkflow.Step == BurgerStep.FirstSide || burgerWorkflow.Step == BurgerStep.SecondSide ? burgerWorkflow.SideProgress
                    : burgerWorkflow.Step == BurgerStep.FlipRequired || burgerWorkflow.Step == BurgerStep.Cooked ? 1f : 0f;
                if (heldText) heldText.text = carry && carry.Held ? "ĐANG CẦM: " + carry.Held.Status + "  /  " + GameBindings.Label(GameAction.DropItem) + " thả" : burgerWorkflow.HeldDescription;
                if (carry && (carry.Held || interaction.Target is StockSlot || interaction.Target is KitchenFridge || interaction.Target is KitchenAppliance))
                    objectiveText.text = "KHO & SƠ CHẾ\nE lấy / đặt đồ · " + GameBindings.Label(GameAction.DropItem) + " thả\nTủ lạnh: thịt, rau, sữa; tủ đông: kem.\nKệ khô: bánh, gia vị; kệ dụng cụ: chén, đĩa.";
            }
            else
            {
            objectiveText.text = grill.CompletedBatches > 0 ? "THỬ NGHIỆM HOÀN THÀNH\nBạn đã nướng và lấy burger. Có thể thử lại!"
                : grill.State == CookingStation.CookingState.Ready ? "03 / LẤY THÀNH PHẨM\nNhìn vào bếp nướng rồi nhấn E để lấy burger."
                : grill.State == CookingStation.CookingState.Cooking ? "02 / CHỜ BẾP NƯỚNG\nBurger sẽ hoàn thành sau 5 giây."
                : "01 / THỬ CHẾ BIẾN\nTới bếp nướng, nhìn vào bếp và nhấn E.";
            progressFill.fillAmount = grill.Progress;
            cookingText.text = grill.State == CookingStation.CookingState.Cooking ? $"BẾP NƯỚNG   {Mathf.RoundToInt(grill.Progress * 100f)}%"
                : grill.State == CookingStation.CookingState.Ready ? "BURGER ĐÃ XONG · Nhấn E để lấy"
                : $"BẾP SẴN SÀNG   /   ĐÃ THỬ {grill.CompletedBatches} MẺ";
            }
            promptText.text = build ? "TAB · Quay về bếp để tiếp tục chế biến"
                : !locked ? "CHUỘT ĐÃ MỞ KHÓA · Nhấp trái vào Game để tiếp tục"
                : Time.unscaledTime < notificationUntil ? notification
                : interaction.Target ? interaction.Target.stationName + "\n" + interaction.Target.Prompt
                : "Nhìn vào thiết bị trong phạm vi 3 m để tương tác";
            if (placement && (placement.IsPlacing || placement.HoldProgress > 0))
            {
                promptText.text = placement.Hint;
                if (!placement.IsPlacing) progressFill.fillAmount = placement.HoldProgress;
            }
            else if (placement && placement.Target && !build && locked && Time.unscaledTime >= notificationUntil) promptText.text += "\n" + placement.Hint;
            if (computer && computer.IsVisible) crosshair.SetActive(false);
            if (third && !build && locked && !(computer && computer.IsVisible))
            {
                if (third.HasHandTool && heldText) heldText.text = third.equippedFlashlight ? "ĐANG CẦM: Đèn pin" : "ĐANG CẦM: Cuốc";
                if (Time.unscaledTime >= notificationUntil)
                {
                    string hint = third.ContextHint;
                    if (!string.IsNullOrEmpty(hint)) promptText.text = hint;
                }
            }
            if(MealService.Current&&MealService.Current.Held!=MealKind.None){heldText.text="ĐANG CẦM: "+(MealService.Current.Held==MealKind.Fries?"Khoai chiên":"Nước uống");objectiveText.text="GIAO MÓN\nE tại đúng mâm order để đặt món.\nĐủ tất cả món trên phiếu thì khách mới thanh toán.";}
        }

        void QueueToast(string value)
        {
            if (string.IsNullOrWhiteSpace(value)) return;
            string message = CompactToast(value);
            float now = Time.unscaledTime;
            Toast last = queuedToasts.Count > 0 ? queuedToasts[queuedToasts.Count - 1]
                : visibleToasts.Count > 0 ? visibleToasts[visibleToasts.Count - 1] : null;
            if (last != null && last.message == message && now - last.queuedAt < .4f) return;

            if (queuedToasts.Count >= MaxQueuedToasts) queuedToasts.RemoveAt(0);
            queuedToasts.Add(new Toast { title = ToastTitle(message), message = message, queuedAt = now });
        }

        void UpdateToasts()
        {
            float now = Time.unscaledTime;
            for (int i = visibleToasts.Count - 1; i >= 0; i--)
                if (now >= visibleToasts[i].endsAt) visibleToasts.RemoveAt(i);
            while (visibleToasts.Count < MaxVisibleToasts && queuedToasts.Count > 0)
            {
                var toast = queuedToasts[0];
                queuedToasts.RemoveAt(0);
                toast.began = now;
                toast.endsAt = now + ToastDuration;
                visibleToasts.Add(toast);
            }
        }

        void OnGUI()
        {
            if (visibleToasts.Count == 0) return;
            EnsureToastStyles();

            float width = Mathf.Max(1f, Mathf.Min(316f, Screen.width - 28f));
            const float height = 68f, spacing = 8f, margin = 16f;
            float x = Mathf.Max(8f, Screen.width - width - margin);
            var previousColor = GUI.color;
            int shown = 0;
            for (int i = visibleToasts.Count - 1; i >= 0; i--)
            {
                var toast = visibleToasts[i];
                float age = Time.unscaledTime - toast.began;
                float fadeIn = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(age / ToastFade));
                float fadeOut = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((toast.endsAt - Time.unscaledTime) / ToastFade));
                float alpha = fadeIn * fadeOut;
                float slide = (1f - fadeIn) * 16f + (1f - fadeOut) * 6f;
                var rect = new Rect(x + slide, margin + shown * (height + spacing), width, height);

                GUI.color = new Color(ToastBackground.r, ToastBackground.g, ToastBackground.b, ToastBackground.a * alpha);
                GUI.Box(rect, GUIContent.none, toastPanelStyle);
                GUI.color = new Color(ToastAccent.r, ToastAccent.g, ToastAccent.b, ToastAccent.a * alpha);
                GUI.DrawTexture(new Rect(rect.x + 9f, rect.y + 12f, 3f, height - 24f), Texture2D.whiteTexture);
                GUI.color = new Color(1f, 1f, 1f, alpha);
                GUI.Label(new Rect(rect.x + 20f, rect.y + 9f, width - 32f, 17f), toast.title, toastTitleStyle);
                GUI.Label(new Rect(rect.x + 20f, rect.y + 27f, width - 32f, 34f), toast.message, toastMessageStyle);
                shown++;
            }
            GUI.color = previousColor;
        }

        void EnsureToastStyles()
        {
            if (toastPanelStyle != null) return;
            roundedToastTexture = new Texture2D(32, 32, TextureFormat.RGBA32, false) { name = "Notification rounded panel" };
            roundedToastTexture.hideFlags = HideFlags.HideAndDontSave;
            for (int y = 0; y < 32; y++) for (int x = 0; x < 32; x++)
            {
                Vector2 point = new Vector2(x + .5f, y + .5f) - new Vector2(16f, 16f);
                Vector2 q = new Vector2(Mathf.Abs(point.x), Mathf.Abs(point.y)) - new Vector2(9f, 9f);
                float distance = new Vector2(Mathf.Max(q.x, 0f), Mathf.Max(q.y, 0f)).magnitude + Mathf.Min(Mathf.Max(q.x, q.y), 0f) - 7f;
                float alpha = 1f - Mathf.SmoothStep(-.75f, .75f, distance);
                roundedToastTexture.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
            }
            roundedToastTexture.Apply();
            toastPanelStyle = new GUIStyle(GUIStyle.none);
            toastPanelStyle.normal.background = roundedToastTexture;
            toastPanelStyle.border = new RectOffset(8, 8, 8, 8);
            toastTitleStyle = new GUIStyle(GUIStyle.none) { fontSize = 11, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleLeft };
            toastTitleStyle.normal.textColor = new Color(.45f, .88f, .8f);
            toastMessageStyle = new GUIStyle(GUIStyle.none) { fontSize = 14, wordWrap = true, alignment = TextAnchor.UpperLeft };
            toastMessageStyle.normal.textColor = new Color(.94f, .96f, .98f);
        }

        static string CompactToast(string value)
        {
            value = value.Replace('\n', ' ').Trim();
            while (value.Contains("  ")) value = value.Replace("  ", " ");
            return value.Length > 72 ? value.Substring(0, 69).TrimEnd() + "…" : value;
        }

        static string ToastTitle(string message)
        {
            if (message.StartsWith("Đã ", StringComparison.OrdinalIgnoreCase) ||
                message.IndexOf("hoàn thành", StringComparison.OrdinalIgnoreCase) >= 0 ||
                message.IndexOf("đã xong", StringComparison.OrdinalIgnoreCase) >= 0) return "HOÀN THÀNH";
            if (message.IndexOf("thiếu", StringComparison.OrdinalIgnoreCase) >= 0 ||
                message.IndexOf("không", StringComparison.OrdinalIgnoreCase) >= 0 ||
                message.IndexOf("chưa", StringComparison.OrdinalIgnoreCase) >= 0 ||
                message.IndexOf("đầy", StringComparison.OrdinalIgnoreCase) >= 0) return "LƯU Ý";
            return "THÔNG BÁO";
        }

        void OnDestroy()
        {
            if (!roundedToastTexture) return;
            if (Application.isPlaying) Destroy(roundedToastTexture);
            else DestroyImmediate(roundedToastTexture);
        }
    }
}
