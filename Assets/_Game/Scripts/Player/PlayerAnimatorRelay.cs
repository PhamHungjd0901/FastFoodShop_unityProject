using UnityEngine;

namespace FastFoodPrototype
{
    /// <summary>
    /// Đặt trên PlayerModel (cùng GameObject với Animator): chuyển root motion và IK sang PlayerActions.
    /// Vì có OnAnimatorMove nên Unity không tự dời model; chỉ khi vượt chướng ngại PlayerActions mới dời Player.
    /// </summary>
    [RequireComponent(typeof(Animator))]
    public sealed class PlayerAnimatorRelay : MonoBehaviour
    {
        public PlayerActions actions;
        private Animator animator;

        private void Awake() => animator = GetComponent<Animator>();
        private void OnAnimatorMove() { if (actions) actions.ApplyRootMotion(animator); }
        private void OnAnimatorIK(int layerIndex) { if (actions) actions.ApplyHandIK(animator, layerIndex); }
    }
}
