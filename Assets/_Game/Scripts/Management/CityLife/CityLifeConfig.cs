using UnityEngine;
namespace FastFoodPrototype
{
    public sealed class CityLifeConfig:ScriptableObject
    {
        public GameObject punkPrefab;
        public GameObject[] citizenPrefabs;
        public AnimationClip threatClip;
        public RuntimeAnimatorController walkingController;
        public CustomerHumanoidMotions customerMotions;
    }
}
