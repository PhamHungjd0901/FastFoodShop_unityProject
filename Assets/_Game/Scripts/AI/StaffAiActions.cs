using UnityEngine;

namespace FastFoodPrototype
{
    // Biến "action" AI trả về thành lệnh thật trong game.
    // QUAN TRỌNG: chỉ chạy những lệnh nằm trong switch dưới đây -> AI trả sai cũng không phá game.
    public static class StaffAiActions
    {
        public static bool IsNone(StaffCloudAI.StaffAction a) =>
            a == null || string.IsNullOrEmpty(a.type) || a.type == "none";

        // Đổi vị trí / giao việc thì nên đóng hội thoại để nhân viên đi làm (giống menu cũ)
        public static bool ClosesDialog(StaffCloudAI.StaffAction a) =>
            a != null && (a.type == "set_role" || a.type == "assign_job");

        // Trả về null nếu làm được, hoặc câu báo lỗi nếu không làm được
        public static string Apply(StaffMember member, StaffCloudAI.StaffAction a)
        {
            if (!member || IsNone(a)) return null;
            Debug.Log($"[Staff AI] {member.displayName}: {a.type} role={a.role} job={a.job}");

            switch (a.type)
            {
                case "set_role":
                    StaffRole role;
                    switch (a.role)
                    {
                        case "Kitchen": role = StaffRole.Kitchen; break;
                        case "Order": role = StaffRole.Order; break;
                        case "Cleaning": role = StaffRole.Cleaning; break;
                        case "Stock": role = StaffRole.Stock; break;
                        case "None": role = StaffRole.None; break;
                        default: return "Vị trí không hợp lệ: " + a.role;
                    }
                    member.SetRole(role);
                    return null;

                case "assign_job":
                    EmployeeJob job;
                    switch (a.job)
                    {
                        case "MakeBurger": job = EmployeeJob.MakeBurger; break;
                        case "CookMeat": job = EmployeeJob.CookMeat; break;
                        case "DeliverBurger": job = EmployeeJob.DeliverBurger; break;
                        default: return "Việc không hợp lệ: " + a.job;
                    }
                    member.SetRole(StaffRole.None);          // giống nút menu cũ: bỏ vị trí rồi làm việc lẻ
                    return member.worker.Assign(job) ? null : "Chưa giao được việc (xem thông báo trên HUD).";

                case "pause":
                    member.SetPaused(true);
                    return null;

                case "resume":
                    member.SetPaused(false);
                    return null;

                default:
                    return "Lệnh không hỗ trợ: " + a.type;
            }
        }
    }
}