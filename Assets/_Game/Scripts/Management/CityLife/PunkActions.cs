using System.Collections;
using System.Linq;
using UnityEngine;
using UnityEngine.AI;
namespace FastFoodPrototype
{
    public sealed class PunkActions:MonoBehaviour
    {
        public CityLifeController city;public PunkActor actor;PunkActor Actor=>actor?actor:city?city.punk:null;public bool Busy {get;private set;}public int Hits {get;private set;}public int Kicks {get;private set;}
        Coroutine routine;CustomerActor threatened;bool wasStopped;
        public string WarningLine {get;private set;}
        public static bool Approach(PunkActor punk,Vector3 target,float radius,out Vector3 point)
        {
            point=default;float best=float.PositiveInfinity;
            for(int i=0;i<8;i++)
            {
                var angle=i*Mathf.PI/4;var desired=target+new Vector3(Mathf.Cos(angle),0,Mathf.Sin(angle))*radius;
                if(!NavMesh.SamplePosition(desired,out var hit,.6f,NavMesh.AllAreas))continue;
                var path=new NavMeshPath();if(!punk.motor.agent.CalculatePath(hit.position,path)||path.status!=NavMeshPathStatus.PathComplete)continue;
                float score=Vector3.Distance(punk.transform.position,hit.position);if(score<best){best=score;point=hit.position;}
            }
            return best<float.PositiveInfinity;
        }
        public bool Smash(PunkDamage selected=null)
        {
            if(Busy||!city.IsDisrupting||city.blockade&&city.blockade.Busy)return false;PunkDamage.Install();
            var target=selected?selected:FindObjectsByType<PunkDamage>(FindObjectsSortMode.None).Where(d=>d.kind!=PunkDamageKind.Door&&!d.Broken&&!d.Discarded).OrderBy(d=>Vector3.Distance(d.transform.position,Actor.transform.position)).FirstOrDefault();
            if(!target||target.kind==PunkDamageKind.Door||target.Broken||target.Discarded)return false;
            routine=StartCoroutine(Attack(target));return true;
        }
        IEnumerator Attack(PunkDamage target)
        {
            Busy=true;var punk=Actor;
            try
            {
                var renderers=target.GetComponentsInChildren<Renderer>();var center=renderers.Length>0?renderers[0].bounds.center:target.transform.position;center.y=punk.transform.position.y;
                if(!Approach(punk,center,target.kind==PunkDamageKind.Table?1.05f:.85f,out var point))yield break;
                yield return punk.motor.WalkTo(point);if(!punk.motor.Arrived)yield break;
                for(int i=0;i<4&&target&&target.gameObject.activeInHierarchy&&city.IsDisrupting;i++)
                {
                    bool kick=i%2==1;punk.Attack(target.transform,kick,1.1f);if(kick)Kicks++;else Hits++;
                    yield return new WaitForSeconds(.65f);
                    if(i==1&&!target.Broken){target.Break();city.data.vandalismCount++;city.Tell("Punk đã phá hỏng "+target.Title.ToLowerInvariant()+". "+target.Hint);}
                    yield return new WaitForSeconds(.45f);
                }
            }
            finally{punk.StopAttack();Busy=false;routine=null;}
        }
        public bool Scare(CustomerActor selected=null)
        {
            if(Busy||!city.IsDisrupting||city.blockade&&city.blockade.Busy)return false;
            var target=selected?selected:FindObjectsByType<CustomerActor>(FindObjectsSortMode.None).Where(c=>!c.Frightened&&c.Phase!=CustomerPhase.Leaving).OrderBy(c=>Vector3.Distance(c.transform.position,Actor.transform.position)).FirstOrDefault();
            if(!target||target.Frightened)return false;routine=StartCoroutine(Warn(target));return true;
        }
        IEnumerator Warn(CustomerActor customer)
        {
            Busy=true;var punk=Actor;
            try
            {
                for(int i=0;i<2;i++)
                {
                    if(!customer||customer.Frightened||customer.Phase==CustomerPhase.Leaving)yield break;
                    if(!Approach(punk,customer.transform.position,1.1f,out var point))yield break;
                    yield return punk.motor.WalkTo(point);if(!punk.motor.Arrived)yield break;
                    if(!customer)yield break;if(Vector3.Distance(punk.transform.position,customer.transform.position)<2.6f)break;
                }
                if(!customer||Vector3.Distance(punk.transform.position,customer.transform.position)>2.6f)yield break;
                threatened=customer;
                if(customer.agent&&customer.agent.enabled&&customer.agent.isOnNavMesh){wasStopped=customer.agent.isStopped;customer.agent.isStopped=true;}
                var face=customer.transform.position-punk.transform.position;face.y=0;if(face.sqrMagnitude>.01f)punk.transform.rotation=Quaternion.LookRotation(face);
                WarningLine="Muốn yên thân thì ra khỏi quán ngay!";punk.talkable.Say(WarningLine,4);punk.Gesture();
                yield return new WaitForSeconds(2);
                if(customer&&!customer.Frightened){customer.ScaredAway("Tôi không dám ở lại nữa!");city.data.scaredCustomers++;}
            }
            finally{ReleaseCustomer();punk.StopGesture();Busy=false;routine=null;}
        }
        void ReleaseCustomer()
        {
            if(threatened&&!threatened.Frightened&&threatened.agent&&threatened.agent.enabled&&threatened.agent.isOnNavMesh)threatened.agent.isStopped=wasStopped;
            threatened=null;
        }
        public void Cancel(){ReleaseCustomer();if(city&&Actor)Actor.StopGesture();if(routine!=null)StopCoroutine(routine);routine=null;Busy=false;if(city&&Actor){Actor.StopAttack();Actor.motor.Halt();}}
        void OnDisable(){Cancel();}
    }
}
