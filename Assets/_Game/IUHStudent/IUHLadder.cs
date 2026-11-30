using UnityEngine;
namespace FastFoodPrototype
{
    public sealed class IUHLadder : MonoBehaviour
    {
        public float height = 2.8f;
        public bool CanEnter(Transform player)
        {
            var local = transform.InverseTransformPoint(player.position);
            return Mathf.Abs(local.x) < .65f && local.z > .05f && local.z < .95f && local.y > -.2f && local.y < height && Vector3.Dot(player.forward, -transform.forward) > .65f;
        }
    }
}
