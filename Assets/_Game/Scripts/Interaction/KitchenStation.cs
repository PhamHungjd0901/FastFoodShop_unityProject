using UnityEngine;

namespace FastFoodPrototype
{
    public abstract class KitchenStation : MonoBehaviour
    {
        public string stationName;
        public abstract string Prompt { get; }
        public abstract void Interact();
    }
}
