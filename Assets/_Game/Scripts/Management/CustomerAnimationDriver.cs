using System.Collections.Generic;
using UnityEngine;

namespace FastFoodPrototype
{
    // New motions are baked on the existing rig. The original humanoid controller
    // keeps driving locomotion; seated motions use exact bind-pose bone curves.
    [DefaultExecutionOrder(120)]
    public sealed class CustomerAnimationDriver : MonoBehaviour
    {
        public Animator animator;
        public CustomerMotionSet motions;
        public RuntimeAnimatorController walkingController;
        public bool Walking { get; private set; }
        public AnimationClip CurrentClip { get; private set; }
        public float MotionTime { get; private set; }
        CustomerActor actor;
        Transform[] bones;
        Vector3[] previousPositions;
        Quaternion[] previousRotations;
        readonly HashSet<string> parameters = new HashSet<string>();
        float transition;
        Avatar walkingAvatar;
        CustomerHumanoidMotions humanoidMotions;HumanPoseHandler humanHandler;HumanPose humanPose;
        Vector3 standingHip;Quaternion standingHipRotation;
        bool measuredSeatContact;
        public float SeatedContactOffset { get; private set; }

        public float MeasureSeatedContactOffset()
        {
            if (measuredSeatContact) return SeatedContactOffset;
            if (!animator || !motions || !motions.seated) return .62f;
            var positions = new Vector3[bones.Length];
            var rotations = new Quaternion[bones.Length];
            for (int i = 0; i < bones.Length; i++)
            { positions[i] = bones[i].localPosition; rotations[i] = bones[i].localRotation; }
            var avatar = animator.avatar;
            bool enabled = animator.enabled;
            animator.enabled = false;
            if(humanHandler==null)animator.avatar = null;
            Mesh baked = null;
            try
            {
                if(!SampleHumanoid(motions.seated,0))motions.seated.SampleAnimation(animator.gameObject, 0);
                Transform pelvis = humanHandler!=null?animator.GetBoneTransform(HumanBodyBones.Hips):null;
                foreach (var bone in bones) if (bone.name == "pelvis") { pelvis = bone; break; }
                if (!pelvis) return SeatedContactOffset = .62f;
                float bottom = float.PositiveInfinity;
                baked = new Mesh();
                // Use the underside of the trousers near the rear of the hips,
                // not the pelvis joint or the feet. BakeMesh includes this NPC's
                // actual skinned pose; TransformPoint includes its visual scale.
                foreach (var renderer in animator.GetComponentsInChildren<SkinnedMeshRenderer>())
                {
                    if (humanHandler==null&&!renderer.name.Contains("Pants")) continue;
                    renderer.BakeMesh(baked);
                    foreach (var vertex in baked.vertices)
                    {
                        var world = renderer.transform.TransformPoint(vertex);
                        var delta = world - pelvis.position;
                        float forward = Vector3.Dot(delta, transform.forward);
                        float side = Vector3.Dot(delta, transform.right);
                        if (forward < -.22f || forward > .025f || Mathf.Abs(side) > .19f
                            || delta.y < -.25f || delta.y > .025f) continue;
                        bottom = Mathf.Min(bottom, world.y);
                    }
                    baked.Clear();
                }
                if (float.IsPositiveInfinity(bottom)) bottom = pelvis.position.y - .10f;
                SeatedContactOffset = bottom - transform.position.y;
                measuredSeatContact = true;
                return SeatedContactOffset;
            }
            finally
            {
                for (int i = 0; i < bones.Length; i++)
                { bones[i].localPosition = positions[i]; bones[i].localRotation = rotations[i]; }
                animator.avatar = avatar;
                animator.enabled = enabled;
                if (baked) Destroy(baked);
            }
        }

        public void Configure(CustomerActor owner, GameObject visual, CustomerMotionSet set, RuntimeAnimatorController controller)
        {
            actor = owner;
            motions = set;
            animator = visual.GetComponentInChildren<Animator>(true);
            walkingController = controller;
            if (!animator) return;
            walkingAvatar = animator.avatar;
            if (controller) animator.runtimeAnimatorController = controller;
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            bones = animator.GetComponentsInChildren<Transform>(true);
            previousPositions = new Vector3[bones.Length];
            previousRotations = new Quaternion[bones.Length];
            if (animator.runtimeAnimatorController)
                foreach (var p in animator.parameters) parameters.Add(p.name);
            Walk();
            if(visual.GetComponent<CitizenAmbientAnimation>())
            {
                var config=Resources.Load<CityLifeConfig>("CityLifeConfig");humanoidMotions=config?config.customerMotions:null;
                if(humanoidMotions)
                {
                    humanHandler=new HumanPoseHandler(walkingAvatar,animator.transform);humanPose=new HumanPose{muscles=new float[HumanTrait.MuscleCount]};humanHandler.GetHumanPose(ref humanPose);
                    var hips=animator.GetBoneTransform(HumanBodyBones.Hips);
                    standingHip=animator.transform.InverseTransformPoint(hips.position);standingHipRotation=Quaternion.Inverse(animator.transform.rotation)*hips.rotation;
                }
            }
        }

        public void Walk()
        {
            if (Walking) return;
            Walking = true;
            CurrentClip = null;
            if (animator)
            {
                animator.avatar = walkingAvatar;
                animator.enabled = true;
                animator.Rebind();
                if(parameters.Contains("Grounded"))animator.SetBool("Grounded",true);
                if(parameters.Contains("MotionSpeed"))animator.SetFloat("MotionSpeed",1);
                animator.Update(0);
            }
        }

