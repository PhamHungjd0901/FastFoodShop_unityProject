using UnityEngine;

namespace FastFoodPrototype
{
    /// <summary>Drives Blender-authored, in-place motions from the existing employee jobs.</summary>
    [DefaultExecutionOrder(160)]
    [DisallowMultipleComponent]
    [RequireComponent(typeof(EmployeeWorker))]
    public sealed class EmployeeAnimationDriver : MonoBehaviour
    {
        public EmployeeWorker worker;
        public StaffMember staff;
        public Animator animator;

        [Min(0f)] public float parameterDampSeconds = .12f;
        [Min(0f)] public float movementDeadZone = .05f;
        [Min(0f)] public float socketFollowSharpness = 28f;
        public Vector3 boxPalmOffset = new Vector3(0f, -.18f, 0f);
        public Vector3 foodPalmOffset = new Vector3(0f, .015f, 0f);
        public Vector3 receiptPalmOffset = new Vector3(0f, .012f, 0f);
        public Vector3 toolPalmOffset = Vector3.zero;
        public bool animateCleaningTool = true;

        public bool IsCarrying { get; private set; }
        /// <summary>Actual planar agent speed, before Animator parameter damping.</summary>
        public float CurrentSpeed { get; private set; }
        public bool RigReady => animator && leftHand && rightHand;

        static readonly int MoveSpeedParameter = Animator.StringToHash("MoveSpeed");
        static readonly int CarryParameter = Animator.StringToHash("Carry");
        enum CarryKind { None, Food, Box, Receipt, Tool }

        CarryKind carryKind;
        Transform leftHand, rightHand, cachedSocket, cleaningTool;
        Transform carriedReceipt;
        Vector3 restingSocketPosition;
        Quaternion restingSocketRotation;
        Animator resolvedAnimator;
        Avatar resolvedAvatar;
        RuntimeAnimatorController resolvedController;
        bool hasSpeedParameter, hasCarryParameter;

        void Awake() => ResolveReferences();
        void OnEnable() => ResolveReferences();
        void Start() => ResolveReferences();

        void ResolveReferences()
        {
            if (!worker) worker = GetComponent<EmployeeWorker>();
            if (!staff) staff = GetComponent<StaffMember>();
            if (!animator)
            {
                foreach (var candidate in GetComponentsInChildren<Animator>(true))
                {
                    if (!candidate.avatar || !candidate.avatar.isHuman) continue;
                    animator = candidate;
                    break;
                }
            }

            if (worker && worker.hand && cachedSocket != worker.hand)
            {
                cachedSocket = worker.hand;
                restingSocketPosition = cachedSocket.localPosition;
                restingSocketRotation = cachedSocket.localRotation;
                cleaningTool = null;
            }

            if (!animator) return;
            animator.applyRootMotion = false;
            animator.enabled = true;
            if (resolvedAnimator != animator || resolvedAvatar != animator.avatar || !leftHand || !rightHand)
            {
                resolvedAnimator = animator;
                resolvedAvatar = animator.avatar;
                leftHand = rightHand = null;
                if (resolvedAvatar && resolvedAvatar.isValid && resolvedAvatar.isHuman)
                {
                    leftHand = animator.GetBoneTransform(HumanBodyBones.LeftHand);
                    rightHand = animator.GetBoneTransform(HumanBodyBones.RightHand);
                }
            }

            if (resolvedController != animator.runtimeAnimatorController)
            {
                resolvedController = animator.runtimeAnimatorController;
                hasSpeedParameter = hasCarryParameter = false;
                if (resolvedController)
                {
                    foreach (var parameter in animator.parameters)
                    {
                        if (parameter.type != AnimatorControllerParameterType.Float) continue;
                        if (parameter.nameHash == MoveSpeedParameter) hasSpeedParameter = true;
                        if (parameter.nameHash == CarryParameter) hasCarryParameter = true;
                    }
                }
            }
        }

        void Update()
        {
            if (!worker || !animator || cachedSocket != worker.hand || resolvedAvatar != animator.avatar
                || resolvedController != animator.runtimeAnimatorController || !RigReady)
                ResolveReferences();

            CurrentSpeed = 0f;
            if (worker && worker.motor && worker.motor.agent)
            {
                var agent = worker.motor.agent;
                if (agent.enabled && agent.isOnNavMesh && !agent.isStopped && !worker.motor.paused
                    && (!staff || !staff.IsPaused))
                {
                    var velocity = agent.velocity;
                    velocity.y = 0f;
                    CurrentSpeed = velocity.magnitude;
                    if (CurrentSpeed < movementDeadZone) CurrentSpeed = 0f;
                }
                if (worker.motor.externalSpeed > 0f) CurrentSpeed = worker.motor.externalSpeed;
            }

            RefreshCarryState();
            if (!animator || !animator.isActiveAndEnabled || !resolvedController) return;
            if (hasSpeedParameter)
                animator.SetFloat(MoveSpeedParameter, CurrentSpeed, parameterDampSeconds, Time.deltaTime);
            if (hasCarryParameter)
                animator.SetFloat(CarryParameter, IsCarrying ? 1f : 0f, parameterDampSeconds, Time.deltaTime);
        }

