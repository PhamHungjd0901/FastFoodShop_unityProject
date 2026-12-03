using UnityEngine;

namespace FastFoodPrototype
{
    [DefaultExecutionOrder(50)]
    public sealed class RestaurantCookingBootstrap : MonoBehaviour
    {
        public RestaurantTasks tasks;
        bool checkedOpening;
        void Update()
        {
            if(checkedOpening||!tasks||!tasks.day.ready||!tasks.day.shop.IsOpen)return;
            checkedOpening=true;
            foreach(var staff in tasks.staff)
                if(staff&&staff.role==StaffRole.None&&staff.openingRole!=StaffRole.None)
                    staff.SetRole(staff.openingRole);
        }
    }
}
