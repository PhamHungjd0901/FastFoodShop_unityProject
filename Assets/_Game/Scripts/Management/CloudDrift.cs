using UnityEngine;
namespace FastFoodPrototype
{
    // Slides the low-poly clouds (children) slowly along +x, wrapping them back across the sky.
    public sealed class CloudDrift : MonoBehaviour
    {
        public float speed = 1.5f, halfSpan = 260;

        void Update()
        {
            foreach (Transform cloud in transform)
            {
                var p = cloud.position; p.x += speed * Time.deltaTime;
                if (p.x > halfSpan) p.x -= halfSpan * 2;
                cloud.position = p;
            }
        }
    }
}
