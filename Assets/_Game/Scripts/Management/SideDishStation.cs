using UnityEngine;
namespace FastFoodPrototype
{
    public sealed class SideDishStation : KitchenStation
    {
        public MealKind kind;
        public float seconds=5;
        public Vector3 approachOffset=new Vector3(0,0,-1.2f);
        public GameObject cookingVisual,readyVisual;
        public bool busy,ready;
        public float elapsed,cost;
        public StaffMember owner;
        public Vector3 Approach {get {var p=transform.TransformPoint(approachOffset);p.y=.15f;return p;}}
        public override string Prompt=>owner?"Nhân viên đang dùng trạm":ready?"[E] "+(kind==MealKind.Fries?"Đóng phần khoai và lấy ra":"Lấy ly nước đã rót"):busy?"Đang làm · "+Mathf.CeilToInt(seconds-elapsed)+"s":"[E] "+(kind==MealKind.Fries?"Lấy khoai và bắt đầu chiên":"Lấy ly, thêm nước và bắt đầu rót");
        void Update(){if(busy&&!ready){elapsed+=Time.deltaTime;if(elapsed>=seconds)ready=true;}if(cookingVisual)cookingVisual.SetActive(busy&&!ready);if(readyVisual)readyVisual.SetActive(ready);}
        public bool StartBatch(StaffMember member=null)
        {
            if(busy)return false;var meals=MealService.Current;if(!meals.HasIngredients(kind)){ShopDay.Current.hud.Notify("Thiếu "+(kind==MealKind.Fries?"khoai tây":"ly hoặc nước nền")+" trong tủ / kệ bếp.");return false;}
            float previous=ShopDay.Current.ingredientCost;
            if(kind==MealKind.Fries)ShopDay.Current.inventory.Consume(IngredientKind.Potato);
            else {ShopDay.Current.inventory.Consume(IngredientKind.Cup);ShopDay.Current.inventory.Consume(IngredientKind.DrinkBase);}
            cost=ShopDay.Current.ingredientCost-previous;busy=true;ready=false;elapsed=0;owner=member;return true;
        }
        public float Take(){float result=cost;cost=0;busy=ready=false;elapsed=0;owner=null;return result;}
        public void ReturnReady(float value){busy=ready=true;elapsed=seconds;cost=value;owner=null;}
        public override void Interact()
        {
            if(owner){ShopDay.Current.hud.Notify("Nhân viên đang dùng trạm này.");return;}
            if(!ShopDay.Current.burger.carry.HandsFree){ShopDay.Current.hud.Notify("Đặt món đang cầm xuống trước.");return;}
            if(ready)MealService.Current.TakePlayer(this);else if(!busy)StartBatch();
        }
    }
}
