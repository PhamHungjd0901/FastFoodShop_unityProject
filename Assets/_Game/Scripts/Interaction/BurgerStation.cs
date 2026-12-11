using UnityEngine;

namespace FastFoodPrototype
{
    public sealed class BurgerStation : KitchenStation
    {
        public BurgerWorkflow workflow;
        public BurgerAction action;
        public int orderSlot = -1;
        public override string Prompt
        {
            get
            {
                if (action == BurgerAction.Order)
                {
                    if (MealService.Current && MealService.Current.Held != MealKind.None) return "[E] Đặt món đang cầm lên đúng mâm";
                    if (OrderTrayService.Current && workflow.carry.HandsFree)
                    {
                        string tray = OrderTrayService.Current.CounterPrompt(orderSlot);
                        if (tray != null) return tray;
                    }
                }
                return workflow.Prompt(action, orderSlot);
            }
        }
        public override void Interact()
        {
            if (action == BurgerAction.Order)
            {
                if (MealService.Current && MealService.Current.Held != MealKind.None) { MealService.Current.PlacePlayer(orderSlot); return; }
                if (OrderTrayService.Current && OrderTrayService.Current.TakeCounterTray(orderSlot)) return;
            }
            workflow.TryAction(action, orderSlot);
        }
    }
}
