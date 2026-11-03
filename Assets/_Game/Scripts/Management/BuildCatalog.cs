using System;
using UnityEngine;
namespace FastFoodPrototype
{
    // Vật liệu, cấu kiện và phần mặt bằng của chế độ xây nhà. Chưa có asset riêng nên cấu kiện là khối tô màu theo vật liệu;
    // tạo asset "Build Catalogue" đặt tên BuildCatalog trong thư mục Resources để thay prefab / material mà không đổi logic.
    [CreateAssetMenu(menuName = "Fast Food/Build Catalogue")]
    public sealed class BuildCatalog : ScriptableObject
    {
        [Serializable] public sealed class BuildMaterial
        {
            public string id, title, unit = "đơn vị";
            public int packPrice = 40, packUnits = 20;
            public Color color = Color.white;
            public bool transparent;
            public Material visual;
        }
        [Serializable] public sealed class BuildShape
        {
            public string id, title;
            public Vector3 size = Vector3.one;
            public int units = 1;
            public bool rotates = true;
            public GameObject prefab;
        }
        [Serializable] public sealed class BuildPlot
        {
            public string id, title;
            public int price, requiredSales;
            public Vector2 min, max;
            public bool Contains(Bounds b) => b.min.x >= min.x - .01f && b.max.x <= max.x + .01f && b.min.z >= min.y - .01f && b.max.z <= max.y + .01f;
            public bool Overlaps(Bounds b) => b.max.x > min.x && b.min.x < max.x && b.max.z > min.y && b.min.z < max.y;
        }
        public BuildMaterial[] materials;
        public BuildShape[] shapes;
        public BuildPlot[] plots;

        public static BuildCatalog CreateDefault()
        {
            var c = CreateInstance<BuildCatalog>(); c.name = "Default build catalogue";
            c.materials = new[]
            {
                new BuildMaterial { id = "brick", title = "Gạch đỏ", unit = "viên", packPrice = 40, packUnits = 20, color = new Color(.67f, .29f, .21f) },
                new BuildMaterial { id = "wood", title = "Gỗ", unit = "tấm", packPrice = 50, packUnits = 20, color = new Color(.62f, .44f, .26f) },
                new BuildMaterial { id = "concrete", title = "Bê tông", unit = "bao", packPrice = 30, packUnits = 20, color = new Color(.63f, .63f, .61f) },
                new BuildMaterial { id = "stone", title = "Đá ốp", unit = "tấm", packPrice = 70, packUnits = 20, color = new Color(.4f, .43f, .47f) },
                new BuildMaterial { id = "glass", title = "Kính", unit = "tấm", packPrice = 60, packUnits = 10, color = new Color(.68f, .87f, 1f, .38f), transparent = true },
            };
            c.shapes = new[]
            {
                new BuildShape { id = "wall", title = "Tường", size = new Vector3(1, 1, .2f), units = 4 },
                new BuildShape { id = "half-wall", title = "Nửa tường", size = new Vector3(1, .5f, .2f), units = 2 },
                new BuildShape { id = "floor", title = "Sàn / trần", size = new Vector3(1, .1f, 1), units = 2, rotates = false },
                new BuildShape { id = "pillar", title = "Cột", size = new Vector3(.25f, 1, .25f), units = 1, rotates = false },
                new BuildShape { id = "step", title = "Bậc", size = new Vector3(1, .25f, .5f), units = 1 },
            };
            // Hai phần đất trống trong khối phố của quán, ngoài khu bố trí sẵn có; không đè lên đường xe tải ở sân sau.
            c.plots = new[]
            {
                new BuildPlot { id = "east-yard", title = "Sân hông phía đông", price = 600, requiredSales = 3, min = new Vector2(8.6f, 2f), max = new Vector2(12f, 27.5f) },
                new BuildPlot { id = "back-yard", title = "Bãi sau phía đông", price = 900, requiredSales = 8, min = new Vector2(2.5f, 29f), max = new Vector2(12f, 33.75f) },
            };
            return c;
        }
    }
}
