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
        private StockSlot origin;
        public bool BurgerInHands => burger && (burger.Step == BurgerStep.RawHeld || burger.Step == BurgerStep.TrayHeld || burger.Step == BurgerStep.CompleteHeld);
        public bool HandsFree => !Held && !BurgerInHands;
        public void Tell(string text) { if (hud) hud.Notify(text); }

        private void Update()
        {
            if (Cursor.lockState == CursorLockMode.Locked && hand.gameObject.activeInHierarchy && Keyboard.current != null && Keyboard.current.qKey.wasPressedThisFrame) ReturnToOrigin();
        }

        public bool Take(StockSlot slot)
        {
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
