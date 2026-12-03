using UnityEngine;

namespace FastFoodPrototype
{
    // Scoop inside the bowl, clear its rim, then bring the spoon to the lips.
    public static class CookingEatingPath
    {
        public static bool Evaluate(CookingTestAction action, float time, float duration,
            out Vector3 bowlTip, out Quaternion rotation, out float mouthBlend)
        {
            bowlTip=default;rotation=Quaternion.identity;mouthBlend=0;
            if(action!=CookingTestAction.Eating&&action!=CookingTestAction.EatingLoop)return false;
            duration=Mathf.Max(.1f,duration);
            int scoops=Mathf.Max(1,Mathf.RoundToInt(duration/3.5f));
            float phase=Mathf.Repeat(time,duration)/duration*scoops;
            float lift=(1-Mathf.Cos(phase*Mathf.PI*2))*.5f;
            bowlTip=new Vector3(0,.065f+.16f*lift,0);
            mouthBlend=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.55f,.9f,lift));
            // Tip enters the food while the handle clears the bowl rim.
            var scooping=Quaternion.LookRotation(new Vector3(-1,-.55f,0),Vector3.up);
            var lifted=Quaternion.LookRotation(new Vector3(-1,.05f,0),Vector3.up);
            rotation=Quaternion.Slerp(scooping,lifted,Mathf.SmoothStep(0,1,lift));
            return true;
        }
    }
}
