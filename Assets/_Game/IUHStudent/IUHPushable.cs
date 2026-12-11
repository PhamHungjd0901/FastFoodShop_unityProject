using UnityEngine;
namespace FastFoodPrototype
{
    [RequireComponent(typeof(BoxCollider))]
    public sealed class IUHPushable : MonoBehaviour
    {
        public float pushSpeed = 1;
        public Transform reservedBy;
        public bool TryPush(Vector3 direction, float deltaTime, Transform actor)
        {
            if(reservedBy&&reservedBy!=actor)return false;
            direction.y = 0; direction.Normalize();
            float distance = pushSpeed * deltaTime;
            var box = GetComponent<BoxCollider>();
            var bounds = box.bounds;
            foreach (var hit in Physics.BoxCastAll(bounds.center, bounds.extents * .96f, direction, Quaternion.identity, distance + .025f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                if (!hit.transform.IsChildOf(transform) && !hit.transform.IsChildOf(actor)) return false;
            transform.position += direction * distance;
            Physics.SyncTransforms();
            return true;
        }
    }
}
