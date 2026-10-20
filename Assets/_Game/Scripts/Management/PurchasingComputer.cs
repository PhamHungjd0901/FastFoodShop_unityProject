using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

namespace FastFoodPrototype
{
    public sealed class PurchasingComputer : KitchenStation
    {
        public ShopManagement shop;
        public ShopCatalog catalogue;
        public TruckDelivery delivery;
        public CameraModeManager modes;
        public GridPlacement placement;
        public KitchenCarry carry;
        public GameObject panel;
        public GameObject gameplayHUD, statusPanel;
        public TMP_Text walletText, cartText, deliveryText, messageText, stateText;
        public TMP_Text[] quantityTexts;
        public UnityEngine.UI.Button[] addButtons, removeButtons;
        public UnityEngine.UI.Button checkoutButton, clearButton, closeButton, toggleButton;
        public bool IsVisible { get; private set; }
        public int[] Cart { get; private set; }
        public override string Prompt => "[E] Dùng máy tính · Mua nguyên liệu và thiết bị";
        private void Awake()
        {
            Cart = new int[catalogue.products.Length];
            for (int i = 0; i < addButtons.Length; i++) { int n = i; addButtons[i].onClick.AddListener(() => Add(n)); removeButtons[i].onClick.AddListener(() => Remove(n)); }
            checkoutButton.onClick.AddListener(Checkout); clearButton.onClick.AddListener(Clear); closeButton.onClick.AddListener(Close); toggleButton.onClick.AddListener(() => shop.ToggleOpen());
            panel.SetActive(false);
        }
        public override void Interact()
        {
            if (placement.IsPlacing || !carry.HandsFree) { shop.hud.Notify("Đặt đồ đang cầm xuống trước khi dùng PC."); return; }
            IsVisible = true; panel.SetActive(true); if(gameplayHUD)gameplayHUD.SetActive(false); if(statusPanel)statusPanel.SetActive(false); modes.playerController.CanControl = false; modes.playerController.UnlockCursor(); messageText.text = "Chọn hàng, kiểm tra tổng tiền rồi nhấn ĐẶT HÀNG."; Refresh();
        }
        public void Close() { IsVisible = false; panel.SetActive(false); if(gameplayHUD)gameplayHUD.SetActive(true); if(statusPanel)statusPanel.SetActive(true); modes.playerController.CanControl = !modes.IsBuildMode; if (!modes.IsBuildMode) modes.playerController.LockCursor(); }
        public void Add(int index) { if (index < 0 || index >= Cart.Length || Cart[index] >= 3 || Cart.Sum() >= 8) { messageText.text = "Tối đa 8 món/chuyến, 3 món mỗi loại."; return; } Cart[index]++; Refresh(); }
        public void Remove(int index) { if (index >= 0 && index < Cart.Length && Cart[index] > 0) Cart[index]--; Refresh(); }
        public void Clear() { System.Array.Clear(Cart, 0, Cart.Length); Refresh(); }
        public void Checkout() { if (delivery.TryOrder(Cart, out string message)) Clear(); messageText.text = message; Refresh(); }
        private void Update() { if (!IsVisible) return; if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame) Close(); else Refresh(); }
        private void Refresh()
        {
            int total = 0; for (int i = 0; i < Cart.Length; i++) { total += Cart[i] * catalogue.products[i].price; quantityTexts[i].text = Cart[i].ToString(); addButtons[i].interactable = Cart[i] < 3 && Cart.Sum() < 8; removeButtons[i].interactable = Cart[i] > 0; }
            walletText.text = $"SỐ DƯ   ${shop.Money:N0}"; cartText.text = $"{Cart.Sum()} / 8 MÓN     ·     TỔNG ${total:N0}"; deliveryText.text = delivery.Status;
            stateText.text = shop.IsOpen ? "ĐANG MỞ QUÁN · Bấm để đóng" : "ĐANG ĐÓNG QUÁN · Bấm để mở"; checkoutButton.interactable = total > 0 && !delivery.IsBusy;
        }
    }
}
