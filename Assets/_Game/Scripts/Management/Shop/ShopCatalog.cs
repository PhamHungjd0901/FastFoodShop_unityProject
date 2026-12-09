using UnityEngine;

namespace FastFoodPrototype
{
    [CreateAssetMenu(menuName = "Fast Food/Shop Catalogue")]
    public sealed class ShopCatalog : ScriptableObject
    {
        [System.Serializable] public sealed class Product
        {
            public string id, title;
            public int price;
            public Sprite icon;
            public StockItem ingredient;
            public MovableEquipment equipment;
            public bool IsEquipment => equipment;
        }
        public Product[] products;
    }
}
