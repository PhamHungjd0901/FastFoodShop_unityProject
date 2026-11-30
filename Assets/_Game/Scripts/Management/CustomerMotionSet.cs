using UnityEngine;

namespace FastFoodPrototype
{
    [CreateAssetMenu(menuName = "Fast Food/Customer motions")]
    public sealed class CustomerMotionSet : ScriptableObject
    {
        public AnimationClip idle, order, sitDown, seated, tableTap, standUp, angryStanding;
        public RuntimeAnimatorController walkingController;
    }
}
