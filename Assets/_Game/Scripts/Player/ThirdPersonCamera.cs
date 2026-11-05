using UnityEngine;

namespace FastFoodPrototype
{
    /// <summary>
    /// Camera sau lưng nhân vật. Là con của điểm ngắm (FPSCamera) nên luôn nhìn theo đúng tia tương tác;
    /// tự kéo lại gần khi có tường chắn giữa điểm ngắm và camera.
    /// </summary>
    public sealed class ThirdPersonCamera : MonoBehaviour
    {
        public Transform pivot;
        public Transform ignoreRoot;
        public float distance = 2.6f;
        public float radius = 0.2f;
        public float minDistance = 0.35f;
        public float returnSpeed = 4f;
        private float current;
        private readonly RaycastHit[] hits = new RaycastHit[16];

        private void OnEnable() => current = distance;

        private void LateUpdate()
        {
            if (!pivot) return;
            Vector3 back = -pivot.forward;
            float wanted = distance;
            int count = Physics.SphereCastNonAlloc(pivot.position, radius, back, hits, distance, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                var hit = hits[i];
                if (hit.distance <= 0f) continue; // đã chồng lấn từ đầu (thường là chính người chơi)
                if (ignoreRoot && hit.collider.transform.IsChildOf(ignoreRoot)) continue;
                wanted = Mathf.Min(wanted, Mathf.Max(minDistance, hit.distance - 0.05f));
            }
            current = wanted < current ? wanted : Mathf.MoveTowards(current, wanted, returnSpeed * Time.deltaTime);
            transform.SetPositionAndRotation(pivot.position + back * current, pivot.rotation);
        }
    }
}
