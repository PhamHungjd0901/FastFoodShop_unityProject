using UnityEngine;

namespace FastFoodPrototype
{
    public abstract class KitchenStation : MonoBehaviour
    {
        public string stationName;
        public virtual bool CanInteractFrom(Vector3 position) => true;
        public abstract string Prompt { get; }
        public abstract void Interact();
    }
}
