using UnityEngine;

namespace FastFoodPrototype
{
    public sealed class MovableEquipment : MonoBehaviour
    {
        public string displayName;
        public Vector3 localCenter;
        public Vector3 size = Vector3.one;
        public bool CanMove(out string reason)
        {
            foreach (var fridge in GetComponentsInChildren<KitchenFridge>())
                if (fridge.IsOpen) { reason = "Đóng cửa tủ trước khi di dời."; return false; }
            foreach (var appliance in GetComponentsInChildren<KitchenAppliance>())
                if (appliance.Item) { reason = "Lấy món trong thiết bị ra trước khi di dời."; return false; }
            reason = ""; return true;
        }
        public Bounds Footprint(Vector3 position, Quaternion rotation)
        {
            var center = position + rotation * localCenter;
            float yaw = rotation.eulerAngles.y * Mathf.Deg2Rad;
            float x = Mathf.Abs(Mathf.Cos(yaw)) * size.x + Mathf.Abs(Mathf.Sin(yaw)) * size.z;
            float z = Mathf.Abs(Mathf.Sin(yaw)) * size.x + Mathf.Abs(Mathf.Cos(yaw)) * size.z;
            return new Bounds(center, new Vector3(x, size.y, z));
        }
    }
}
