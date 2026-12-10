using System;
using UnityEngine;
namespace FastFoodPrototype
{
    // Danh mục hàng bán thêm trên máy tính (ngoài nguyên liệu / thiết bị bếp trong ShopCatalog): đồ trang bị quán, xe và đồ cho nhân vật.
    // Tải từ Resources/StoreCatalog. Giá xếp theo giá trị thật: dĩa, khay rẻ < bàn ghế < thiết bị bếp < xe.
    [CreateAssetMenu(menuName = "FastFood/Store Catalog")]
    public sealed class StoreCatalog : ScriptableObject
    {
        public enum Kind { Decor, Vehicle, Character }
        [Serializable] public sealed class Item
        {
            public string id, title, note; public Kind kind; public int price;
            public GameObject prefab; public float scale = 1; public int count = 1; public bool stand; // đồ trang bị: mô hình, số cái xếp chồng, có kệ để kèm
            public float speed, fastSpeed;   // xe đạp: tốc độ thường / tăng tốc (0 = giữ mặc định)
            public int bagSlots; public float moveBonus; // đồ nhân vật: thêm ô túi đồ, % tốc độ di chuyển
        }
        public Item[] items = new Item[0];
        public Item Find(string id) => Array.Find(items, i => i.id == id);
    }
}
