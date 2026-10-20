using UnityEngine;

namespace FastFoodPrototype
{
    public sealed class BurgerSceneLayout : MonoBehaviour
    {
        [System.Serializable]
        public sealed class StationAccess
        {
            public BurgerStation station;
            public Vector3 playerPosition;
        }
        public StationAccess[] accessPoints;
        public Vector3 aisleStart;
        public Vector3 aisleEnd;
        public GameObject importedRestaurant;
        public string foodAssetFolder;
    }
}
