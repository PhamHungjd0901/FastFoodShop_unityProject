using System.Linq;
using UnityEngine;

namespace FastFoodPrototype
{
    [DisallowMultipleComponent]
    public sealed class CookingPlayerAction : MonoBehaviour
    {
        public CookingMotionLibrary library;
        FPSController movement;
        IUHThirdPerson third;
        CookingNpcAnimation animationDriver;
        bool previousControl;
        bool engaged;
        SideDishStation sideStation;
        float actionRemaining;
        System.Action<bool> actionFinished;
        Vector3 actionContact;
        public CookingTestAction Action {get;private set;}=CookingTestAction.CuttingLoop;
        public SideDishStation SideStation=>sideStation;
        public bool Cancelled {get;private set;}
        KitchenWorkPoint claimedSite;
        AudioSource choppingAudio;
        public KitchenAppliance Station { get; private set; }
        public bool IsWorking => engaged && (Station ? Station.Item && !Station.Ready : sideStation ? sideStation.busy&&!sideStation.ready : actionRemaining>0);
        public bool IsPaused => ControlsMenu.BlocksGameplay || StaffTaskUI.IsModal;
        public Vector3 WorkContact => Station ? Station.workPoint.position : sideStation ? sideStation.WorkContact : actionContact;
        public bool PlayAt(CookingTestAction action,Vector3 point,float seconds,System.Action<bool> finished=null)
        {
            InitializeAnimation();if(!animationDriver||engaged||!movement||!movement.enabled||!library||!library.Find(action)?.clip)return false;
            previousControl=movement.CanControl;movement.CanControl=false;engaged=true;Cancelled=false;Action=action;actionContact=point;actionRemaining=Mathf.Max(1,seconds);actionFinished=finished;
            animationDriver.RestartMotion();
            var facing=point-transform.position;facing.y=0;if(facing.sqrMagnitude>.01f)transform.rotation=Quaternion.LookRotation(facing);third.visual.localRotation=Quaternion.identity;return true;
        }
        public void BeginSide(SideDishStation station){if(PlayAt(station.kind==MealKind.Fries?CookingTestAction.Pan:CookingTestAction.Pouring,station.WorkContact,station.seconds))sideStation=station;}

        void Awake()
        {
            movement = GetComponent<FPSController>();
            third = GetComponent<IUHThirdPerson>();
            InitializeAnimation();
        }
        public void InitializeAnimation()
        {
            if (!library) library = FindObjectsByType<CookingNpcAnimation>(FindObjectsSortMode.None).Select(a => a.library).FirstOrDefault(l => l);
            if (!third || !library) return;
            animationDriver = GetComponent<CookingNpcAnimation>();
            if (!animationDriver) animationDriver = gameObject.AddComponent<CookingNpcAnimation>();
            animationDriver.animator = third.animator;
            animationDriver.library = library;
            animationDriver.player = this;
            animationDriver.Initialize();
        }
        public bool CanBegin(KitchenAppliance station, out string reason)
        {
            InitializeAnimation();
            if (!movement || !third || !animationDriver || !library) { reason = "Chưa có bộ animation sơ chế cho nhân vật."; return false; }
            if (Station && Station != station) { reason = "Hoàn tất hoặc dừng thớt đang dùng trước."; return false; }
            if (third.HasHandTool) { reason = "Đặt dụng cụ đang cầm xuống trước khi thái."; return false; }
            var site = station.GetComponentInChildren<KitchenWorkPoint>();
            if (!site) { reason = "Thớt chưa có điểm đứng để sơ chế."; return false; }
            if(site.IsOccupiedByOther(this)){reason="Nhân viên đã giữ chỗ thớt này. Chọn thớt trống bên cạnh.";return false;}
            if (Vector3.ProjectOnPlane(transform.position - site.StandPosition, Vector3.up).magnitude > 1.3f)
            { reason = "Tới gần phía trước thớt để bắt đầu thái."; return false; }
            var body = GetComponent<CharacterController>();
            var p = site.StandPosition;
            if(FindObjectsByType<StaffMember>(FindObjectsSortMode.None).Any(s=>Vector3.ProjectOnPlane(s.transform.position-p,Vector3.up).magnitude<.55f))
            {reason="Chờ nhân viên rời chỗ đứng trước thớt hoặc chọn thớt khác.";return false;}
            foreach (var hit in Physics.OverlapCapsule(p + Vector3.up * .32f, p + Vector3.up * (body.height - .32f), body.radius - .015f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                if (!hit.transform.IsChildOf(transform) && hit.bounds.max.y > .25f)
                { reason = "Phía trước thớt đang bị chắn. Cần chừa chỗ đứng để thái."; return false; }
            reason = null; return true;
        }
        public void Begin(KitchenAppliance station)
        {
            if (Station == station) return;
            var site = station.GetComponentInChildren<KitchenWorkPoint>();
            if(!site&&station.process!=KitchenProcess.Cut)
            {
                if(PlayAt(station.process==KitchenProcess.Wash?CookingTestAction.WashingLoop:station.process==KitchenProcess.Fry?CookingTestAction.Pan:CookingTestAction.Grilling,station.workPoint.position,station.duration))Station=station;
                return;
            }
            if(!site||!site.TryClaim(this)){movement.GetComponent<KitchenCarry>().Tell("Thớt đang có người sử dụng.");return;}
            claimedSite=site;
            previousControl = movement.CanControl;
            Station = station;
            actionFinished=null;
            Action=station.process==KitchenProcess.Cut?CookingTestAction.CuttingLoop:station.process==KitchenProcess.Wash?CookingTestAction.WashingLoop:station.process==KitchenProcess.Fry?CookingTestAction.Pan:CookingTestAction.Grilling;
            animationDriver.RestartMotion();
            Cancelled=false;
            engaged = true;
            movement.CanControl = false;
            var body = GetComponent<CharacterController>();
            body.enabled = false;
            transform.position = site.StandPosition;
            var facing = station.workPoint.position - transform.position; facing.y = 0;
            if (facing.sqrMagnitude > .001f) transform.rotation = Quaternion.LookRotation(facing);
            body.enabled = true;
            third.visual.localRotation = Quaternion.identity;
            if (station.process == KitchenProcess.Cut && RestaurantAudio.Current)
                RestaurantAudio.Current.SetLoop(this, RestaurantAudio.Current.chopping, .18f, ref choppingAudio);
        }
        void Update()
        {
            if (!engaged) return;
            if(GameBindings.Pressed(GameAction.Cancel)){Cancelled=true;GameBindings.Consume(GameAction.Cancel);StopWorking();return;}
            if(!Station&&!sideStation&&!IsPaused)actionRemaining=Mathf.Max(0,actionRemaining-Time.deltaTime);
            if (!IsWorking) StopWorking();
        }
        public void StopWorking()
        {
            if (!engaged) return;
            if(claimedSite)claimedSite.Release(this);claimedSite=null;
            Station = null;
            sideStation=null;
            engaged = false;
            if (RestaurantAudio.Current) RestaurantAudio.Current.StopLoop(ref choppingAudio);
            if (movement) movement.CanControl = previousControl;
            var finished=actionFinished;actionFinished=null;
            finished?.Invoke(!Cancelled);
        }
        public void Cancel(){Cancelled=true;StopWorking();}
        void OnDisable() => Cancel();
    }
}
