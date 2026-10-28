using UnityEngine;

namespace FastFoodPrototype
{
    public sealed class BurgerStation : KitchenStation
    {
        public BurgerWorkflow workflow;
        public BurgerAction action;
        public int orderSlot = -1;
        public override string Prompt => action==BurgerAction.Order&&MealService.Current&&MealService.Current.Held!=MealKind.None?"[E] Đặt món đang cầm lên đúng mâm":workflow.Prompt(action, orderSlot);
        public override void Interact(){if(action==BurgerAction.Order&&MealService.Current&&MealService.Current.Held!=MealKind.None)MealService.Current.PlacePlayer(orderSlot);else workflow.TryAction(action,orderSlot);}
    }
}
