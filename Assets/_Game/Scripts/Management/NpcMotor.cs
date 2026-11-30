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
        public bool Arrived {get;private set;}
        InteractiveDoor[] doors;
        void Awake(){doors=FindObjectsByType<InteractiveDoor>(FindObjectsSortMode.None);}
        void LateUpdate(){if(label&&Camera.main)label.transform.rotation=Quaternion.LookRotation(label.transform.position-Camera.main.transform.position);}
        public bool Place(Vector3 position)
        {
            if(!NavMesh.SamplePosition(position,out var hit,1.5f,NavMesh.AllAreas))return false;
            if(!agent.enabled){transform.position=hit.position;agent.enabled=true;}
            return agent.Warp(hit.position);
        }
        public IEnumerator WalkTo(Vector3 target)
        {
            Arrived=false;
            if((!agent.enabled||!agent.isOnNavMesh)&&!Place(transform.position))yield break;
            if(!NavMesh.SamplePosition(target,out var hit,1.1f,NavMesh.AllAreas))yield break;
            var path=new NavMeshPath();if(!agent.CalculatePath(hit.position,path)||path.status!=NavMeshPathStatus.PathComplete)yield break;
            agent.SetPath(path);float elapsed=0;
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
                if(!wait)
                {
                    elapsed+=Time.deltaTime;
                    if(!agent.pathPending&&agent.remainingDistance<=agent.stoppingDistance+.12f){Arrived=true;break;}
                    if(elapsed>35||(!agent.pathPending&&agent.pathStatus!=NavMeshPathStatus.PathComplete))break;
                }
                yield return null;
            }
            if(agent.enabled&&agent.isOnNavMesh){agent.ResetPath();agent.isStopped=true;agent.velocity=Vector3.zero;}
        }
        public void Halt(){if(agent&&agent.enabled&&agent.isOnNavMesh){agent.ResetPath();agent.isStopped=true;}}
    }
}
