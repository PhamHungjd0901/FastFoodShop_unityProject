namespace FastFoodPrototype
{
    public sealed class OrderCounterStation : KitchenStation
    {
        public RestaurantTasks tasks;
        public override string Prompt=>"[E] Nhận order và in phiếu lên khay · Đang chờ "+tasks.UnrecordedCount;
        public override void Interact()
        {var customer=tasks.NextUnrecorded();if(customer)tasks.ReceiveOrder(customer);else tasks.day.hud.Notify("Chưa có khách chờ nhận order.");}
    }
}
