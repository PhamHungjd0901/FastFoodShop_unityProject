using System.Linq;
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
                        case "Delivery": role = StaffRole.Delivery; break;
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

                case "order_stock":
                    return OrderStock(a.items);

                default:
                    return "Lệnh không hỗ trợ: " + a.type;
            }
        }

        // Nhân viên gọi nhà cung cấp: dùng đúng hàm đặt hàng của PC (TruckDelivery.TryOrder)
        // -> cùng luật: 1-8 thùng mỗi chuyến, tối đa 3 thùng mỗi món, đủ tiền, sân sau còn chỗ.
        static string OrderStock(StaffCloudAI.OrderLine[] items)
        {
            var day = ShopDay.Current;
            if (!day || !day.delivery || !day.delivery.catalogue) return "Chưa gọi được nhà cung cấp.";
            var products = day.delivery.catalogue.products;
            var cart = new int[products.Length];

            int ProductOf(IngredientKind kind)
            {
                for (int i = 0; i < products.Length; i++)
                    if (!products[i].IsEquipment && products[i].ingredient && products[i].ingredient.ingredient == kind) return i;
                return -1;
            }

            if (items != null && items.Length > 0) // quản lý nói rõ món + số thùng
            {
                foreach (var line in items)
                {
                    if (line == null || !System.Enum.TryParse(line.item, out IngredientKind kind) || kind == IngredientKind.None) continue;
                    int index = ProductOf(kind);
                    if (index >= 0)
                    {
                        long quantity = (long)cart[index] + Mathf.Max(1, line.qty);
                        if (quantity > int.MaxValue) return "Số lượng yêu cầu quá lớn.";
                        cart[index] = (int)quantity;
                    }
                }
            }
            else // không nói món nào -> mua 1 thùng mỗi món sắp hết
            {
                int low = day.tasks ? day.tasks.lowStockPortions : 2;
                for (int i = 0; i < products.Length; i++)
                    if (!products[i].IsEquipment && products[i].ingredient && day.inventory.Count(products[i].ingredient.ingredient) <= low)
                        cart[i] = 1;
                if (cart.Sum() == 0) return "Kho còn đủ hàng, chưa cần nhập thêm.";
            }

            if (!cart.Any(quantity => quantity > 0)) return "Không có món nào trong danh mục để đặt.";

            Debug.Log("[Staff AI] đặt hàng: " + string.Join(", ",
                cart.Select((n, i) => n > 0 ? products[i].title + " x" + n : null).Where(s => s != null)));
            return day.delivery.TryOrder(cart, out string message) ? null : message;
        }
    }
}
