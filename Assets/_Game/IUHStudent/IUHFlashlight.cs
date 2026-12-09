using UnityEngine;
namespace FastFoodPrototype
{
    public sealed class IUHFlashlight : KitchenStation
    {
        public Light beam;
        bool fittedForHand;
        public void FitForHand(){if(fittedForHand)return;transform.localScale*=.6f;fittedForHand=true;}
        public bool IsOn => beam && beam.enabled;
        public override string Prompt => "[E] · Cầm đèn pin";
        public override void Interact()
        {
            var actor = FindFirstObjectByType<IUHThirdPerson>();
            var carry = actor ? actor.GetComponent<KitchenCarry>() : null;
            if (actor && !actor.HasHandTool && (!carry || carry.HandsFree)) actor.Equip(this);
        }
        public void Toggle() { if (beam) beam.enabled = !beam.enabled; }
        public void Aim(Transform eye)
        {
            if (beam) beam.transform.rotation = eye.rotation;
        }
    }
}
