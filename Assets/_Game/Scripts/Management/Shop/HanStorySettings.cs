using UnityEngine;

namespace FastFoodPrototype
{
    [CreateAssetMenu(menuName="Fast Food/Han Story Settings")]
    public sealed class HanStorySettings:ScriptableObject
    {
        [Min(1)] public int initialDebt=100000;
        [Min(1)] public int firstDayProfitTarget=500;
        [Min(0)] public int dailyTargetIncrease=100;
        [Min(0)] public int retainedWorkingCapital=500;
    }
}
