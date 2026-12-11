using System.Collections.Generic;
using UnityEngine;

namespace FastFoodPrototype
{
    // Solid, kinematic body shared by ambient cars and motorbikes. Their routes still drive the pose.
    public sealed class TownVehicleBody : MonoBehaviour
    {
        public static readonly List<TownVehicleBody> Active = new List<TownVehicleBody>();
        public float halfWidth, halfLength;
        BoxCollider body;
        Vector3 centerOffset;
        internal BoxCollider Collider => body;

        void OnEnable() { if (!Active.Contains(this)) Active.Add(this); }
        void OnDisable() => Active.Remove(this);

        public static TownVehicleBody Attach(Transform vehicle, float minimumWidth, float minimumLength)
        {
            var renderers = vehicle.GetComponentsInChildren<Renderer>();
            var localBounds = new Bounds(Vector3.zero, Vector3.zero);
            foreach (var renderer in renderers)
                for (int x = -1; x <= 1; x += 2)
                    for (int y = -1; y <= 1; y += 2)
                        for (int z = -1; z <= 1; z += 2)
                        {
                            var b = renderer.localBounds;
                            var corner = b.center + Vector3.Scale(b.extents, new Vector3(x, y, z));
                            localBounds.Encapsulate(vehicle.InverseTransformPoint(renderer.transform.TransformPoint(corner)));
                        }
            foreach (var collider in vehicle.GetComponentsInChildren<Collider>(true))
            {
                collider.enabled = false;
                Destroy(collider);
            }
            var result = vehicle.gameObject.AddComponent<TownVehicleBody>();
            var shell = new GameObject("Thân xe va chạm") { layer = 2 };
            shell.transform.SetParent(vehicle, false);
            result.body = shell.AddComponent<BoxCollider>();
            Vector3 scale = vehicle.lossyScale;
            result.body.center = localBounds.center;
            result.body.size = new Vector3(
                Mathf.Max(localBounds.size.x, minimumWidth / Mathf.Max(Mathf.Abs(scale.x), .001f)),
                Mathf.Max(localBounds.size.y, .9f / Mathf.Max(Mathf.Abs(scale.y), .001f)),
                Mathf.Max(localBounds.size.z, minimumLength / Mathf.Max(Mathf.Abs(scale.z), .001f)));
            result.halfWidth = result.body.size.x * Mathf.Abs(scale.x) * .5f;
            result.halfLength = result.body.size.z * Mathf.Abs(scale.z) * .5f;
            result.centerOffset = Vector3.Scale(result.body.center, scale);
            var rigidbody = shell.AddComponent<Rigidbody>();
            rigidbody.isKinematic = true;
            rigidbody.useGravity = false;
            return result;
        }

        public bool Contains(Vector3 point, float padding)
        {
            Vector3 local = RelativeToBody(point);
            return Mathf.Abs(local.x) <= halfWidth + padding && Mathf.Abs(local.z) <= halfLength + padding && Mathf.Abs(local.y) < 2.5f;
        }

        Vector3 RelativeToBody(Vector3 position) =>
            Quaternion.Inverse(transform.rotation) * (position - transform.position) - centerOffset;
    }
}