        void RefreshCarryState()
        {
            carryKind = CarryKind.None;
            carriedReceipt = null;
            if (worker)
            {
                if (worker.Held)
                {
                    var package = worker.Held.GetComponent<DeliveryPackage>();
                    carryKind = package && package.sealedBox ? CarryKind.Box : CarryKind.Food;
                }
                else if (worker.IsCarryingPreparedFood)
                    carryKind = CarryKind.Food;
                else if (staff && staff.sideKind != MealKind.None && staff.sideVisual && staff.sideVisual.activeInHierarchy)
                    carryKind = CarryKind.Food;
                else if (animateCleaningTool && cachedSocket)
                {
                    if (!cleaningTool) cleaningTool = cachedSocket.Find("Prototype cleaning tool");
                    if (cleaningTool && cleaningTool.gameObject.activeInHierarchy) carryKind = CarryKind.Tool;
                }

                // A receipt can remain under the socket while food is being carried: food wins.
                if (carryKind == CarryKind.None && staff && staff.currentTicket && staff.currentTicket.paper && cachedSocket)
                {
                    var paper = staff.currentTicket.paper.transform;
                    if (paper.gameObject.activeInHierarchy && paper.IsChildOf(cachedSocket))
                    {
                        carryKind = CarryKind.Receipt;
                        carriedReceipt = paper;
                    }
                }
            }
            IsCarrying = carryKind != CarryKind.None;
        }

        void LateUpdate()
        {
            // Coroutines may take or release an item after Update; use the current prop here.
            RefreshCarryState();
            if (!cachedSocket) return;
            if (!IsCarrying || !RigReady)
            {
                RestoreSocket();
                return;
            }

            var forward = worker.transform.forward;
            forward.y = 0f;
            var rotation = forward.sqrMagnitude > .0001f ? Quaternion.LookRotation(forward, Vector3.up) : Quaternion.identity;
            Vector3 palmCenter = (leftHand.position + rightHand.position) * .5f;
            Vector3 offset = carryKind == CarryKind.Box ? boxPalmOffset
                : carryKind == CarryKind.Tool ? toolPalmOffset : foodPalmOffset;

            if (carryKind == CarryKind.Receipt && carriedReceipt)
            {
                palmCenter = rightHand.position;
                // The legacy receipt already has an offset under the socket; cancel it so the paper rests on the palm.
                offset = receiptPalmOffset - Vector3.Scale(carriedReceipt.localPosition, cachedSocket.lossyScale);
            }

            var targetPosition = palmCenter + rotation * offset;
            float blend = socketFollowSharpness <= 0f ? 1f : 1f - Mathf.Exp(-socketFollowSharpness * Time.deltaTime);
            cachedSocket.position = Vector3.Lerp(cachedSocket.position, targetPosition, blend);
            // Keep cartons, trays and drinks upright even as wrist bones rotate in the animation.
            cachedSocket.rotation = rotation;
            var cooking = worker.GetComponent<CookingNpcAnimation>();
            if (!cooking || !cooking.props || cooking.IsActive) return;
            Transform dish = worker.Held && worker.Held.IsServingWare ? worker.Held.transform : null;
            if (!dish && staff && staff.sideVisual && staff.sideKind == MealKind.Fries)
            {
                var plate = staff.sideVisual.GetComponentInChildren<FoodPlate>();
                if (plate)
                {
                    var food = staff.sideVisual.transform;
                    plate.Seat(food, rotation);
                    Vector3 center = cooking.Bone(HumanBodyBones.Hips).position + rotation * new Vector3(0, .24f, .40f);
                    food.position += center - plate.transform.position;
                    var localPosition = plate.transform.localPosition;
                    var localRotation = plate.transform.localRotation;
                    cooking.props.HoldServingPlate(plate.transform, center, rotation);
                    plate.transform.SetLocalPositionAndRotation(localPosition, localRotation);
                }
            }
            else if (dish && cooking.Bone(HumanBodyBones.Hips))
                cooking.props.HoldServingPlate(dish, cooking.Bone(HumanBodyBones.Hips).position + rotation * new Vector3(0, .24f, .40f), rotation);
        }

        void RestoreSocket()
        {
            if (!cachedSocket) return;
            cachedSocket.localPosition = restingSocketPosition;
            cachedSocket.localRotation = restingSocketRotation;
        }

        void OnDisable()
        {
            RestoreSocket();
            IsCarrying = false;
            CurrentSpeed = 0f;
            carryKind = CarryKind.None;
        }
    }
}
