using UnityEngine;
namespace FastFoodPrototype
{
    [RequireComponent(typeof(BoxCollider))]
    public sealed class IUHNarrowPassage : MonoBehaviour
    {
        public float halfLength = 2;
        public bool Near(Vector3 point)
        {
            var p = transform.InverseTransformPoint(point);
            return Mathf.Abs(p.x) < .65f && Mathf.Abs(p.z) < halfLength + .65f && Mathf.Abs(p.y) < 1;
        }
        public bool Inside(Vector3 point)
        {
            var p = transform.InverseTransformPoint(point);
            return Mathf.Abs(p.x) < .32f && Mathf.Abs(p.z) < halfLength + .15f;
        }
    }
}
