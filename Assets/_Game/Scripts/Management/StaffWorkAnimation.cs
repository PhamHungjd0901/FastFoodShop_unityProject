using UnityEngine;

namespace FastFoodPrototype
{
    // Add hand gestures after the humanoid locomotion pose, before the carry socket follows the hands.
    [DefaultExecutionOrder(95)]
    [RequireComponent(typeof(EmployeeAnimationDriver))]
    public sealed class StaffWorkAnimation : MonoBehaviour
    {
        public enum WorkPose { Idle, Walking, Carrying, Cooking, Preparing, TakingOrder, Cleaning, Stocking }
        public WorkPose CurrentPose { get; private set; }
        EmployeeAnimationDriver driver;
        EmployeeWorker worker;
        StaffMember staff;
        float weight, phase;
        void Awake() { driver=GetComponent<EmployeeAnimationDriver>();worker=GetComponent<EmployeeWorker>();staff=GetComponent<StaffMember>(); }
        void LateUpdate()
        {
            var cooking=GetComponent<CookingNpcAnimation>();if(cooking&&cooking.IsActive)return;
            if (!driver || !driver.RigReady || !worker) return;
            bool moving=driver.CurrentSpeed>.05f;
            bool paused=worker.IsPaused || staff && staff.IsPaused;
            bool carrying=driver.IsCarrying;
            CurrentPose=moving?WorkPose.Walking:WorkPose.Idle;
            var agent=worker.motor ? worker.motor.agent : null;
            bool atStation=!moving && (!agent || !agent.enabled || !agent.isOnNavMesh || !agent.pathPending && agent.remainingDistance<=agent.stoppingDistance+.2f);
            var tool=worker.hand ? worker.hand.Find("Prototype cleaning tool") : null;
            if (carrying) CurrentPose=WorkPose.Carrying;
            if (!paused && atStation)
            {
                if(tool && tool.gameObject.activeInHierarchy) CurrentPose=WorkPose.Cleaning;
                else if(staff && staff.IsBusy && staff.activity.Contains("Đang nghe")) CurrentPose=WorkPose.TakingOrder;
                else if(!carrying && worker.IsBusy && (worker.Job==EmployeeJob.CookMeat || worker.Job==EmployeeJob.MakeBurger))
                {
                    var flow=worker.workflow ? worker.workflow : worker.day.burger;
                    CurrentPose=flow && (flow.Step==BurgerStep.FirstSide || flow.Step==BurgerStep.SecondSide || flow.Step==BurgerStep.FlipRequired)?WorkPose.Cooking:WorkPose.Preparing;
                }
                else if(staff && staff.sideStation && staff.sideKind==MealKind.None && staff.sideStation.busy) CurrentPose=WorkPose.Preparing;
                else if(worker.IsBusy && worker.Job==EmployeeJob.TransferStock && !carrying) CurrentPose=WorkPose.Stocking;
            }
            float desired=CurrentPose==WorkPose.Idle || CurrentPose==WorkPose.Walking?0:1;
            weight=Mathf.MoveTowards(weight,desired,Time.deltaTime*5);
            if(weight<=0)return;
            if(!paused)phase+=Time.deltaTime;
            float wave=Mathf.Sin(phase*4), wave2=Mathf.Sin(phase*4+1.2f);
            var left=new Vector3(-.17f,1.07f,.43f);var right=new Vector3(.17f,1.07f,.43f);
            switch(CurrentPose)
            {
                case WorkPose.Cooking: left+=new Vector3(0,.02f,.03f);right+=new Vector3(wave*.1f,.08f+wave2*.025f,.08f);break;
                case WorkPose.Preparing: left+=new Vector3(0,.025f,.02f);right+=new Vector3(wave*.07f,wave2*.055f,.035f);break;
                case WorkPose.TakingOrder: left=new Vector3(-.13f,1.14f,.3f);right=new Vector3(.12f+wave*.035f,1.21f,.37f);break;
                case WorkPose.Cleaning: left=new Vector3(-.1f,.98f,.39f+wave*.13f);right=new Vector3(.12f,1.14f,.43f+wave*.13f);break;
                case WorkPose.Stocking: left.y+=wave*.065f;right.y+=wave*.065f;break;
            }
            Arm(true,transform.TransformPoint(left));Arm(false,transform.TransformPoint(right));
        }
        void Arm(bool left,Vector3 target)
        {
            var a=driver.animator;
            var upper=a.GetBoneTransform(left?HumanBodyBones.LeftUpperArm:HumanBodyBones.RightUpperArm);
            var lower=a.GetBoneTransform(left?HumanBodyBones.LeftLowerArm:HumanBodyBones.RightLowerArm);
            var hand=a.GetBoneTransform(left?HumanBodyBones.LeftHand:HumanBodyBones.RightHand);
            if(!upper||!lower||!hand)return;
            target=Vector3.Lerp(hand.position,target,weight);
            var shoulder=upper.position;float l1=Vector3.Distance(shoulder,lower.position),l2=Vector3.Distance(lower.position,hand.position);
            var delta=target-shoulder;float distance=Mathf.Clamp(delta.magnitude,Mathf.Abs(l1-l2)+.001f,l1+l2-.002f);
            var direction=delta.normalized;
            var bend=Vector3.ProjectOnPlane(transform.right*(left?-1:1)-transform.forward*.3f,direction).normalized;
            float along=(l1*l1-l2*l2+distance*distance)/(2*distance);
            var elbow=shoulder+direction*along+bend*Mathf.Sqrt(Mathf.Max(0,l1*l1-along*along));
            upper.rotation=Quaternion.FromToRotation(lower.position-shoulder,elbow-shoulder)*upper.rotation;
            lower.rotation=Quaternion.FromToRotation(hand.position-lower.position,target-lower.position)*lower.rotation;
        }
    }
}
