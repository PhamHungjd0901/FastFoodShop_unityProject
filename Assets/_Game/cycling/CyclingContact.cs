using UnityEngine;

public sealed class CyclingContact : MonoBehaviour
{
    public Transform bikeRoot;
    public Transform leftPedal, rightPedal, leftCrank, rightCrank;
    public Vector3 crankCenter=new Vector3(0,.32f,-.06f);
    public Vector3 leftGrip=new Vector3(-.29f,1.045f,.51f),rightGrip=new Vector3(.29f,1.045f,.51f);
    public float crankRadius=.15f;
    Animator animator;
    void Awake(){animator=GetComponent<Animator>();}
    public void Fit(float phase,bool pedaling)
    {
        if(!bikeRoot)return;
        float angle=phase*Mathf.PI*4;
        PositionPedal(leftPedal,leftCrank,-1,angle);
        PositionPedal(rightPedal,rightCrank,1,angle+Mathf.PI);
    }
    void PositionPedal(Transform pedal,Transform crank,float side,float angle)
    {
        if(!pedal)return;
        Vector3 center=crankCenter+Vector3.right*(side*.145f);
        Vector3 tip=center+new Vector3(0,-Mathf.Cos(angle)*crankRadius,Mathf.Sin(angle)*crankRadius);
        pedal.position=bikeRoot.TransformPoint(tip);pedal.rotation=bikeRoot.rotation;
        if(crank)
        {
            crank.position=bikeRoot.TransformPoint((center+tip)*.5f);
            crank.rotation=bikeRoot.rotation*Quaternion.FromToRotation(Vector3.up,(tip-center).normalized);
        }
    }
    void OnAnimatorIK(int layer)
    {
        if(!animator)animator=GetComponent<Animator>();
        if(!bikeRoot)return;
        var state=animator.GetCurrentAnimatorStateInfo(0);
        bool pedaling=state.IsName("Relaxed_Pedal_Seated_Loop");
        bool holding=pedaling||state.IsName("Cycle_Start_Idle");
        Fit(state.normalizedTime,pedaling);
        Hand(AvatarIKGoal.LeftHand,leftGrip,holding?1:0);
        Hand(AvatarIKGoal.RightHand,rightGrip,holding?1:0);
        Foot(AvatarIKGoal.LeftFoot,leftPedal,pedaling?1:0);
        Foot(AvatarIKGoal.RightFoot,rightPedal,pedaling?1:0);
    }
    void Hand(AvatarIKGoal goal,Vector3 grip,float weight)
    {
        animator.SetIKPositionWeight(goal,weight);animator.SetIKRotationWeight(goal,0);
        animator.SetIKPosition(goal,bikeRoot.TransformPoint(grip));
    }
    void Foot(AvatarIKGoal goal,Transform pedal,float weight)
    {
        animator.SetIKPositionWeight(goal,weight);animator.SetIKRotationWeight(goal,weight*.7f);
        if(!pedal)return;
        animator.SetIKPosition(goal,pedal.position+bikeRoot.up*.085f);
        animator.SetIKRotation(goal,bikeRoot.rotation);
    }
}
