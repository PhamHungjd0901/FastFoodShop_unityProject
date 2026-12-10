using UnityEngine;
using TMPro;

namespace FastFoodPrototype
{
    public sealed class PrototypeHUD : MonoBehaviour
    {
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
            notification = message;
            notificationUntil = Time.unscaledTime + 5f;
            feedback=message;feedbackUntil=Time.unscaledTime+3.5f;
        }

        // NPC chatter remains available to the legacy HUD and staff board without
        // replacing the player's short, actionable feedback in the minimal HUD.
        public void NotifyBackground(string message){notification=message;notificationUntil=Time.unscaledTime+5f;}
        public void DismissFeedback(){feedbackUntil=0;}

        public void ClearNotification() => notificationUntil = 0f;

        private void LateUpdate()
        {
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
    }
}
