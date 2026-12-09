using UnityEngine;

namespace FastFoodPrototype
{
    // Standalone scene citizens idle in place. Existing pedestrian/customer drivers own moving actors.
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Animator))]
    public sealed class CitizenAmbientAnimation : MonoBehaviour
    {
        Animator animator;
        static readonly int Grounded = Animator.StringToHash("Grounded");
        static readonly int MotionSpeed = Animator.StringToHash("MotionSpeed");
        static readonly int Speed = Animator.StringToHash("Speed");
        void Start()
        {
            animator = GetComponent<Animator>();
            if (!animator.runtimeAnimatorController) return;
            animator.applyRootMotion = false;
            animator.SetBool(Grounded, true); animator.SetFloat(MotionSpeed, 1);
            if (!GetComponentInParent<TownPedestrians>() && !GetComponentInParent<CustomerActor>())
            {
                animator.SetFloat(Speed, 0);
                animator.Update(0);
                animator.Play(0, 0, Random.value);
            }
        }
    }
}
