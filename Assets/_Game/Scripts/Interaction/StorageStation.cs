using UnityEngine;

namespace FastFoodPrototype
{
    public sealed class StorageStation : KitchenStation
    {
        public PrototypeHUD hud;
        public override string Prompt => "[E] Xem kho nguyên liệu";
        public override void Interact() { if (IngredientStockUI.Current) IngredientStockUI.Current.Open(); else if (hud) hud.Notify("Kho nguyên liệu chưa sẵn sàng."); }
    }
}
