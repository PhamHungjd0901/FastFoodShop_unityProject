using UnityEngine;

namespace FastFoodPrototype
{
    [DefaultExecutionOrder(130)]
    [DisallowMultipleComponent]
    public sealed class CookingNpcAnimation : MonoBehaviour
    {
        public Animator animator;
        public CookingMotionLibrary library;
        public EmployeeWorker worker;
        public CustomerActor customer;
        public CookingPlayerAction player;
        public bool HasWorkContact => worker || player && player.IsWorking;
        public Vector3 WorkContact => worker ? worker.WorkContact : player ? player.WorkContact : transform.position;
        public CookingPropContact props;
        public bool IsActive => weight>.001f && motion!=null;
        public CookingTestAction ActiveAction {get;private set;}
        public float MotionTime {get;private set;}
        public float Duration => motion!=null&&motion.clip?motion.clip.length:1;
        public void RestartMotion(){motion=null;weight=0;MotionTime=0;}
        public int ActionChanges {get;private set;}
        Transform[] bones;
        HumanPoseHandler handler;
        HumanPose pose;
        CookingMuscleMotion motion;
        bool[] upperBody;
        float weight;
        bool desired;
        bool stationLocked,previousUpdatePosition;
        int previousPriority;
        Vector3 stationPosition;
        UnityEngine.AI.NavMeshAgent stationAgent;

        public Transform Bone(HumanBodyBones bone)=>bones!=null?bones[(int)bone]:null;
        public void Initialize()
        {
            if(handler!=null||!animator||!animator.avatar||!animator.avatar.isHuman)return;
            bones=new Transform[(int)HumanBodyBones.LastBone];
            for(int i=0;i<bones.Length;i++)bones[i]=animator.GetBoneTransform((HumanBodyBones)i);
            handler=new HumanPoseHandler(animator.avatar,animator.transform);
            pose=new HumanPose{muscles=new float[HumanTrait.MuscleCount]};
            upperBody=new bool[HumanTrait.MuscleCount];
            for(int i=0;i<upperBody.Length;i++)
            {
                var name=HumanTrait.MuscleName[i];
                upperBody[i]=!name.Contains("Leg")&&!name.Contains("Foot")&&!name.Contains("Toes");
            }
            if(!props&&library&&library.handProps)
            {
                var go=Instantiate(library.handProps,transform);go.name="Cooking utensils";
                props=go.GetComponent<CookingPropContact>();props.preview=null;props.npc=this;props.actor=animator;
                props.InitializeRig();
            }
        }
        void Awake(){if(!worker)worker=GetComponent<EmployeeWorker>();if(!customer)customer=GetComponent<CustomerActor>();Initialize();}
        void Update()
        {
            Initialize();desired=false;CookingTestAction next=ActiveAction;
            if(worker&&worker.WorkAnimation.HasValue&&(stationLocked||!worker.motor.IsMoving)){desired=true;next=worker.WorkAnimation.Value;}
            if(player&&player.IsWorking){desired=true;next=player.Action;}
            if(customer&&(customer.Phase==CustomerPhase.Eating||customer.Phase==CustomerPhase.Drinking))
            {desired=true;next=customer.Phase==CustomerPhase.Drinking?CookingTestAction.Drinking:CookingTestAction.EatingLoop;}
            var found=desired&&library?library.Find(next):null;
            if(found!=null&&(motion!=found||weight<=0))
            {motion=found;ActiveAction=next;MotionTime=0;ActionChanges++;if(props)props.Prepare(next);}
            desired&=found!=null;
            if(desired&&worker)
            {
                var agent=worker.motor.agent;
                if(!stationLocked&&agent&&agent.enabled&&agent.isOnNavMesh)
                {stationLocked=true;stationAgent=agent;stationPosition=transform.position;previousUpdatePosition=agent.updatePosition;previousPriority=agent.avoidancePriority;agent.updatePosition=false;agent.avoidancePriority=5;}
                if(stationLocked&&stationAgent.enabled&&stationAgent.isOnNavMesh){transform.position=stationPosition;stationAgent.nextPosition=stationPosition;stationAgent.velocity=Vector3.zero;}
            }
            else ReleaseStation();
            weight=Mathf.MoveTowards(weight,desired?1:0,Time.deltaTime*6);
            if(desired&&(!worker||!worker.IsPaused)&&(!player||!player.IsPaused))MotionTime+=Time.deltaTime;
            if(props)props.gameObject.SetActive(desired);
        }
        void LateUpdate()
        {
            if(handler==null||!IsActive)return;
            var hips=Bone(HumanBodyBones.Hips);var hipPosition=hips.localPosition;var hipRotation=hips.localRotation;
            handler.GetHumanPose(ref pose);
            float time=MotionTime%Duration;
            for(int i=0;i<pose.muscles.Length;i++)
                if(upperBody[i]&&motion.muscles!=null&&i<motion.muscles.Length&&motion.muscles[i]!=null)
                    pose.muscles[i]=Mathf.Lerp(pose.muscles[i],motion.muscles[i].Evaluate(time),weight);
            handler.SetHumanPose(ref pose);
            hips.localPosition=hipPosition;hips.localRotation=hipRotation;
        }
        public void ReleaseWorkstation()=>ReleaseStation();
        void ReleaseStation()
        {
            if(!stationLocked)return;
            if(stationAgent){if(stationAgent.enabled&&stationAgent.isOnNavMesh)stationAgent.nextPosition=transform.position;stationAgent.updatePosition=previousUpdatePosition;stationAgent.avoidancePriority=previousPriority;}
            stationLocked=false;stationAgent=null;
        }
        void OnDisable(){ReleaseStation();if(props)props.gameObject.SetActive(false);}
        void OnDestroy(){ReleaseStation();handler?.Dispose();handler=null;}
    }
}
