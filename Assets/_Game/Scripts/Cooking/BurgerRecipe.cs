using UnityEngine;

namespace FastFoodPrototype
{
    [CreateAssetMenu(menuName = "Fast Food/Burger Recipe")]
    public sealed class BurgerRecipe : ScriptableObject
    {
        public string displayName = "Burger nhà làm";
        [Min(.5f)] public float secondsPerSide = 4f;
        public GameObject finishedBurgerPrefab;
        public string[] ingredients = { "Vỏ bánh", "Rau", "Thịt nướng hai mặt", "Sốt" };
    }
}
