using System.Collections;
using UnityEngine;
using UnityEngine.AI;
namespace FastFoodPrototype
{
    public sealed class NpcMotor : MonoBehaviour
    {
        public NavMeshAgent agent;
        public TMPro.TMP_Text label;
        public bool paused;
        // Đang tự di chuyển ngoài NavMesh (vd giao hàng ngoài phố): tốc độ để hoạt ảnh đi bộ dùng thay cho agent.velocity
        [System.NonSerialized] public float externalSpeed;
        public bool Arrived {get;private set;}
        public string BlockedReason {get;private set;}
        [Min(.1f)] public float pathTimeout=60;
        public float travelSpeedMultiplier=.8f;
        public bool IsMoving=>agent&&agent.enabled&&agent.isOnNavMesh&&agent.velocity.sqrMagnitude>.01f;
        InteractiveDoor[] doors;
        void Awake(){doors=FindObjectsByType<InteractiveDoor>(FindObjectsSortMode.None);}
        void Start(){if(agent)agent.speed*=Mathf.Clamp(travelSpeedMultiplier,.3f,1);pathTimeout=Mathf.Max(60,pathTimeout);}
        void LateUpdate(){if(label&&Camera.main)label.transform.rotation=Quaternion.LookRotation(label.transform.position-Camera.main.transform.position);}
        public bool Place(Vector3 position)
        {
            if(!NavMesh.SamplePosition(position,out var hit,1.5f,NavMesh.AllAreas))return false;
            if(!agent.enabled){transform.position=hit.position;agent.enabled=true;}
            return agent.Warp(hit.position);
        }
        public IEnumerator WalkTo(Vector3 target,bool precise=false)
        {
            Arrived=false;BlockedReason=null;Halt();
            if(ShopDay.Current&&ShopDay.Current.customers&&!ShopDay.Current.customers.EnsureNavigation()&&!(GetComponent<StaffMember>()&&CityLifeController.Current&&CityLifeController.Current.blockade&&CityLifeController.Current.blockade.IsBlocking)){BlockedReason="Chưa tạo được đường đi trong quán.";yield break;}
            if((!agent.enabled||!agent.isOnNavMesh)&&!Place(transform.position)){BlockedReason="Nhân viên đang ngoài vùng đi được.";yield break;}
            if(!NavMesh.SamplePosition(target,out var hit,1.1f,NavMesh.AllAreas)){BlockedReason="Chỗ đứng trước trạm bị chắn; chừa lối rồi nhân viên sẽ thử lại.";yield break;}
            var path=new NavMeshPath();if(!agent.CalculatePath(hit.position,path)||path.status!=NavMeshPathStatus.PathComplete){BlockedReason="Không có đường tới trạm; chừa lối rồi nhân viên sẽ thử lại.";yield break;}
            if(GetComponent<StaffMember>()&&Inside(transform.position)&&Inside(hit.position)&&System.Array.Exists(path.corners,p=>!Inside(p)))
            {BlockedReason="Lối trong quán bị chắn; cần mở lối giữa trạm và nhân viên. Không đi vòng ra ngoài phố.";yield break;}
            float previousStop=agent.stoppingDistance;if(precise)agent.stoppingDistance=.01f;
            try
            {
            float length=0;for(int i=1;i<path.corners.Length;i++)length+=Vector3.Distance(path.corners[i-1],path.corners[i]);
            float travelBudget=Mathf.Max(pathTimeout,length/Mathf.Max(.1f,agent.speed)*3+10);
            agent.autoRepath=true;agent.SetPath(path);yield return null;float elapsed=0,travel=0,stuck=0;var progress=transform.position;
            while(agent.enabled&&agent.isOnNavMesh)
            {
                bool wait=paused;
                foreach(var door in doors)
                {
                    if(!door||!door.gameObject.activeInHierarchy)continue;
                    Vector3 delta=door.transform.position-transform.position;delta.y=0;
                    if(delta.sqrMagnitude<2.6f){door.SetOpen(true);if(!door.IsFullyOpen)wait=true;}
                }
                agent.isStopped=wait;
                if(!paused){elapsed+=Time.deltaTime;travel+=Time.deltaTime;}
                if(elapsed>pathTimeout||travel>travelBudget){BlockedReason="Lối đi hoặc cửa bị chắn quá lâu; đã dừng để thử lại, giữ món đang làm.";break;}
                if(!wait)
                {
                    var actualDelta=transform.position-hit.position;actualDelta.y=0;
                    float tolerance=precise?.06f:agent.stoppingDistance+.12f;
                    if(!agent.pathPending&&actualDelta.sqrMagnitude<=tolerance*tolerance){Arrived=true;break;}
                    if(!agent.pathPending&&agent.pathStatus!=NavMeshPathStatus.PathComplete){BlockedReason="Đường tới trạm vừa bị chặn; sẽ thử lại khi có lối.";break;}
                    if(Vector3.ProjectOnPlane(transform.position-progress,Vector3.up).sqrMagnitude>.01f){progress=transform.position;stuck=0;elapsed=0;}
                    else stuck+=Time.deltaTime;
                    if(stuck>=2)
                    {
                        if(ShopDay.Current&&ShopDay.Current.customers)ShopDay.Current.customers.EnsureNavigation();
                        if(agent.CalculatePath(hit.position,path)&&path.status==NavMeshPathStatus.PathComplete)agent.SetPath(path);
                        else{BlockedReason="Không còn đường tới trạm; chừa lối để làm tiếp.";break;}
                        stuck=0;
                    }
                }
                yield return null;
            }
            if(agent.enabled&&agent.isOnNavMesh){agent.ResetPath();agent.isStopped=true;agent.velocity=Vector3.zero;}
            }
            finally{if(agent){agent.stoppingDistance=previousStop;if(agent.enabled&&agent.isOnNavMesh){agent.ResetPath();agent.isStopped=true;}}}
        }
        public void Halt(){if(agent&&agent.enabled&&agent.isOnNavMesh){agent.ResetPath();agent.isStopped=true;}}
        static bool Inside(Vector3 point)=>point.x>-18&&point.x<12&&point.z>.4f&&point.z<32;
    }
}
