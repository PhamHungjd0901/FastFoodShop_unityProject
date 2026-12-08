using UnityEngine;
namespace FastFoodPrototype
{
    public sealed class TennisGate : KitchenStation
    {
        public TennisPractice practice;
        public override string Prompt => "[E] Vào sân tập tennis";
        public override void Interact() { if (practice) practice.EnterPractice(); }
    }
}
