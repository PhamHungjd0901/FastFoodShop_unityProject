using UnityEngine;
using UnityEngine.InputSystem;

namespace FastFoodPrototype
{
    public sealed class KitchenCarry : MonoBehaviour
    {
        public Transform hand;
        public BurgerWorkflow burger;
        public PrototypeHUD hud;
        public StockItem Held { get; private set; }
        public StockSlot Origin => origin;
        public void RestoreHeld(StockItem value, StockSlot previous) { Held = value; origin = previous; if (Held) AttachToHand(); }
        private StockSlot origin;
        public BurgerWorkflow PlayerBurger=>System.Linq.Enumerable.FirstOrDefault(FindObjectsByType<BurgerWorkflow>(FindObjectsSortMode.None),b=>b.carry==this&&!b.EmployeeOwns&&(b.Step==BurgerStep.RawHeld||b.Step==BurgerStep.TrayHeld||b.Step==BurgerStep.CompleteHeld));
        public bool BurgerInHands => PlayerBurger;
        public bool HandsFree => !(GetComponent<IUHThirdPerson>() && GetComponent<IUHThirdPerson>().HasHandTool) && !Held && !BurgerInHands && (!MealService.Current||MealService.Current.Held==MealKind.None) && !(BuildSystem.Current && BuildSystem.Current.IsHolding);
        public void Tell(string text) { if (hud) hud.Notify(text); }

        private void Update()
        {
            if (ControlsMenu.BlocksGameplay) return;
            if(StaffTaskUI.IsModal)return;
            if (Cursor.lockState == CursorLockMode.Locked && hand.gameObject.activeInHierarchy && Keyboard.current != null && GameBindings.Pressed(GameAction.PickupReturn)) ReturnToOrigin();
        }

        public bool Take(StockSlot slot)
        {
            if(slot.reserved){Tell("Nhân viên đang xử lý ô này.");return false;}
            if (!HandsFree) { Tell("Tay đang bận. Đặt món đang cầm xuống trước."); return false; }
            if (!slot.IsAccessible || !slot.item) return false;
            origin = slot; Held = slot.item; slot.item = null; slot.reserved = true;
            AttachToHand(); return true;
        }

        public bool TakeFromAppliance(StockItem item)
        {
            if (!HandsFree || !item) return false;
            Held = item; origin = null; AttachToHand(); return true;
        }

        private void AttachToHand()
        {
            Held.transform.SetParent(hand, false); Held.transform.localPosition = Vector3.zero; Held.transform.localRotation = Quaternion.identity;
            SetLayer(Held.gameObject, 2); Tell("Đang cầm " + Held.Status + ". Nhìn ô trống và E để đặt; Q trả lại chỗ lấy.");
        }

        public StockItem Release()
        {
            var item = Held; Held = null;
            if (origin) origin.reserved = false;
            origin = null;
            if (item) SetLayer(item.gameObject, 0);
            return item;
        }

        public bool Place(StockSlot slot)
        {
            if (!Held || !slot.CanAccept(Held)) return false;
            slot.Put(Release()); return true;
        }

        public bool ReturnToOrigin()
        {
            if (!Held) return false;
            if (!origin || origin.item) { Tell("Đặt món này lên một ô trống trên bàn hoặc kệ."); return false; }
            // Returning is permitted even after closing the fridge: no item can become stranded in the hand.
            var target = origin; target.Put(Release()); Tell("Đã trả đồ về chỗ vừa lấy."); return true;
        }

        private static void SetLayer(GameObject go, int layer) { foreach (var t in go.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = layer; }
    }
}
