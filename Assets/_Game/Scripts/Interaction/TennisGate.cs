using UnityEngine;
namespace FastFoodPrototype
{
    public sealed class TennisGate : KitchenStation
    {
        public TennisPractice practice;
        public override string Prompt => GameBindings.Label(GameAction.Interact) + " · Vào sân tập tennis";
        public override void Interact() { if (practice) practice.EnterPractice(); }
    }
}
