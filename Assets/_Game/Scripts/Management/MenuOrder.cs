using System;
namespace FastFoodPrototype
{
    public enum MealKind { None, Burger, Fries, Drink }
    [Serializable] public sealed class MenuOrder
    {
        public bool burger=true,fries,drink;
        public int Price=>(burger?42:0)+(fries?18:0)+(drink?12:0);
        public bool Wants(MealKind kind)=>kind==MealKind.Burger?burger:kind==MealKind.Fries?fries:kind==MealKind.Drink&&drink;
        public string Summary=>(burger?"Burger":"")+(fries?(burger?" + khoai":"Khoai chiên"):"")+(drink?(burger||fries?" + nước":"Nước uống"):"");
        public static MenuOrder Preset(int n)=>new MenuOrder{burger=n%6!=1&&n%6!=2,fries=n%6==1||n%6==3||n%6==4,drink=n%6==2||n%6==3||n%6==5};
    }
    [Serializable] public sealed class SideStationSave {public string id;public float elapsed,cost;public bool busy,ready;}
    [Serializable] public sealed class DroppedMealSave {public MealKind kind;public float cost;public UnityEngine.Vector3 position;public UnityEngine.Quaternion rotation;}
    [Serializable] public sealed class MealSave {public SideStationSave[] stations;public MealKind held;public float heldCost;public DroppedMealSave[] dropped;}
}
