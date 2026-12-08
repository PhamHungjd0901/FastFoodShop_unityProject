using UnityEngine;
using System.Collections.Generic;

public sealed class CyclingContact : MonoBehaviour
{
    public Transform bikeRoot;
    public Transform leftPedal, rightPedal, leftCrank, rightCrank;
    public Transform leftGripAnchor, rightGripAnchor;
    public Transform saddleAnchor;
    public Vector3 seatedHipOffset = new Vector3(0, .11f, -.01f);
    public Vector3 groundedRightFoot = new Vector3(.24f, .066f, -.26f);
    public float footTransitionDuration = .35f;
    public Vector3 crankCenter = new Vector3(0, .32f, -.06f);
    public Vector3 leftGrip = new Vector3(-.29f, 1.03f, .511f), rightGrip = new Vector3(.29f, 1.03f, .511f);
    public Vector3 wristOffset = new Vector3(0, .028f, -.05f);
    public float crankRadius = .15f;
    public float leftPedalX = -.13f, rightPedalX = .13f;
    public float initialCrankAngle;
    public bool curlFingers = true;
    public float CurrentCrankAngle { get; private set; }
    public bool IsPedaling { get; private set; }
    float reverseSpeed,reversePhase;
    public bool IsReversing=>reverseSpeed>.05f;
    public void SetReversing(float speed){reverseSpeed=speed;}
    public const string StoppedState = "Seated_Stop";
    public float StopBlend => stopBlend;
    public bool GroundedFootIsRight { get; private set; }
    public Vector3 SeatedHipsTarget => (saddleAnchor ? saddleAnchor.position : bikeRoot.TransformPoint(new Vector3(0,.889f,-.3f))) + bikeRoot.TransformVector(seatedHipOffset);
    public Vector3 GroundedFootTarget => bikeRoot.TransformPoint(new Vector3((GroundedFootIsRight?1:-1)*Mathf.Abs(groundedRightFoot.x),groundedRightFoot.y,groundedRightFoot.z));
    public Vector3 LeftWristTarget => leftWristTarget;
    public Vector3 RightWristTarget => rightWristTarget;
    Animator animator;
    float lastPhase, stopBlend = 1;
    bool wasPedaling, pedalingAllowed, handFramesReady, stopRequested = true;
    Quaternion leftHandFrame, rightHandFrame;
    Vector3 leftPalmNormal, rightPalmNormal;
    Vector3 leftPalmGrip, rightPalmGrip, leftWristTarget, rightWristTarget;
    Vector3 bodyAdjustment;
    sealed class FingerJoint
    {
        public Transform bone;
        public Quaternion rest;
        public Vector3 axis;
        public float bend;
    }
    readonly List<FingerJoint> fingers = new List<FingerJoint>();

