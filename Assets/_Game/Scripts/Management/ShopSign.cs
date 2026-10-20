namespace FastFoodPrototype
{
    public sealed class ShopSign : KitchenStation
    {
        public ShopManagement shop;
        public override string Prompt => shop.IsOpen ? "[E] Đóng cửa hàng để sắp xếp đồ" : "[E] Mở cửa hàng";
        public override void Interact() => shop.ToggleOpen();
    }
}
