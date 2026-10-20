using UnityEngine;

namespace FastFoodPrototype
{
    public sealed class StorageStation : KitchenStation
    {
        public PrototypeHUD hud;
        public override string Prompt => "[E] Xem kho nguyên liệu";
        public override void Interact() => hud.Notify("Kho nguyên liệu · Đi tới bếp nướng để thử chế biến burger.\nQuản lý tồn kho sẽ được bổ sung ở giai đoạn 2.");
    }
}
