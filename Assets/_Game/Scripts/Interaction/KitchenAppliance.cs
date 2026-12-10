using UnityEngine;

namespace FastFoodPrototype
{
    public enum KitchenProcess { Heat, Fry, Cut, Wash }
    public sealed class KitchenAppliance : KitchenStation
    {
        public KitchenProcess process;
        public KitchenCarry carry;
        public Transform workPoint;
        public float duration = 3;
        public StockItem Item { get; private set; }
        public bool Ready { get; private set; }
        private float elapsed;
        private Vector3 itemScale;
        private bool fitted;
        private AudioSource fryingAudio;
        public float Elapsed => elapsed;
        public void Restore(StockItem value, bool ready, float time) { var player=carry?carry.GetComponent<CookingPlayerAction>():null;if(player&&player.Station==this)player.StopWorking();RestoreItemScale();Item = value; Ready = ready; elapsed = time; if (Item) { Item.transform.SetParent(workPoint, false); Item.transform.localPosition = Vector3.zero; FitOnBoard(); } }
        void RestoreItemScale(){if(fitted&&Item)Item.transform.localScale=itemScale;fitted=false;}
        void FitOnBoard()
        {
            if(process!=KitchenProcess.Cut||!Item||!Item.visual)return;
            if(!fitted){itemScale=Item.transform.localScale;fitted=true;}
            Item.transform.localScale=itemScale;Item.transform.localPosition=Vector3.zero;
            var renderers=Item.visual.GetComponentsInChildren<Renderer>();if(renderers.Length==0)return;
            var bounds=renderers[0].bounds;foreach(var renderer in renderers)bounds.Encapsulate(renderer.bounds);
            float width=Mathf.Max(bounds.size.x,bounds.size.y,bounds.size.z);
            if(width>.001f)Item.transform.localScale*=.16f/width;
            bounds=renderers[0].bounds;foreach(var renderer in renderers)bounds.Encapsulate(renderer.bounds);
            Item.transform.position+=workPoint.position-new Vector3(bounds.center.x,bounds.min.y,bounds.center.z);
        }
        bool PlayerWorking => carry&&carry.GetComponent<CookingPlayerAction>()&&carry.GetComponent<CookingPlayerAction>().Station==this;
        public bool NpcUsing
        {
            get
            {
                if(process!=KitchenProcess.Cut||!workPoint)return false;
                var site=GetComponentInChildren<KitchenWorkPoint>();if(site&&site.Occupant is EmployeeWorker)return true;
                foreach(var a in FindObjectsByType<CookingNpcAnimation>(FindObjectsSortMode.None))
                    if(a.worker&&a.props&&a.props.gameObject.activeInHierarchy&&a.IsActive&&
                       (a.ActiveAction==CookingTestAction.CuttingLoop||a.ActiveAction==CookingTestAction.WashingLoop)&&
                       Vector3.Distance(a.worker.WorkContact,workPoint.position)<.25f)return true;
                return false;
            }
        }
        public override string Prompt
        {
            get
            {
                if(Item&&Ready&&carry&&!carry.HandsFree)return "Tay đang bận · Đặt món xuống trước khi lấy thành phẩm";
                if(process==KitchenProcess.Cut)return CuttingPrompt;
                if(Item)return Ready?"[E] Lấy "+Item.Status:"Đang xử lý · "+Mathf.Max(0,Mathf.CeilToInt(duration-elapsed))+" giây";
                if(!carry||!carry.Held)return "Cầm nguyên liệu hoặc dụng cụ phù hợp từ tủ / kệ trước";
                var held=carry.Held;bool valid=process==KitchenProcess.Heat?held.canHeat:process==KitchenProcess.Fry?held.canFry:held.CanWash;
                if(process==KitchenProcess.Wash&&held.ingredient==IngredientKind.Lettuce&&held.washed)return "Rau đã sạch · Mang tới thớt để thái";
                if(!valid||held.processed&&process!=KitchenProcess.Wash)return "Món đang cầm không phù hợp hoặc đã sơ chế xong";
                return "[E] Đặt "+held.displayName+" để "+(process==KitchenProcess.Heat?"nướng / hâm nóng":process==KitchenProcess.Fry?"chiên":"rửa");
            }
        }
        string CuttingPrompt => NpcUsing ? "Nhân viên đang dùng thớt này · Chọn thớt trống bên cạnh" : Item ? Ready ? "[E] Lấy "+Item.Status : PlayerWorking ? "Đang thái "+Item.displayName+" · "+Mathf.CeilToInt(duration-elapsed)+"s · Esc dừng" : "[E] Tiếp tục thái "+Item.displayName
            : carry&&carry.Held ? carry.Held.NeedsWashBeforeCut ? "Rửa rau tại bồn rửa trước khi thái" : carry.Held.canCut&&!carry.Held.processed ? "[E] Đặt "+carry.Held.displayName+" lên thớt và thái" : "Nguyên liệu đang cầm không thể thái" : "Cầm rau/củ đã rửa từ tủ hoặc kệ để thái";
        public override void Interact()
        {
            if(NpcUsing){carry.Tell(CuttingPrompt);return;}
            if (Item)
            {
                if (!Ready)
                {
                    if((process==KitchenProcess.Cut||process==KitchenProcess.Wash)&&!PlayerWorking)
                    {
                        var player=carry.GetComponent<CookingPlayerAction>();
                        if(player)
                        {
                            if(process==KitchenProcess.Wash)player.Begin(this);
                            else if(player.CanBegin(this,out var why))player.Begin(this);
                            else carry.Tell(why);
                        }
                        else carry.Tell("Tới gần phía trước trạm để tiếp tục sơ chế.");
                    }
                    else carry.Tell(Prompt);
                    return;
                }
                if(carry.HandsFree)RestoreItemScale();
                if (carry.TakeFromAppliance(Item)) { Item = null; Ready = false; } else carry.Tell("Cần tay trống để lấy món.");
                return;
            }
            var candidate = carry.Held;
            if (!candidate) { carry.Tell("Cầm một món từ tủ hoặc kệ trước."); return; }
            if(process==KitchenProcess.Cut&&candidate.NeedsWashBeforeCut){carry.Tell("Rửa rau tại bồn rửa trước khi thái.");return;}
            if(process==KitchenProcess.Wash&&candidate.ingredient==IngredientKind.Lettuce&&candidate.washed){carry.Tell("Rau đã sạch. Mang tới thớt để thái.");return;}
            bool valid = process == KitchenProcess.Heat ? candidate.canHeat : process == KitchenProcess.Fry ? candidate.canFry : process == KitchenProcess.Cut ? candidate.canCut : candidate.CanWash;
            if (!valid || candidate.processed && process != KitchenProcess.Wash) { carry.Tell("Món này không phù hợp hoặc đã sơ chế xong."); return; }
            var action=carry.GetComponent<CookingPlayerAction>();
            if(process==KitchenProcess.Cut)
            {
                if(!action){carry.Tell("Chưa có chức năng sơ chế cho nhân vật.");return;}
                if(!action.CanBegin(this,out var reason)){carry.Tell(reason);return;}
            }
            FoodPlate.Remove(candidate.gameObject); Item = carry.Release(); Item.transform.SetParent(workPoint, false); Item.transform.localPosition = Vector3.zero; Item.transform.localRotation = Quaternion.identity;
            Ready = false; elapsed = 0;
            FitOnBoard();
            if(action)action.Begin(this);
        }
        private void Update()
        {
            if (Item && !Ready && process == KitchenProcess.Fry && RestaurantAudio.Current)
                RestaurantAudio.Current.SetLoop(this, RestaurantAudio.Current.frying, .2f, ref fryingAudio);
            else if (RestaurantAudio.Current) RestaurantAudio.Current.StopLoop(ref fryingAudio);
            if (!Item || Ready) return;
            if(process==KitchenProcess.Cut||process==KitchenProcess.Wash){var player=carry?carry.GetComponent<CookingPlayerAction>():null;if(!player||player.Station!=this||!player.IsWorking||player.IsPaused)return;}
            elapsed += Time.deltaTime;
            if (elapsed < duration) return;
            Ready = true;
            if (process == KitchenProcess.Wash)
            {
                // Legacy saves may contain lettuce cut before washing. It must be cut again after washing.
                if(Item.ingredient==IngredientKind.Lettuce&&!Item.washed&&Item.processed)
                {Item.processed=false;Item.visualState=0;Item.ReplaceVisual(Item.rawVisual);}
                Item.washed = true;
            }
            else
            {
                Item.processed = true;
                Item.visualState = process == KitchenProcess.Cut ? 2 : 1;
                Item.ReplaceVisual(process == KitchenProcess.Cut ? Item.cutVisual : Item.cookedVisual);
                FitOnBoard();
                if (Item.storage == FoodStorage.Frozen) Item.storage = FoodStorage.Chilled;
            }
            carry.Tell(stationName + " đã xong. Nhấn E để lấy.");
        }

        void OnDisable() { if (RestaurantAudio.Current) RestaurantAudio.Current.StopLoop(ref fryingAudio); }
    }
}
