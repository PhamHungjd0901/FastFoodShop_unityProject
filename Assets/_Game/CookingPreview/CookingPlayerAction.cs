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
        public KitchenAppliance Station { get; private set; }
        public bool IsWorking => engaged && Station && Station.Item && !Station.Ready;
        public bool IsPaused => ControlsMenu.BlocksGameplay || StaffTaskUI.IsModal;
        public Vector3 WorkContact => Station ? Station.workPoint.position : transform.position;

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
            previousControl = movement.CanControl;
            Station = station;
            engaged = true;
            movement.CanControl = false;
            var body = GetComponent<CharacterController>();
            body.enabled = false;
            transform.position = site.StandPosition;
            var facing = station.workPoint.position - transform.position; facing.y = 0;
            if (facing.sqrMagnitude > .001f) transform.rotation = Quaternion.LookRotation(facing);
            body.enabled = true;
            third.visual.localRotation = Quaternion.identity;
        }
        void Update()
        {
            if (!engaged) return;
            if(GameBindings.Pressed(GameAction.Cancel)){GameBindings.Consume(GameAction.Cancel);StopWorking();return;}
            if (!Station || !Station.gameObject.activeInHierarchy || !Station.Item || Station.Ready) StopWorking();
        }
        public void StopWorking()
        {
            if (!engaged) return;
            Station = null;
            engaged = false;
            if (movement) movement.CanControl = previousControl;
        }
        void OnDisable() => StopWorking();
    }
}