    void Awake()
    {
        CurrentCrankAngle = initialCrankAngle;
        GroundedFootIsRight = Mathf.Cos(initialCrankAngle)>=0;
        Initialize();
    }
    void Initialize()
    {
        if (!animator) animator = GetComponent<Animator>();
        if (!animator || !animator.isHuman || handFramesReady) return;
        CalibrateHand(true, out leftHandFrame, out leftPalmNormal);
        CalibrateHand(false, out rightHandFrame, out rightPalmNormal);
        CacheFingers(true, leftPalmNormal); CacheFingers(false, rightPalmNormal);
        foreach(var joint in fingers)joint.bone.localRotation=joint.rest*Quaternion.AngleAxis(joint.bend,joint.axis);
        leftPalmGrip=CalibrateGrip(true);
        rightPalmGrip=CalibrateGrip(false);
        foreach(var joint in fingers)joint.bone.localRotation=joint.rest;
        handFramesReady = true;
    }
    void CalibrateHand(bool left, out Quaternion frame, out Vector3 normal)
    {
        var hand = animator.GetBoneTransform(left ? HumanBodyBones.LeftHand : HumanBodyBones.RightHand);
        var middle = animator.GetBoneTransform(left ? HumanBodyBones.LeftMiddleProximal : HumanBodyBones.RightMiddleProximal);
        var index = animator.GetBoneTransform(left ? HumanBodyBones.LeftIndexProximal : HumanBodyBones.RightIndexProximal);
        var pinky = animator.GetBoneTransform(left ? HumanBodyBones.LeftLittleProximal : HumanBodyBones.RightLittleProximal);
        // The IUH avatar maps wrists, but keeps Vexa's digit bones outside the Humanoid map.
        if(!middle) middle=Digit(hand,left,32);
        if(!index) index=Digit(hand,left,22);
        if(!pinky) pinky=Digit(hand,left,52);
        if (!hand || !middle || !index || !pinky) { frame = Quaternion.identity; normal = Vector3.up; return; }
        var forward = hand.InverseTransformDirection(middle.position - hand.position).normalized;
        var across = hand.InverseTransformDirection(pinky.position - index.position).normalized;
        normal = (left ? Vector3.Cross(across, forward) : Vector3.Cross(forward, across)).normalized;
        frame = Quaternion.LookRotation(forward, normal);
    }
    Vector3 Grip(bool left)
    {
        var anchor = left ? leftGripAnchor : rightGripAnchor;
        return anchor ? anchor.position : bikeRoot.TransformPoint(left ? leftGrip : rightGrip);
    }
    public void RequestState(string state)
    {
        state=ResolveState(state);
        // Keep the lower pedal under one foot; plant the other without turning the crank.
        if(state==StoppedState&&!stopRequested&&stopBlend<.5f)
            GroundedFootIsRight=leftPedal&&rightPedal ? Vector3.Dot(leftPedal.position-rightPedal.position,bikeRoot.up)<=0 : true;
        stopRequested=state==StoppedState;
        pedalingAllowed = state == "Relaxed_Pedal_Seated_Loop" || state == "Idle_To_Riding_Start__01";
        if (!pedalingAllowed) { IsPedaling = false; wasPedaling = false; }
    }
    public static string ResolveState(string state)
    {
        return state=="Riding_To_Stop"||state=="Cycle_Start_Idle" ? StoppedState : state;
    }
    public void Fit(float phase, bool pedaling)
    {
        if (!bikeRoot) return;
        // Clip time resets on transitions. Preserve the physical crank angle when stopped.
        if (pedaling && wasPedaling) CurrentCrankAngle += Mathf.Max(0, phase - lastPhase) * Mathf.PI * 4;
        lastPhase = phase; wasPedaling = pedaling; IsPedaling = pedaling;
        PositionPedal(leftPedal, leftCrank, -1, CurrentCrankAngle);
        PositionPedal(rightPedal, rightCrank, 1, CurrentCrankAngle + Mathf.PI);
    }
    void PositionPedal(Transform pedal, Transform crank, float side, float angle)
    {
        if (!pedal) return;
        var center = crankCenter;
        center.x = side < 0 ? leftPedalX : rightPedalX;
        // At the top of a forward stroke the pedal travels toward the bicycle's front (+Z).
        var tip = center + new Vector3(0, -Mathf.Cos(angle) * crankRadius, -Mathf.Sin(angle) * crankRadius);
        pedal.position = bikeRoot.TransformPoint(tip); pedal.rotation = bikeRoot.rotation;
        if (crank)
        {
            crank.position = bikeRoot.TransformPoint(crankCenter);
            crank.rotation = bikeRoot.rotation * Quaternion.AngleAxis(angle * Mathf.Rad2Deg, Vector3.right);
        }
    }
    void OnAnimatorIK(int layer)
    {
        Initialize();
        if (!animator || !bikeRoot || !handFramesReady) return;
        reversePhase+=reverseSpeed*Time.deltaTime*6;
        var state = animator.GetCurrentAnimatorStateInfo(0);
        bool riding = state.IsName("Relaxed_Pedal_Seated_Loop") || state.IsName("Idle_To_Riding_Start__01");
        bool falling = state.IsName("Death_Right");
        bool stopped = state.IsName(StoppedState);
        if (animator.IsInTransition(0))
        {
            var next = animator.GetNextAnimatorStateInfo(0);
            if (next.IsName(StoppedState) || next.IsName("Death_Right")) riding = false;
            stopped=next.IsName(StoppedState);
            falling |= next.IsName("Death_Right");
        }
        stopBlend=Mathf.MoveTowards(stopBlend,!falling&&(stopRequested||stopped)?1:0,Time.deltaTime/Mathf.Max(.01f,footTransitionDuration));
        Fit(state.normalizedTime, riding && pedalingAllowed && stopBlend<.02f);
        // Seat contact takes priority over hand reach: never lower the pelvis to reach the bar.
        var hips=animator.GetBoneTransform(HumanBodyBones.Hips);
        bodyAdjustment=falling||!hips?Vector3.zero:SeatedHipsTarget-hips.position;
        Hand(AvatarIKGoal.LeftHand, true, falling ? 0 : 1);
        Hand(AvatarIKGoal.RightHand, false, falling ? 0 : 1);
        float feetWeight = falling ? 0 : 1;
        Foot(AvatarIKGoal.LeftFoot, leftPedal, feetWeight);
        Foot(AvatarIKGoal.RightFoot, rightPedal, feetWeight);
        animator.bodyPosition+=bodyAdjustment;
    }
    void Hand(AvatarIKGoal goal, bool left, float weight)
    {
        animator.SetIKPositionWeight(goal, weight);
        // This avatar's Humanoid hand rotation differs from the actual palm bone frame.
        // Align the visible wrist after the arm position solve instead.
        animator.SetIKRotationWeight(goal, 0);
        Vector3 wrist,elbow;
        SolveGrip(left,out wrist,out elbow);
        if(left)leftWristTarget=wrist;else rightWristTarget=wrist;
        animator.SetIKPosition(goal,wrist);
        var hint=left?AvatarIKHint.LeftElbow:AvatarIKHint.RightElbow;
        animator.SetIKHintPositionWeight(hint,weight);
        animator.SetIKHintPosition(hint,elbow);
    }
    Vector3 CalibrateGrip(bool left)
    {
        var hand=animator.GetBoneTransform(left?HumanBodyBones.LeftHand:HumanBodyBones.RightHand);
        var proximal=animator.GetBoneTransform(left?HumanBodyBones.LeftMiddleProximal:HumanBodyBones.RightMiddleProximal);
        var distal=animator.GetBoneTransform(left?HumanBodyBones.LeftMiddleDistal:HumanBodyBones.RightMiddleDistal);
        if(!proximal)proximal=Digit(hand,left,32);
        if(!distal)distal=Digit(hand,left,34);
        if(!hand||!proximal||!distal)return new Vector3(0,-.025f,.115f);
        var frame=left?leftHandFrame:rightHandFrame;
        var center=hand.InverseTransformPoint((proximal.position+distal.position)*.5f);
        return Quaternion.Inverse(frame)*center-Vector3.forward*.01f;
    }
    Quaternion PalmFrame(Vector3 forward)
    {
        var up=Vector3.ProjectOnPlane(bikeRoot.up,forward);
        if(up.sqrMagnitude<.01f)up=Vector3.ProjectOnPlane(-bikeRoot.forward,forward);
        return Quaternion.LookRotation(forward,up.normalized);
    }
    void SolveGrip(bool left,out Vector3 wrist,out Vector3 elbow)
    {
        var hand=animator.GetBoneTransform(left?HumanBodyBones.LeftHand:HumanBodyBones.RightHand);
        var lower=animator.GetBoneTransform(left?HumanBodyBones.LeftLowerArm:HumanBodyBones.RightLowerArm);
        var upper=animator.GetBoneTransform(left?HumanBodyBones.LeftUpperArm:HumanBodyBones.RightUpperArm);
        var grip=Grip(left);
        wrist=grip+bikeRoot.TransformVector(wristOffset);
        elbow=bikeRoot.TransformPoint(new Vector3(left?-.45f:.45f,1.12f,.18f));
        if(!hand||!lower||!upper)return;
        var palm=left?leftPalmGrip:rightPalmGrip;
        float upperLength=Vector3.Distance(upper.position,lower.position);
        float lowerLength=Vector3.Distance(lower.position,hand.position);
        float reach=new Vector3(palm.x,palm.y,lowerLength+palm.z).magnitude;
        var shoulder=upper.position+bodyAdjustment;
        var toGrip=grip-shoulder;
        float distance=Mathf.Clamp(toGrip.magnitude,Mathf.Abs(upperLength-reach)+.001f,upperLength+reach-.001f);
        var direction=toGrip.normalized;
        float along=(upperLength*upperLength-reach*reach+distance*distance)/(2*distance);
        float height=Mathf.Sqrt(Mathf.Max(0,upperLength*upperLength-along*along));
        var pole=Vector3.ProjectOnPlane(elbow-shoulder,direction).normalized;
        elbow=shoulder+direction*along+pole*height;
        var forward=(grip-elbow).normalized;
        // Account for the grip center being inside the fingers, below the palm axis.
        var acrossAndUp=new Vector3(palm.x,palm.y,0);
        for(int i=0;i<5;i++)forward=(grip-elbow-PalmFrame(forward)*acrossAndUp).normalized;
        wrist=elbow+forward*lowerLength;
    }
    void Foot(AvatarIKGoal goal, Transform pedal, float weight)
    {
        animator.SetIKPositionWeight(goal, weight); animator.SetIKRotationWeight(goal, weight * .7f);
        if (!pedal) return;
        var target=pedal.position + bikeRoot.up * .085f;
        bool right=goal==AvatarIKGoal.RightFoot;
        if(IsReversing)
        {
            float phase=reversePhase+(right?0:Mathf.PI);
            target=bikeRoot.TransformPoint(new Vector3(right?.22f:-.22f,.075f+Mathf.Max(0,Mathf.Sin(phase))*.09f,-.12f+Mathf.Cos(phase)*.20f));
        }
        else if(right==GroundedFootIsRight)target=Vector3.Lerp(target,GroundedFootTarget,Mathf.SmoothStep(0,1,stopBlend));
        animator.SetIKPosition(goal,target);
        animator.SetIKRotation(goal, bikeRoot.rotation);
        var hint=right?AvatarIKHint.RightKnee:AvatarIKHint.LeftKnee;
        animator.SetIKHintPositionWeight(hint,weight*.7f);
        animator.SetIKHintPosition(hint,bikeRoot.TransformPoint(new Vector3(right?.32f:-.25f,.62f,.12f)));
    }
    static Transform Digit(Transform hand,bool left,int number)
    {
        if(!hand)return null;
        string name="Base Human"+(left?"L":"R")+"Digit"+number;
        foreach(var t in hand.GetComponentsInChildren<Transform>())if(t.name==name)return t;
        return null;
    }
    void CacheFingers(bool left,Vector3 palmNormal)
    {
        var hand = animator.GetBoneTransform(left ? HumanBodyBones.LeftHand : HumanBodyBones.RightHand);
        var first = left ? HumanBodyBones.LeftIndexProximal : HumanBodyBones.RightIndexProximal;
        for (int finger = 0; finger < 4; finger++)
            for (int joint = 0; joint < 3; joint++)
            {
                var bone = animator.GetBoneTransform((HumanBodyBones)((int)first + finger * 3 + joint));
                if(!bone)bone=Digit(hand,left,(finger+2)*10+joint+2);
                if (!bone) continue;
                var forward = (bone.childCount>0?bone.GetChild(0).position-bone.position:bone.position-bone.parent.position).normalized;
                var axis = Vector3.Cross(forward, -hand.TransformDirection(palmNormal)).normalized;
                fingers.Add(new FingerJoint{bone=bone,rest=bone.localRotation,axis=bone.InverseTransformDirection(axis),bend=joint==1?60:joint==0?40:30});
            }
    }
    void LateUpdate()
    {
        if(!handFramesReady||!animator)return;
        bool falling=animator.GetCurrentAnimatorStateInfo(0).IsName("Death_Right") ||
            (animator.IsInTransition(0)&&animator.GetNextAnimatorStateInfo(0).IsName("Death_Right"));
        if(!falling&&bikeRoot)
        {
            AlignWrist(true);
            AlignWrist(false);
        }
        bool gripping=curlFingers&&!falling;
        foreach(var joint in fingers)
            joint.bone.localRotation=joint.rest*Quaternion.AngleAxis(gripping?joint.bend:0,joint.axis);
    }
    void AlignWrist(bool left)
    {
        var hand=animator.GetBoneTransform(left?HumanBodyBones.LeftHand:HumanBodyBones.RightHand);
        var elbow=animator.GetBoneTransform(left?HumanBodyBones.LeftLowerArm:HumanBodyBones.RightLowerArm);
        if(!hand||!elbow)return;
        var forward=(hand.position-elbow.position).normalized;
        hand.rotation=PalmFrame(forward)*Quaternion.Inverse(left?leftHandFrame:rightHandFrame);
    }
    void OnDisable()
    {
        foreach(var joint in fingers)if(joint.bone)joint.bone.localRotation=joint.rest;
    }
}
