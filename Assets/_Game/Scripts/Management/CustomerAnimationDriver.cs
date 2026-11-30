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
            animator.avatar = null;
            Mesh baked = null;
            try
            {
                motions.seated.SampleAnimation(animator.gameObject, 0);
                Transform pelvis = null;
                foreach (var bone in bones) if (bone.name == "pelvis") { pelvis = bone; break; }
                if (!pelvis) return SeatedContactOffset = .62f;
                float bottom = float.PositiveInfinity;
                baked = new Mesh();
                // Use the underside of the trousers near the rear of the hips,
                // not the pelvis joint or the feet. BakeMesh includes this NPC's
                // actual skinned pose; TransformPoint includes its visual scale.
                foreach (var renderer in animator.GetComponentsInChildren<SkinnedMeshRenderer>())
                {
                    if (!renderer.name.Contains("Pants")) continue;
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
            animator.avatar = null;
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
            CurrentClip.SampleAnimation(animator.gameObject, time);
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
    }
}
