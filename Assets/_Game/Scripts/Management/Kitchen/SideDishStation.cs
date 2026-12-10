using UnityEngine;
namespace FastFoodPrototype
{
    public sealed class SideDishStation : KitchenStation
    {
        public MealKind kind;
        public bool requireCarriedPotato;
        public float seconds=5;
        public Vector3 approachOffset=new Vector3(0,0,-1.2f);
        public GameObject cookingVisual,readyVisual;
        public bool busy,ready;
        public float elapsed,cost;
        public StaffMember owner;
        public Transform[] cookingBaskets;
        public KitchenWorkPoint workSite;
        AudioSource fryingAudio;
        public string saveId;
        public string SaveId => string.IsNullOrEmpty(saveId) ? PersistIdentity.Id(this) : saveId;
        public override bool CanInteractFrom(Vector3 position)
        {
            if(!workSite)return true;
            var offset=Vector3.ProjectOnPlane(position-WorkContact,Vector3.up);
            var front=Vector3.ProjectOnPlane(Approach-WorkContact,Vector3.up).normalized;
            return offset.magnitude<=1.5f&&Vector3.Dot(offset,front)>=-.05f;
        }
        public Vector3 WorkContact => workSite?workSite.transform.position:cookingVisual?cookingVisual.transform.position+Vector3.up*(kind==MealKind.Fries?.17f:0):transform.position+Vector3.up;
        public Vector3 Approach {get {if(workSite)return workSite.StandPosition;var p=transform.TransformPoint(approachOffset);p.y=.15f;return p;}}
        public override string Prompt
        {
            get
            {
                if(owner)return "Trạm đang bận · Chờ nhân viên làm xong";
                if(busy&&!ready)return (kind==MealKind.Fries?"Đang chiên khoai":"Đang rót nước")+" · "+Mathf.Max(0,Mathf.CeilToInt(seconds-elapsed))+" giây";
                var carry=ShopDay.Current?ShopDay.Current.burger.carry:null;
                if(requireCarriedPotato&&kind==MealKind.Fries&&!busy)
                    return carry&&carry.Held&&carry.Held.IsRaw(IngredientKind.Potato)?"[E] Bỏ phần khoai đang cầm vào giỏ chiên":"Lấy 1 phần khoai từ tủ bánh / khoai rồi mang tới giỏ chiên";
                if(carry&&!carry.HandsFree)return "Tay đang bận · Đặt món xuống trước";
                if(ready)return "[E] "+(kind==MealKind.Fries?"Lấy phần khoai đã chiên":"Lấy ly nước đã rót");
                var missing=MealService.Current?MealService.Current.MissingIngredients(kind):null;
                if(missing!=null)return "Thiếu "+missing+" · Bổ sung vào tủ / kệ bếp";
                return "[E] "+(kind==MealKind.Fries?"Bắt đầu chiên khoai":"Lấy ly và bắt đầu rót nước");
            }
        }
        public float Progress=>ready?1:busy?Mathf.Clamp01(elapsed/Mathf.Max(.01f,seconds)):0;
        void Update()
        {
            if (busy && !ready && kind == MealKind.Fries && RestaurantAudio.Current)
                RestaurantAudio.Current.SetLoop(this, RestaurantAudio.Current.frying, .2f, ref fryingAudio);
            else if (RestaurantAudio.Current) RestaurantAudio.Current.StopLoop(ref fryingAudio);
            if(busy&&!ready&&(!owner||!owner.IsPaused)){elapsed+=Time.deltaTime*(owner?owner.WorkSpeed:1);if(elapsed>=seconds)ready=true;}
            bool showStationFood=!owner||!owner.worker.WorkAnimation.HasValue;
            if(cookingVisual)cookingVisual.SetActive(busy&&!ready&&showStationFood);
            if(readyVisual)readyVisual.SetActive(ready&&showStationFood);
        }
        public bool StartBatch(StaffMember member=null)
        {
            if(busy)return false;
            if(kind==MealKind.Fries&&requireCarriedPotato)
            {
                float portionCost=0;
                bool supplied=member?member.worker.ConsumeCookingIngredient(IngredientKind.Potato,out portionCost):ShopDay.Current.burger.carry.ConsumeHeld(IngredientKind.Potato,out portionCost);
                if(!supplied){ShopDay.Current.hud.Notify("Phải lấy khoai thật từ tủ rồi bỏ vào giỏ chiên.");return false;}
                ShopDay.Current.ingredientCost+=portionCost;cost=portionCost;busy=true;ready=false;elapsed=0;owner=member;return true;
            }
            var meals=MealService.Current;var missing=meals.MissingIngredients(kind);if(missing!=null){ShopDay.Current.hud.Notify("Thiếu "+missing+" · Bổ sung vào tủ / kệ bếp.");return false;}
            float previous=ShopDay.Current.ingredientCost;
            if(kind==MealKind.Fries)ShopDay.Current.inventory.Consume(IngredientKind.Potato);
            else {ShopDay.Current.inventory.Consume(IngredientKind.Cup);ShopDay.Current.inventory.Consume(IngredientKind.DrinkBase);}
            cost=ShopDay.Current.ingredientCost-previous;busy=true;ready=false;elapsed=0;owner=member;
            if (kind == MealKind.Drink && RestaurantAudio.Current) RestaurantAudio.Current.PlayPouring(WorkContact);
            return true;
        }
        public float Take(){if(RestaurantAudio.Current)RestaurantAudio.Current.StopLoop(ref fryingAudio);float result=cost;cost=0;busy=ready=false;elapsed=0;owner=null;return result;}
        public void ReturnReady(float value){if(RestaurantAudio.Current)RestaurantAudio.Current.StopLoop(ref fryingAudio);busy=ready=true;elapsed=seconds;cost=value;owner=null;}
        void OnDisable(){if(RestaurantAudio.Current)RestaurantAudio.Current.StopLoop(ref fryingAudio);}
        public override void Interact()
        {
            if(owner){ShopDay.Current.hud.Notify("Trạm đang bận · Chờ nhân viên làm xong.");return;}
            var carry=ShopDay.Current.burger.carry;
            bool loadingPotatoes=requireCarriedPotato&&kind==MealKind.Fries&&!busy&&carry.Held&&carry.Held.IsRaw(IngredientKind.Potato);
            if(!carry.HandsFree&&!loadingPotatoes){ShopDay.Current.hud.Notify("Tay đang bận · Đặt món xuống trước.");return;}
            if(busy&&!ready){ShopDay.Current.hud.Notify(Prompt);return;}
            if(ready)MealService.Current.TakePlayer(this);else if(!busy&&StartBatch())ShopDay.Current.burger.carry.GetComponent<CookingPlayerAction>().BeginSide(this);
        }
    }
}
