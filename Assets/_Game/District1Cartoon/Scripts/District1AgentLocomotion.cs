using UnityEngine;
using UnityEngine.AI;

namespace FastFoodPrototype.District1Cartoon
{
    // District1-only: drives a humanoid locomotion controller (StarterAssets-style "Speed")
    // from the parent's NavMeshAgent, for NPCs whose original model was a static mesh
    // (e.g. the police officer moved by NpcMotor).
    [RequireComponent(typeof(Animator))]
    public sealed class District1AgentLocomotion : MonoBehaviour
    {
        public NavMeshAgent agent;
        Animator animator;
        static readonly int Speed = Animator.StringToHash("Speed");
        static readonly int MotionSpeed = Animator.StringToHash("MotionSpeed");
        static readonly int Grounded = Animator.StringToHash("Grounded");

        void Awake()
        {
            animator = GetComponent<Animator>();
            if (!agent) agent = GetComponentInParent<NavMeshAgent>();
            animator.applyRootMotion = false;
        }

        void Update()
        {
            if (!animator.runtimeAnimatorController) return;
            float speed = agent && agent.enabled && agent.isOnNavMesh && !agent.isStopped ? agent.velocity.magnitude : 0f;
            animator.SetFloat(Speed, speed, .1f, Time.deltaTime);
            animator.SetFloat(MotionSpeed, 1f);
            animator.SetBool(Grounded, true);
        }
    }
}
