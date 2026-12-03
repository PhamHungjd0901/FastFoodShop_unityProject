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
                foreach(var a in FindObjectsByType<CookingNpcAnimation>(FindObjectsSortMode.None))
                    if(a.worker&&a.props&&a.props.gameObject.activeInHierarchy&&a.IsActive&&
                       (a.ActiveAction==CookingTestAction.CuttingLoop||a.ActiveAction==CookingTestAction.WashingLoop)&&
                       Vector3.Distance(a.worker.WorkContact,workPoint.position)<.25f)return true;
                return false;
            }
        }
        public override string Prompt => process==KitchenProcess.Cut ? CuttingPrompt : Item ? Ready ? "[E] Lấy " + Item.Status : "Đang xử lý · " + Mathf.CeilToInt(duration - elapsed) + " giây"
            : "[E] Đặt món phù hợp để " + (process == KitchenProcess.Heat ? "nướng / hâm nóng" : process == KitchenProcess.Fry ? "chiên" : process == KitchenProcess.Cut ? "sơ chế" : "rửa dụng cụ");
        string CuttingPrompt => NpcUsing ? "Nhân viên đang dùng thớt này · Chọn thớt trống bên cạnh" : Item ? Ready ? "[E] Lấy "+Item.Status : PlayerWorking ? "Đang thái "+Item.displayName+" · "+Mathf.CeilToInt(duration-elapsed)+"s · Esc dừng" : "[E] Tiếp tục thái "+Item.displayName
            : carry&&carry.Held ? carry.Held.canCut&&!carry.Held.processed ? "[E] Đặt "+carry.Held.displayName+" lên thớt và thái" : "Nguyên liệu đang cầm không thể thái" : "[E] Cầm rau/củ từ tủ hoặc kệ rồi đặt lên thớt";
        public override void Interact()
        {
            if(NpcUsing){carry.Tell(CuttingPrompt);return;}
            if (Item)
            {
                if (!Ready)
                {
                    if(process==KitchenProcess.Cut&&!PlayerWorking){var player=carry.GetComponent<CookingPlayerAction>();if(player&&player.CanBegin(this,out var why))player.Begin(this);else carry.Tell("Tới gần phía trước thớt để tiếp tục thái.");}
                    else carry.Tell(Prompt);
                    return;
                }
                if(carry.HandsFree)RestoreItemScale();
                if (carry.TakeFromAppliance(Item)) { Item = null; Ready = false; } else carry.Tell("Cần tay trống để lấy món.");
                return;
            }
            var candidate = carry.Held;
            if (!candidate) { carry.Tell("Cầm một món từ tủ hoặc kệ trước."); return; }
            bool valid = process == KitchenProcess.Heat ? candidate.canHeat : process == KitchenProcess.Fry ? candidate.canFry : process == KitchenProcess.Cut ? candidate.canCut : candidate.canWash;
            if (!valid || candidate.processed && process != KitchenProcess.Wash) { carry.Tell("Món này không phù hợp hoặc đã sơ chế xong."); return; }
            var action=carry.GetComponent<CookingPlayerAction>();
            if(process==KitchenProcess.Cut)
            {
                if(!action){carry.Tell("Chưa có chức năng sơ chế cho nhân vật.");return;}
                if(!action.CanBegin(this,out var reason)){carry.Tell(reason);return;}
            }
            Item = carry.Release(); Item.transform.SetParent(workPoint, false); Item.transform.localPosition = Vector3.zero; Item.transform.localRotation = Quaternion.identity;
            Ready = false; elapsed = 0;
            FitOnBoard();
            if(process==KitchenProcess.Cut)action.Begin(this);
        }
        private void Update()
        {
            if (!Item || Ready) return;
            if(process==KitchenProcess.Cut){var player=carry?carry.GetComponent<CookingPlayerAction>():null;if(!player||player.Station!=this||!player.IsWorking||player.IsPaused)return;}
            elapsed += Time.deltaTime;
            if (elapsed < duration) return;
            Ready = true;
            if (process == KitchenProcess.Wash) Item.washed = true;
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
    }
}
