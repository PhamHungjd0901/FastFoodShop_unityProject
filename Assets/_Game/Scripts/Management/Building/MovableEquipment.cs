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
            foreach(var lane in FindObjectsByType<CookingLane>(FindObjectsSortMode.None))
                if(lane.workflow&&(lane.workflow.Step!=BurgerStep.Empty||lane.workflow.EmployeeOwns||lane.workflow.IsPreparing)&&
                    (lane.grillSite&&lane.grillSite.transform.IsChildOf(transform)||lane.pickupSite&&lane.pickupSite.transform.IsChildOf(transform)||lane.assemblySite&&lane.assemblySite.transform.IsChildOf(transform)))
                {reason="Hoàn tất món đang làm trước khi dời trạm bếp.";return false;}
            if(PunkDamage.Unusable(this)){reason="Đồ đã hỏng: sửa hoặc bỏ trước khi di dời.";return false;}
            foreach(var flow in GetComponentsInChildren<BurgerWorkflow>())
                if(flow.Step!=BurgerStep.Empty||flow.EmployeeOwns){reason="Hoàn tất món trên bếp trước khi di dời.";return false;}
            foreach(var station in GetComponentsInChildren<SideDishStation>())
                if(station.busy||station.owner){reason="Lấy món ra và chờ trạm ngừng hoạt động trước khi di dời.";return false;}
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
