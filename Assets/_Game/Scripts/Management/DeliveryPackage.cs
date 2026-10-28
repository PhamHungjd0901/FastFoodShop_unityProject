using UnityEngine;
namespace FastFoodPrototype
{
    public sealed class DeliveryPackage : MonoBehaviour
    {
        public int productIndex;
        public bool sealedBox=true;
        public StockItem stock;
        public bool IsEquipment=>CargoDelivery.Current&&CargoDelivery.Current.catalogue.products[productIndex].IsEquipment;
        public void Unpack()
        {
            if(!sealedBox)return;
            if(IsEquipment){CargoDelivery.Current.UnpackEquipment(this);return;}
            sealedBox=false;CargoDelivery.Current.SetContents(this);
            ShopDay.Current.hud.Notify("Đã mở thùng trong kho: "+CargoDelivery.Current.catalogue.products[productIndex].title);
        }
    }
}
