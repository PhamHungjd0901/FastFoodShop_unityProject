using UnityEngine;

namespace FastFoodPrototype
{
    public sealed class BurgerStation : KitchenStation
    {
        public BurgerWorkflow workflow;
        public BurgerAction action;
        public int orderSlot = -1;
        public override string Prompt => workflow.Prompt(action, orderSlot);
        public override void Interact() => workflow.TryAction(action, orderSlot);
    }
}
