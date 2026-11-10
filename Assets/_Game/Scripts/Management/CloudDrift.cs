using UnityEngine;
namespace FastFoodPrototype
{
    // Slides the low-poly clouds (children) slowly along +x, wrapping them back across the sky,
    // and dims them with the sun so they do not glow white at night.
    public sealed class CloudDrift : MonoBehaviour
    {
        public float speed = 1.5f, halfSpan = 260;
        public Color dayColor = new Color(.96f, .97f, 1f), nightColor = new Color(.18f, .2f, .27f);

        Material tint; ShopDay day;

        void Start()
        {
            day = FindFirstObjectByType<ShopDay>();
            var renderers = GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0) return;
            // One runtime copy shared by every cloud, so the project's material asset is left untouched.
            tint = new Material(renderers[0].sharedMaterial);
            foreach (var r in renderers) r.sharedMaterial = tint;
        }

        void Update()
        {
            foreach (Transform cloud in transform)
            {
                var p = cloud.position; p.x += speed * Time.deltaTime;
                if (p.x > halfSpan) p.x -= halfSpan * 2;
                cloud.position = p;
            }
            if (!tint) return;
            float daylight = day && day.sun ? Mathf.Clamp01(day.sun.intensity / 1.3f) : 1;
            tint.color = Color.Lerp(nightColor, dayColor, daylight);
        }

        void OnDestroy() { if (tint) Destroy(tint); }
    }
}
