using UnityEngine;
namespace FastFoodPrototype
{
    public sealed class CityLifeConfig:ScriptableObject
    {
        public GameObject punkPrefab;
        public GameObject[] citizenPrefabs;
        public AnimationClip threatClip;
        public AnimationClip pickupClip;
        public RuntimeAnimatorController walkingController;
        public CustomerHumanoidMotions customerMotions;
        // Cảnh sát (model SWAT Humanoid): avatar của model và clip khống chế lúc bắt Punk; đi / đứng dùng walkingController
        public Avatar policeAvatar;
        public AnimationClip arrestClip;
    }
}
