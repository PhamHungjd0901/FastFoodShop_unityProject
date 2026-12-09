namespace FastFoodPrototype
{
    public sealed class OrderCounterStation : KitchenStation
    {
        public RestaurantTasks tasks;
        public override string Prompt=>tasks.UnrecordedCount>0?"[E] Nhận order và in phiếu · "+tasks.UnrecordedCount+" khách chờ":"Chưa có khách chờ nhận order";
        public override void Interact()
        {var customer=tasks.NextUnrecorded();if(customer){if(tasks.ReceiveOrder(customer))tasks.day.hud.Notify("Đã nhận order · Mâm "+(customer.slot+1));}else tasks.day.hud.Notify("Chưa có khách chờ nhận order.");}
    }
}
