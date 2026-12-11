using System;
namespace FastFoodPrototype
{
    public enum MealKind { None, Burger, Fries, Drink }
    [Serializable] public sealed class MenuOrder
    {
        public bool burger=true,fries,drink;
        public int Price=>(burger?MenuPrices.Burger:0)+(fries?MenuPrices.Fries:0)+(drink?MenuPrices.Drink:0);
        public bool Wants(MealKind kind)=>kind==MealKind.Burger?burger:kind==MealKind.Fries?fries:kind==MealKind.Drink&&drink;
        public string Summary=>(burger?"Burger":"")+(fries?(burger?" + khoai":"Khoai chiên"):"")+(drink?(burger||fries?" + nước":"Nước uống"):"");
        public static MenuOrder Preset(int n)=>new MenuOrder{burger=n%6!=1&&n%6!=2,fries=n%6==1||n%6==3||n%6==4,drink=n%6==2||n%6==3||n%6==5};
    }
    // Giá bán từng món (mặc định burger 42, khoai 18, nước 12). Người chơi đổi trên máy tính khi quán ĐÓNG (MenuPriceUI);
    // lưu trong DaySaveData.menuPrices. Bán đắt hơn giá gốc thì khách tới thưa hơn (DemandFactor), rẻ hơn thì đông hơn.
    public static class MenuPrices
    {
        public static readonly int[] Defaults={42,18,12};
        public const int Min=1,Max=150;
        public static int Burger=42,Fries=18,Drink=12;
        public static int Get(int item)=>item==0?Burger:item==1?Fries:Drink;
        public static int[] Capture()=>new[]{Burger,Fries,Drink};
        public static void Set(int[] values){if(values==null||values.Length<3)values=Defaults;Burger=UnityEngine.Mathf.Clamp(values[0],Min,Max);Fries=UnityEngine.Mathf.Clamp(values[1],Min,Max);Drink=UnityEngine.Mathf.Clamp(values[2],Min,Max);}
        // Hệ số khách tới theo tổng giá 3 món so với giá gốc: gấp đôi giá -> còn 1/4 lượt khách; giảm giá -> đông hơn (tối đa x1,6)
        public static float DemandFactor(int[] values=null){values=values??Capture();float ratio=(values[0]+values[1]+values[2])/(float)(Defaults[0]+Defaults[1]+Defaults[2]);return UnityEngine.Mathf.Clamp(1/(ratio*ratio),.25f,1.6f);}
        [UnityEngine.RuntimeInitializeOnLoadMethod(UnityEngine.RuntimeInitializeLoadType.SubsystemRegistration)] static void ResetSession()=>Set(Defaults);
    }
    [Serializable] public sealed class SideStationSave {public string id;public float elapsed,cost;public bool busy,ready;}
    [Serializable] public sealed class DroppedMealSave {public MealKind kind;public float cost;public UnityEngine.Vector3 position;public UnityEngine.Quaternion rotation;}
    [Serializable] public sealed class MealSave {public SideStationSave[] stations;public MealKind held;public float heldCost;public DroppedMealSave[] dropped;public ServingTraySave[] servingTrays;public bool[] occupiedCounter;}
}
