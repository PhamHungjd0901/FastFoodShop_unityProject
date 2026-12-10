using UnityEngine;
using UnityEngine.AI;

namespace FastFoodPrototype
{
    public sealed class InteractiveDoor : KitchenStation
    {
        public Transform leaf;
        public float openAngle = 100;
        public bool IsOpen { get; private set; }
        private Quaternion closed;
        Transform passageFrame;
        Matrix4x4 closedPanelMatrix;
        Bounds panelBounds;
        bool hasPassage;
        // The panel's closed pose locates the opening even while the leaf is swung open.
        public bool TryGetPassage(out Bounds bounds)
        {
            bounds=default;if(!hasPassage)return false;
            var matrix=(passageFrame?passageFrame.localToWorldMatrix:Matrix4x4.identity)*closedPanelMatrix;
            var x=matrix.MultiplyVector(Vector3.right*panelBounds.size.x);
            var y=matrix.MultiplyVector(Vector3.up*panelBounds.size.y);
            var z=matrix.MultiplyVector(Vector3.forward*panelBounds.size.z);
            bounds=new Bounds(matrix.MultiplyPoint3x4(panelBounds.center),new Vector3(Mathf.Abs(x.x)+Mathf.Abs(y.x)+Mathf.Abs(z.x),Mathf.Abs(x.y)+Mathf.Abs(y.y)+Mathf.Abs(z.y),Mathf.Abs(x.z)+Mathf.Abs(y.z)+Mathf.Abs(z.z)));
            return true;
        }
        public bool IsFullyOpen => IsOpen && Quaternion.Angle(leaf.localRotation, closed * Quaternion.Euler(0, openAngle, 0)) < 1;
        public static bool WaitForPassage(NavMeshAgent agent,InteractiveDoor[] doors)
        {
            if(!agent||!agent.enabled||!agent.isOnNavMesh||agent.pathPending)return false;
            var direction=Vector3.ProjectOnPlane(agent.steeringTarget-agent.transform.position,Vector3.up);if(direction.sqrMagnitude<.0001f)return false;direction.Normalize();
            bool wait=false;
            foreach(var door in doors)
            {
                if(!door||!door.isActiveAndEnabled||!door.TryGetPassage(out var opening))continue;
                var origin=agent.transform.position;if(origin.y>opening.max.y||origin.y+agent.height<opening.min.y)continue;origin.y=opening.center.y;
                float reach=Mathf.Max(1.2f,Mathf.Max(opening.size.x,opening.size.z)+agent.radius+.2f);
                opening.Expand(new Vector3(agent.radius*2,0,agent.radius*2));
                if(!opening.Contains(origin)&&(!opening.IntersectRay(new Ray(origin,direction),out var distance)||distance>Mathf.Max(reach,agent.speed*Time.deltaTime+agent.radius+.3f)))continue;
                door.SetOpen(true);wait|=!door.IsFullyOpen;
            }
            return wait;
        }
        private void Awake()
        {
            // The kit's legacy Animator otherwise writes the closed pose after our rotation each frame.
            var animator = leaf.GetComponent<Animator>(); if (animator) animator.enabled = false;
            closed = leaf.localRotation;
            var panel=leaf.GetComponent<BoxCollider>();
            if(panel)
            {
                passageFrame=leaf.parent;
                closedPanelMatrix=(passageFrame?passageFrame.worldToLocalMatrix:Matrix4x4.identity)*panel.transform.localToWorldMatrix;
                panelBounds=new Bounds(panel.center,panel.size);hasPassage=true;
            }
        }
        public override string Prompt => PunkDamage.Unusable(this)?GetComponent<PunkDamage>().Hint:IsOpen ? "[E] Đóng cửa" : "[E] Mở cửa";
        public override void Interact() => SetOpen(!IsOpen);
        public void SetOpen(bool value) => SetOpen(value, true);
        public void SetOpen(bool value, bool playSound)
        {
            if (PunkDamage.Unusable(this)||IsOpen == value) return;
            if(!value&&TryGetPassage(out var opening))
                foreach(var collider in Physics.OverlapBox(opening.center,opening.extents+new Vector3(.05f,0,.05f),Quaternion.identity,~0,QueryTriggerInteraction.Ignore))
                    if(collider.GetComponentInParent<CustomerActor>()||collider.GetComponentInParent<NpcMotor>()||collider.GetComponentInParent<FPSController>())return;
            IsOpen = value;
            if (playSound && RestaurantAudio.Current) RestaurantAudio.Current.PlayDoor(transform.position);
        }
        public void SnapOpen(bool value) { IsOpen = value; leaf.localRotation = closed * Quaternion.Euler(0,value?openAngle:0,0); }
        private void Update() { leaf.localRotation = Quaternion.RotateTowards(leaf.localRotation, closed * Quaternion.Euler(0, IsOpen ? openAngle : 0, 0), 180 * Time.deltaTime); }
    }
}
