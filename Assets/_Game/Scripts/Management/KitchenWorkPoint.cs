using UnityEngine;

namespace FastFoodPrototype
{
    // Parent this contact to the physical fixture, including when its model is moved in Scene view.
    public sealed class KitchenWorkPoint : MonoBehaviour
    {
        public Vector3 standOffset = new Vector3(0, 0, -.7f);
        Matrix4x4 previousPose;
        public Vector3 StandPosition
        {
            get { var p = transform.TransformPoint(standOffset); p.y = .15f; return p; }
        }
        public void SetStandPosition(Vector3 world) => standOffset = transform.InverseTransformPoint(world);
        void OnEnable() => previousPose = transform.localToWorldMatrix;
        void LateUpdate()
        {
            var pose = transform.localToWorldMatrix;
            if (pose == previousPose) return;
            previousPose = pose;
            if (ShopDay.Current && ShopDay.Current.customers) ShopDay.Current.customers.InvalidateNavigation();
        }
    }
}
