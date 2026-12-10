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
        public TMP_Text pageText;
        public int page;
        public bool IsVisible { get; private set; }
        public int[] Cart { get; private set; }
        int[] view; // giỏ hàng chỉ hiện nguyên liệu; thiết bị mua ở tab THIẾT BỊ QUÁN (ComputerStore)
        int View(int k) => k >= 0 && k < view.Length ? view[k] : -1;
        public void RestoreCart(int[] values) { if(Cart==null)return; System.Array.Clear(Cart,0,Cart.Length);if(values!=null)System.Array.Copy(values,Cart,System.Math.Min(values.Length,Cart.Length));for(int i=0;i<Cart.Length;i++)if(catalogue.products[i].IsEquipment)Cart[i]=0; }
        public override string Prompt => "[E] Dùng máy tính · Cửa hàng: nguyên liệu, thiết bị, xe, đồ dùng";
        private void Awake()
        {
            Cart = new int[catalogue.products.Length]; view = Enumerable.Range(0, Cart.Length).Where(i => !catalogue.products[i].IsEquipment).ToArray();
            for (int i = 0; i < addButtons.Length; i++) { int n = i; addButtons[i].onClick.AddListener(() => Add(View(n+page*addButtons.Length))); removeButtons[i].onClick.AddListener(() => Remove(View(n+page*addButtons.Length))); }
            MenuPriceUI.Ensure(this);ComputerStore.Ensure(this);checkoutButton.onClick.AddListener(Checkout); clearButton.onClick.AddListener(Clear); closeButton.onClick.AddListener(Close); toggleButton.onClick.AddListener(() => shop.ToggleOpen());
            panel.SetActive(false);
        }
        public override void Interact()
        {
            if (placement.IsPlacing || !carry.HandsFree) { shop.hud.Notify("Đặt đồ đang cầm xuống trước khi dùng PC."); return; }
            IsVisible = true; panel.SetActive(true); if(gameplayHUD)gameplayHUD.SetActive(false); if(statusPanel)statusPanel.SetActive(false); modes.playerController.CanControl = false; modes.playerController.UnlockCursor(); messageText.text = "Chọn hàng, kiểm tra tổng tiền rồi nhấn ĐẶT HÀNG."; Refresh();
        }
        public void Close() { IsVisible = false; var prices = GetComponent<MenuPriceUI>(); if (prices) prices.Close(); panel.SetActive(false); if(gameplayHUD)gameplayHUD.SetActive(true); if(statusPanel)statusPanel.SetActive(true); modes.playerController.CanControl = !modes.IsBuildMode; if (!modes.IsBuildMode) modes.playerController.LockCursor(); }
        public void Add(int index) { if (index < 0 || index >= Cart.Length || Cart[index] >= 3 || Cart.Sum() >= 8) { messageText.text = "Tối đa 8 món/chuyến, 3 món mỗi loại."; return; } Cart[index]++; Refresh(); }
        public void Remove(int index) { if (index >= 0 && index < Cart.Length && Cart[index] > 0) Cart[index]--; Refresh(); }
        public void Clear() { System.Array.Clear(Cart, 0, Cart.Length); Refresh(); }
        public void Checkout() { if (delivery.TryOrder(Cart, out string message)) Clear(); messageText.text = message; Refresh(); }
        public void ChangePage(int amount){page=(page+amount+(view.Length+addButtons.Length-1)/addButtons.Length)%((view.Length+addButtons.Length-1)/addButtons.Length);Refresh();}
        private void Update() { if (!IsVisible) return; if (Keyboard.current != null && GameBindings.Pressed(GameAction.Cancel)) Close(); else Refresh(); }
        private void Refresh()
        {
            int total = 0; for (int i = 0; i < Cart.Length; i++)total+=Cart[i]*catalogue.products[i].price;
            for(int i=0;i<quantityTexts.Length;i++)
            {int index=View(page*quantityTexts.Length+i);var row=quantityTexts[i].transform.parent;row.gameObject.SetActive(index>=0);if(index<0)continue;var product=catalogue.products[index];quantityTexts[i].text=Cart[index].ToString();addButtons[i].interactable=Cart[index]<3&&Cart.Sum()<8;removeButtons[i].interactable=Cart[index]>0;foreach(var text in row.GetComponentsInChildren<TMP_Text>(true)){if(text.name=="Name")text.text=product.title+(product.IsEquipment?" / THIẾT BỊ":" / NGUYÊN LIỆU");if(text.name=="Price")text.text="$"+product.price;}}
            if(pageText)pageText.text=$"TRANG {page+1}/{(view.Length+quantityTexts.Length-1)/quantityTexts.Length} · Hàng giao trong thùng";
            walletText.text = $"SỐ DƯ   ${shop.Money:N0}"; cartText.text = $"{Cart.Sum()} / 8 MÓN     ·     TỔNG ${total:N0}"; deliveryText.text = delivery.Status;
            stateText.text = shop.IsOpen ? "ĐANG MỞ QUÁN · Bấm để đóng" : "ĐANG ĐÓNG QUÁN · Bấm để mở"; checkoutButton.interactable = total > 0 && !delivery.IsBusy;
        }
    }
}
