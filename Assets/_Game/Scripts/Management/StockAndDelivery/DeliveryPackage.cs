using UnityEngine;
namespace FastFoodPrototype
{
    public sealed class DeliveryPackage : MonoBehaviour
    {
        public int productIndex;
        public bool sealedBox=true;
        public StockItem stock;
        internal StoreCatalog.Item storeItem;
        internal ShopCatalog.Product Product => CargoDelivery.Current && CargoDelivery.Current.catalogue &&
            productIndex >= 0 && productIndex < CargoDelivery.Current.catalogue.products.Length ? CargoDelivery.Current.catalogue.products[productIndex] : null;
        public bool IsEquipment => Product?.IsEquipment == true;
        public string ContentName => storeItem?.title ?? Product?.title ?? (stock ? stock.displayName : "hàng");
        public void Unpack()
        {
            if(!sealedBox || !CargoDelivery.Current || storeItem == null && Product == null)return;
            if(IsEquipment){CargoDelivery.Current.UnpackEquipment(this);return;}
            sealedBox=false;CargoDelivery.Current.SetContents(this);
            if (ShopDay.Current && ShopDay.Current.hud) ShopDay.Current.hud.Notify("Đã mở thùng " + ContentName);
        }
    }
}
