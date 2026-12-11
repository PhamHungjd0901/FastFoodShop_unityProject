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
        public ServingTray HeldTray { get; internal set; }
        public StockSlot Origin => origin;
        public void RestoreHeld(StockItem value, StockSlot previous) { Held = value; origin = previous; if (Held) AttachToHand(); }
        private StockSlot origin;
        public BurgerWorkflow PlayerBurger=>System.Linq.Enumerable.FirstOrDefault(FindObjectsByType<BurgerWorkflow>(FindObjectsSortMode.None),b=>b.carry==this&&!b.EmployeeOwns&&(b.Step==BurgerStep.RawHeld||b.Step==BurgerStep.TrayHeld||b.Step==BurgerStep.CompleteHeld));
        public bool BurgerInHands => PlayerBurger;
        public bool HandsFree => !(GetComponent<IUHThirdPerson>() && GetComponent<IUHThirdPerson>().HasHandTool) && !Held && !HeldTray && !BurgerInHands && (!MealService.Current||MealService.Current.Held==MealKind.None) && !(BuildSystem.Current && BuildSystem.Current.IsHolding);
        public void Tell(string text) { if (hud) hud.Notify(text); }

        private void Update()
        {
            if (ControlsMenu.BlocksGameplay) return;
            if(StaffTaskUI.IsModal)return;
            if (Cursor.lockState == CursorLockMode.Locked && hand.gameObject.activeInHierarchy && Keyboard.current != null && Held && GameBindings.Pressed(GameAction.DropItem)) Drop();
        }

        public bool Take(StockSlot slot)
        {
            if(slot.reserved){Tell("Nhân viên đang xử lý ô này.");return false;}
            if (!HandsFree) { Tell("Tay đang bận. Đặt món đang cầm xuống trước."); return false; }
            if (!slot.IsAccessible || !slot.item) return false;
            if(slot.dispenseOne){Held=slot.TakeOne();origin=null;if(!Held)return false;AttachToHand();return true;}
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
            if(Held.NeedsPlate)FoodPlate.Ensure(Held.gameObject);
            SetPhysics(Held.gameObject, false); SetLayer(Held.gameObject, 2); Tell("Đang cầm " + Held.Status + ". Nhìn ô trống và E để đặt; " + "dùng phím thả để thả xuống.");
        }

        public StockItem Release()
        {
            var item = Held; Held = null;
            if (origin) origin.reserved = false;
            origin = null;
            if (item) SetLayer(item.gameObject, 0);
            return item;
        }
        public bool ConsumeHeld(IngredientKind kind,out float cost)
        {
            cost=0;if(!Held||!Held.IsRaw(kind))return false;
            cost=Held.portionCost;Held.units--;
            if(Held.units==0){var empty=Release();empty.gameObject.SetActive(false);Destroy(empty.gameObject);}
            return true;
        }

        public bool Place(StockSlot slot)
        {
            if (!Held || !slot.CanAccept(Held)) return false;
            FoodPlate.Remove(Held.gameObject); slot.Put(Release()); return true;
        }

        public bool Drop()
        {
            if (!Held) return false;
            var item = Release();
            FoodPlate.Remove(item.gameObject);
            item.transform.SetParent(null, true);
            DroppedItem.PreparePhysics(item.gameObject);
            var dropped = item.GetComponent<DroppedItem>();
            if (!dropped) dropped = item.gameObject.AddComponent<DroppedItem>();
            dropped.stock = item; dropped.enabled = true;
            Tell("Đã thả " + item.Status + ".");
            return true;
        }

        private static void SetPhysics(GameObject item, bool dropped)
        {
            var body = item.GetComponent<Rigidbody>();
            if (dropped && !body) body = item.AddComponent<Rigidbody>();
            if (body) { body.isKinematic = !dropped; body.useGravity = dropped; }
            foreach (var collider in item.GetComponentsInChildren<Collider>(true)) collider.enabled = dropped;
            if (dropped && item.GetComponentsInChildren<Collider>(true).Length == 0) item.AddComponent<BoxCollider>();
        }

        private static void SetLayer(GameObject go, int layer) { foreach (var t in go.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = layer; }
    }
}
