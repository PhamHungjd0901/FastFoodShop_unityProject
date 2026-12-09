using UnityEngine;
using UnityEngine.InputSystem;

namespace FastFoodPrototype
{
    public sealed class ShopManagement : MonoBehaviour
    {
        public PrototypeHUD hud;
        public GridPlacement placement;
        public PurchasingComputer computer;
        public bool IsOpen { get; private set; }
        public int startingMoney = 2500;
        public int Money { get; private set; }
        public void RestoreMoney(int value) { Money = Mathf.Max(0, value); }
        public void Earn(int amount) { if (amount > 0) Money += amount; }
        public void SetOpen(bool value) { IsOpen = value; }
        private void Awake() { Money = startingMoney; }
        public bool Spend(int amount)
        {
            if (amount <= 0 || amount > Money) return false;
            Money -= amount; return true;
        }
        public bool ToggleOpen()
        {
            if (placement && placement.IsPlacing) { hud.Notify("Đặt hoặc hủy di dời trước khi mở quán."); return false; }
            if (ShopDay.Current && ShopDay.Current.ready && !IsOpen && !ShopDay.Current.customers.EnsureNavigation()) { hud.Notify("Chưa có đường vào quầy order. Kiểm tra lối đi trước khi mở quán."); return false; }
            IsOpen = !IsOpen; hud.Notify(IsOpen ? "Quán đã MỞ. Đóng quán để di dời thiết bị." : "Quán đã ĐÓNG. Giữ "+GameBindings.Label(GameAction.ContextAction)+" 2 giây trên thiết bị để dời."); return true;
        }
        private void Update()
        {
            if (ControlsMenu.BlocksGameplay) return;
            if(StaffTaskUI.IsModal)return;
            if (Cursor.lockState == CursorLockMode.Locked && !(computer && computer.IsVisible) && Keyboard.current != null && GameBindings.Pressed(GameAction.ToggleShop)) ToggleOpen();
        }
    }
}