        public void Play(AnimationClip clip)
        {
            if (!clip || !animator) return;
            if (!Walking && CurrentClip == clip) return;
            for (int i = 0; i < bones.Length; i++)
            {
                previousPositions[i] = bones[i].localPosition;
                previousRotations[i] = bones[i].localRotation;
            }
            Walking = false;
            animator.enabled = false;
            // Humanoid retargeting suppresses generic transform curves even on
            // a disabled Animator. Restore this avatar when locomotion resumes.
            if(humanHandler==null)animator.avatar = null;
            CurrentClip = clip;
            MotionTime = transition = 0f;
        }

        void Update()
        {
            if (!animator || !Walking || !animator.runtimeAnimatorController) return;
            var agent = actor ? actor.agent : null;
            float speed = agent && agent.enabled && agent.isOnNavMesh && !agent.isStopped ? agent.velocity.magnitude : 0f;
            if (parameters.Contains("Speed")) animator.SetFloat("Speed", speed, .1f, Time.deltaTime);
            if (parameters.Contains("MoveSpeed")) animator.SetFloat("MoveSpeed", speed, .1f, Time.deltaTime);
            if (parameters.Contains("MotionSpeed")) animator.SetFloat("MotionSpeed", 1f);
            if (parameters.Contains("Grounded")) animator.SetBool("Grounded", true);
        }

        void LateUpdate()
        {
            if (Walking || !CurrentClip || !animator) return;
            MotionTime += Time.deltaTime;
            transition += Time.deltaTime;
            float time = CurrentClip.isLooping ? MotionTime % CurrentClip.length : Mathf.Min(MotionTime, CurrentClip.length);
            if(!SampleHumanoid(CurrentClip,time))CurrentClip.SampleAnimation(animator.gameObject, time);
            float weight = Mathf.SmoothStep(0, 1, transition / .18f);
            if (weight >= 1f) return;
            for (int i = 0; i < bones.Length; i++)
            {
                // Never move the visual's root while blending the skeleton.
                if (bones[i] == animator.transform) continue;
                bones[i].localPosition = Vector3.Lerp(previousPositions[i], bones[i].localPosition, weight);
                bones[i].localRotation = Quaternion.Slerp(previousRotations[i], bones[i].localRotation, weight);
            }
        }
        bool SampleHumanoid(AnimationClip clip,float time)
        {
            if(humanHandler==null||!humanoidMotions)return false;
            humanHandler.GetHumanPose(ref humanPose);var body=humanPose.bodyPosition;var rotation=humanPose.bodyRotation;
            if(!humanoidMotions.Sample(clip,time,ref humanPose))return false;
            var offset=humanPose.bodyPosition;var turn=humanPose.bodyRotation;
            // Apply muscles in the current actor frame, then anchor the hip explicitly.
            // A moving/scaled street avatar must never retain the old world-space body origin.
            humanPose.bodyPosition=body;humanPose.bodyRotation=rotation;humanHandler.SetHumanPose(ref humanPose);
            var hips=animator.GetBoneTransform(HumanBodyBones.Hips);
            hips.SetPositionAndRotation(animator.transform.TransformPoint(standingHip+offset*animator.humanScale),animator.transform.rotation*standingHipRotation*turn);
            float seated=clip==motions.seated?1:clip==motions.sitDown?Mathf.Clamp01(time/clip.length):clip==motions.standUp?1-Mathf.Clamp01(time/clip.length):0;
            if(seated>0){RestArm(true,hips,seated);RestArm(false,hips,seated);}return true;
        }
        void RestArm(bool left,Transform hips,float weight)
        {
            var upper=animator.GetBoneTransform(left?HumanBodyBones.LeftUpperArm:HumanBodyBones.RightUpperArm);
            var lower=animator.GetBoneTransform(left?HumanBodyBones.LeftLowerArm:HumanBodyBones.RightLowerArm);
            var hand=animator.GetBoneTransform(left?HumanBodyBones.LeftHand:HumanBodyBones.RightHand);
            if(!upper||!lower||!hand)return;
            var forward=animator.transform.forward;var right=animator.transform.right;
            var target=Vector3.Lerp(hand.position,hips.position+forward*.24f+right*(left?-.13f:.13f)+Vector3.up*.04f,weight);
            var shoulder=upper.position;float l1=Vector3.Distance(shoulder,lower.position),l2=Vector3.Distance(lower.position,hand.position);
            var delta=target-shoulder;float distance=Mathf.Clamp(delta.magnitude,Mathf.Abs(l1-l2)+.001f,l1+l2-.003f);var direction=delta.normalized;
            var pole=Vector3.ProjectOnPlane(Vector3.down+right*(left?-.25f:.25f),direction).normalized;
            float along=(l1*l1-l2*l2+distance*distance)/(2*distance);var elbow=shoulder+direction*along+pole*Mathf.Sqrt(Mathf.Max(0,l1*l1-along*along));
            upper.rotation=Quaternion.FromToRotation(lower.position-shoulder,elbow-shoulder)*upper.rotation;
            lower.rotation=Quaternion.FromToRotation(hand.position-lower.position,target-lower.position)*lower.rotation;
            var fingerDirection=(hand.position-lower.position).normalized;var normal=Vector3.ProjectOnPlane(Vector3.down,fingerDirection).normalized;
            if(normal.sqrMagnitude<.01f)normal=forward;
            var localFrame=Quaternion.LookRotation(left?Vector3.left:Vector3.right,Vector3.forward);
            hand.rotation=Quaternion.Slerp(hand.rotation,Quaternion.LookRotation(fingerDirection,normal)*Quaternion.Inverse(localFrame),weight);
        }
        void OnDestroy(){humanHandler?.Dispose();humanHandler=null;}
    }
}
