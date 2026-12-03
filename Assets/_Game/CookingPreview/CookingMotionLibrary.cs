using System;
using UnityEngine;

namespace FastFoodPrototype
{
    [Serializable]
    public sealed class CookingMuscleMotion
    {
        public CookingTestAction action;
        public AnimationClip clip;
        public AnimationCurve[] muscles;
    }

    public sealed class CookingMotionLibrary : ScriptableObject
    {
        public CookingTestClip[] entries;
        public CookingMuscleMotion[] motions;
        public GameObject handProps;
        public GameObject customerBurger,customerFries;
        public CookingMuscleMotion Find(CookingTestAction action)
        {
            if(motions!=null)foreach(var motion in motions)if(motion.action==action)return motion;
            return null;
        }
    }
}
