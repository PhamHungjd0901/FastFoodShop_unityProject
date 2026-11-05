using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

namespace FastFoodPrototype
{
    /// <summary>
    /// Hành động của nhân vật góc nhìn thứ 3: click chuột trái = đấm, E vào cửa = hai tay đẩy cửa.
    /// Animation lấy từ Assets/_Game/Models/Player/Player_Anims.fbx (làm bằng Blender).
    /// </summary>
    public sealed class PlayerActions : MonoBehaviour
    {
        public FPSController controller;
        public PlayerInteraction interaction;
        public Animator animator;

        [Header("Đấm")]
        public float punchCooldown = 0.5f;
        [Tooltip("Thời điểm nắm đấm chạm tới (giây sau khi bấm).")] public float punchImpactDelay = 0.28f;
        public float punchReach = 0.85f;
        public float punchRadius = 0.4f;
        public float punchForce = 3.5f;

        [Header("Đẩy cửa")]
        [Tooltip("Cửa bật ra lúc hai tay chạm cửa (giây sau khi bấm E).")] public float pushOpenDelay = 0.38f;
        public float pushLockTime = 0.8f;
        [Tooltip("Bấm E không nhắm trúng gì vẫn mở được cửa ở gần trong bán kính này.")] public float nearbyDoorRadius = 1.8f;

        public bool IsPushing { get; private set; }
        public event System.Action Punched;

        private static readonly int PunchId = Animator.StringToHash("Punch");
        private static readonly int PunchMovingId = Animator.StringToHash("PunchMoving");
        private static readonly int PushId = Animator.StringToHash("Push");
        private float nextPunch;
        private readonly Collider[] overlap = new Collider[24];

        [Header("Nhảy / vượt chướng ngại (Space)")]
        [Tooltip("Tầm dò vật cản phía trước (m).")] public float probeDistance = 1.3f;
        [Tooltip("Thấp hơn mức này thì chỉ nhảy thường.")] public float minObstacleHeight = 0.3f;
        [Tooltip("Vật cao tới đây (≈ eo) thì vượt rào: chống tay, đưa chân ngang.")] public float vaultMaxHeight = 1.2f;
        [Tooltip("Cao hơn vaultMaxHeight tới mức này thì với tay bám mép trèo lên.")] public float climbMaxHeight = 2.6f;
        public float vaultMaxDepth = 1f;
        [Tooltip("Vật mỏng hơn mức này (tường) thì trèo qua và nhảy xuống bên kia; dày hơn thì đứng lại trên vật.")] public float climbOverMaxDepth = 0.8f;
        [Tooltip("Độ cao tối đa được phép nhảy xuống ở phía bên kia.")] public float maxDrop = 2.6f;
        [Tooltip("Độ cao vật mẫu khi dựng animation trong Blender (VAULT_REF / CLIMB_REF).")] public float vaultRefTop = 0.9f, climbRefTop = 2f;
        [Tooltip("Tổng root motion (tiến, lên) của từng clip — builder điền từ AnimationClip.")]
        public Vector2 vaultClipMotion = new Vector2(1.75f, 0f), climbUpClipMotion = new Vector2(0.6f, 2f), climbDownClipMotion = new Vector2(0.85f, -2f);
        [Tooltip("Tiến độ theo hướng đi (0→1) theo normalized time của clip — builder lấy từ đường cong RootT.z.")]
        public AnimationCurve vaultForward = AnimationCurve.Linear(0, 0, 1, 1), climbUpForward = AnimationCurve.Linear(0, 0, 1, 1), climbDownForward = AnimationCurve.Linear(0, 0, 1, 1);
        [Tooltip("Khoảng normalized time hai tay chạm vật (IK ghim tay vào mép).")]
        public Vector2 vaultHandWindow = new Vector2(0.2f, 0.58f), climbHandWindow = new Vector2(0.17f, 0.78f);

        public bool IsTraversing { get; private set; }
        public string LastTraversal { get; private set; } = "";

        private static readonly int VaultId = Animator.StringToHash("Vault");
        private static readonly int ClimbUpId = Animator.StringToHash("ClimbUp");
        private static readonly int ClimbDownState = Animator.StringToHash("ClimbDown");
        private static readonly int ClimbOverId = Animator.StringToHash("ClimbOver");
        private static readonly float[] ProbeHeights = { 0.35f, 0.6f, 0.9f, 1.2f, 1.6f, 2.0f };
        private const float BodyRadius = 0.28f;

        private sealed class Phase
        {
            public int state; public Vector3 start; public float D, R, sY; public Vector2 clip; public AnimationCurve forward; public float lastNorm;
        }
        private Phase phase;
        private Vector3 travDir;
        private int handMode; // 0 = không, 1 = tay trái (vault), 2 = hai tay (climb)
        private Vector3 leftHandTarget, rightHandTarget;

        private bool Blocked =>
            !controller || !controller.CanControl || Cursor.lockState != CursorLockMode.Locked || StaffTaskUI.IsModal ||
            interaction && (interaction.placement && interaction.placement.IsPlacing || interaction.computer && interaction.computer.IsVisible);

        private void Update()
        {
            var keyboard = Keyboard.current;
            if (keyboard != null && keyboard.spaceKey.wasPressedThisFrame && !Blocked && !IsPushing && !IsTraversing)
            {
                if (!TryTraverse()) controller.TryJump();
            }
            var mouse = Mouse.current;
            if (mouse == null || !mouse.leftButton.wasPressedThisFrame) return;
            if (Blocked || Time.frameCount == controller.LockFrame || IsPushing || IsTraversing || Time.time < nextPunch) return;
            Punch();
        }

        // ------------------------------------------------------------ vượt chướng ngại
        private bool Own(Collider c) => c.transform.IsChildOf(transform);

        private bool Cast(Vector3 origin, Vector3 dir, float distance, out RaycastHit best)
        {
            best = default; float bestDistance = float.MaxValue; bool found = false;
            foreach (var hit in Physics.RaycastAll(origin, dir, distance, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                if (!Own(hit.collider) && hit.distance < bestDistance) { best = hit; bestDistance = hit.distance; found = true; }
            return found;
        }

        private bool Occupied(Vector3 a, Vector3 b, float radius)
        {
            int count = Physics.OverlapCapsuleNonAlloc(a, b, radius, overlap, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++) if (!Own(overlap[i])) return true;
            return false;
        }

        private bool Clear(Vector3 feet, float height = 1.7f) =>
            !Occupied(feet + Vector3.up * (BodyRadius + 0.05f), feet + Vector3.up * (height - BodyRadius), BodyRadius);

        private bool FindLanding(Vector3 above, float maxDistance, out float y)
        {
            y = 0f;
            if (!Cast(above, Vector3.down, maxDistance, out var hit) || hit.normal.y < 0.7f) return false;
            y = hit.point.y;
            return Clear(hit.point);
        }

        /// <summary>Dò vật cản trước mặt. Thấp ≤ eo: vault; cao hơn: trèo. Trả về false để nhảy thường.</summary>
        public bool TryTraverse()
        {
            if (!controller.IsGrounded || controller.Traversing) return false;
            Transform body = controller.characterModel ? controller.characterModel : transform;
            Vector3 dir = controller.InputDirection.sqrMagnitude > 0.01f ? controller.InputDirection : body.forward;
            dir.y = 0f; dir.Normalize();
            Vector3 p0 = transform.position;

            RaycastHit faceHit = default; float face = float.MaxValue;
            foreach (float h0 in ProbeHeights)
                if (Cast(p0 + Vector3.up * h0, dir, probeDistance, out var hit) && Vector3.Dot(hit.normal, -dir) > 0.5f && hit.distance < face)
                { face = hit.distance; faceHit = hit; }
            if (face == float.MaxValue) return false;
            dir = -faceHit.normal; dir.y = 0f; dir.Normalize();      // vuông góc với mặt vật
            face = Vector3.Dot(faceHit.point - p0, dir);

            // mặt trên: bắt đầu dò từ dưới trần (trong nhà)
            float startHeight = climbMaxHeight + 0.5f;
            if (Cast(p0 + Vector3.up * 1f, Vector3.up, startHeight, out var ceiling)) startHeight = Mathf.Min(startHeight, ceiling.distance + 0.95f);
            if (!Cast(p0 + dir * (face + 0.1f) + Vector3.up * startHeight, Vector3.down, startHeight, out var topHit) || topHit.normal.y < 0.7f) return false;
            float height = topHit.point.y - p0.y;
            if (height < minObstacleHeight || height > climbMaxHeight) return false;

            // độ dày
            float depth = 3f;
            if (Cast(p0 + dir * (face + 3f) + Vector3.up * (height - 0.08f), -dir, 3f, out var back)) depth = Mathf.Max(0.05f, 3f - back.distance);

            Vector3 edge = p0 + dir * face; edge.y = topHit.point.y;
            Vector3 right = Vector3.Cross(Vector3.up, dir);
            Vector3 topMid = edge + dir * Mathf.Min(depth * 0.5f, 0.4f);

            if (height <= vaultMaxHeight && depth <= vaultMaxDepth &&
                FindLanding(p0 + dir * (face + depth + 0.8f) + Vector3.up * (height + 0.3f), height + 0.3f + 1.2f, out float vaultLand) &&
                !Occupied(topMid + Vector3.up * 0.45f, topMid + Vector3.up * 1.0f, 0.25f))
            {
                leftHandTarget = edge + dir * Mathf.Min(0.17f, depth * 0.5f) - right * 0.15f + Vector3.up * 0.03f;
                StartCoroutine(TraverseRoutine("Vault", dir, 1, VaultId, false,
                    new Phase { state = VaultId, D = face + depth + 0.8f, R = vaultLand - p0.y, sY = height / vaultRefTop, clip = vaultClipMotion, forward = vaultForward }));
                return true;
            }

            if (height <= vaultMaxHeight && depth <= vaultMaxDepth) return false; // thấp nhưng không có chỗ tiếp đất / bị chắn: nhảy thường
            leftHandTarget = edge + dir * 0.03f - right * 0.22f + Vector3.up * 0.03f;
            rightHandTarget = edge + dir * 0.03f + right * 0.22f + Vector3.up * 0.03f;
            float top = p0.y + height;
            if (depth <= climbOverMaxDepth &&
                FindLanding(p0 + dir * (face + depth + 0.7f) + Vector3.up * (height + 0.3f), height + 0.3f + maxDrop, out float overLand) &&
                top - overLand <= maxDrop && !Occupied(topMid + Vector3.up * 0.4f, topMid + Vector3.up * 1.1f, 0.25f))
            {
                StartCoroutine(TraverseRoutine("ClimbOver", dir, 2, ClimbUpId, true,
                    new Phase { state = ClimbUpId, D = face + depth * 0.5f, R = height, sY = height / climbRefTop, clip = climbUpClipMotion, forward = climbUpForward },
                    new Phase { state = ClimbDownState, D = depth * 0.5f + 0.7f, R = overLand - top, sY = (top - overLand) / climbRefTop, clip = climbDownClipMotion, forward = climbDownForward }));
                return true;
            }
            Vector3 stand = edge + dir * Mathf.Min(0.4f, depth * 0.5f);
            if (depth >= BodyRadius * 2f && Clear(stand))
            {
                StartCoroutine(TraverseRoutine("ClimbUp", dir, 2, ClimbUpId, false,
                    new Phase { state = ClimbUpId, D = face + Mathf.Min(0.4f, depth * 0.5f), R = height, sY = height / climbRefTop, clip = climbUpClipMotion, forward = climbUpForward }));
                return true;
            }
            return false;
        }

        private float StateTime(int state, out bool active)
        {
            var current = animator.GetCurrentAnimatorStateInfo(0);
            if (current.shortNameHash == state) { active = true; return current.normalizedTime; }
            if (animator.IsInTransition(0))
            {
                var next = animator.GetNextAnimatorStateInfo(0);
                if (next.shortNameHash == state) { active = true; return next.normalizedTime; }
            }
            active = false; return 0f;
        }

        private IEnumerator TraverseRoutine(string label, Vector3 dir, int hands, int trigger, bool over, params Phase[] phases)
        {
            IsTraversing = true;
            LastTraversal = label;
            travDir = dir;
            controller.BeginTraversal();
            controller.FaceDirection(dir, instant: true);
            handMode = hands;
            animator.SetBool(ClimbOverId, over);
            animator.SetTrigger(trigger);
            foreach (var p in phases)
            {
                float t0 = Time.time;
                p.start = transform.position;
                float n = StateTime(p.state, out bool active);
                while (!active && Time.time - t0 < 1f) { yield return null; n = StateTime(p.state, out active); }
                p.lastNorm = Mathf.Min(n, 1f);
                phase = p;
                while (Time.time - t0 < 8f)
                {
                    var current = animator.GetCurrentAnimatorStateInfo(0);
                    bool stillHere = current.shortNameHash == p.state || animator.IsInTransition(0) && animator.GetNextAnimatorStateInfo(0).shortNameHash == p.state;
                    if (!stillHere || current.shortNameHash == p.state && current.normalizedTime >= 0.999f) break;
                    yield return null;
                }
                phase = null;
                transform.position = p.start + dir * p.D + Vector3.up * p.R; // chốt đúng đích
                if (p.state == ClimbUpId) handMode = 0;
            }
            handMode = 0;
            animator.ResetTrigger(trigger);
            animator.SetBool(ClimbOverId, false);
            controller.EndTraversal();
            IsTraversing = false;
        }

        /// <summary>Gọi từ PlayerAnimatorRelay.OnAnimatorMove: dời Player theo root motion đã co giãn theo vật cản.</summary>
        public void ApplyRootMotion(Animator source)
        {
            if (phase == null) return;
            float norm = StateTime(phase.state, out bool active);
            if (!active) return;
            norm = Mathf.Min(norm, 1f);
            float dNorm = Mathf.Max(0f, norm - phase.lastNorm);
            phase.lastNorm = Mathf.Max(phase.lastNorm, norm);
            float scale = Mathf.Max(0.01f, source.humanScale);
            Vector3 delta = source.deltaPosition;
            // Tiến: đặt thẳng theo đường cong của clip (0→1) nhân quãng cần đi → luôn tới đúng đích, không trôi.
            float progress = phase.forward != null && phase.forward.length > 1 ? phase.forward.Evaluate(norm) : norm;
            float wantForward = phase.D * progress;
            float haveForward = Vector3.Dot(transform.position - phase.start, travDir);
            // Dọc: root motion (theo bàn chân) co giãn theo độ cao vật + hiệu chỉnh để tới đúng độ cao đích.
            float clipUp = phase.clip.y * scale;
            transform.position += travDir * (wantForward - haveForward)
                                + Vector3.up * (delta.y * phase.sY + (phase.R - clipUp * phase.sY) * dNorm);
        }

        /// <summary>Gọi từ PlayerAnimatorRelay.OnAnimatorIK: ghim tay vào mép vật trong lúc chống/bám.</summary>
        public void ApplyHandIK(Animator source, int layer)
        {
            float left = 0f, right = 0f;
            if (layer == 0 && handMode != 0)
            {
                int state = handMode == 1 ? VaultId : ClimbUpId;
                Vector2 window = handMode == 1 ? vaultHandWindow : climbHandWindow;
                float norm = StateTime(state, out bool active);
                if (active)
                {
                    const float ramp = 0.06f;
                    float w = Mathf.Clamp01((norm - window.x) / ramp) * Mathf.Clamp01((window.y - norm) / ramp);
                    left = w;
                    right = handMode == 2 ? w : 0f;
                }
            }
            source.SetIKPositionWeight(AvatarIKGoal.LeftHand, left);
            source.SetIKPositionWeight(AvatarIKGoal.RightHand, right);
            if (left > 0f) source.SetIKPosition(AvatarIKGoal.LeftHand, leftHandTarget);
            if (right > 0f) source.SetIKPosition(AvatarIKGoal.RightHand, rightHandTarget);
        }

        public void Punch()
        {
            nextPunch = Time.time + punchCooldown;
            Transform aim = interaction ? interaction.fpsCamera.transform : controller.cameraTransform;
            controller.FaceDirection(aim.forward, instant: true);
            if (animator) animator.SetTrigger(controller.Speed > 0.3f ? PunchMovingId : PunchId);
            StartCoroutine(PunchImpact());
        }

        private IEnumerator PunchImpact()
        {
            yield return new WaitForSeconds(punchImpactDelay);
            Transform body = controller.characterModel ? controller.characterModel : transform;
            Vector3 center = body.position + Vector3.up * 1.35f + body.forward * punchReach;
            int count = Physics.OverlapSphereNonAlloc(center, punchRadius, overlap, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                var col = overlap[i];
                if (col.transform.IsChildOf(transform)) continue;
                var body3d = col.attachedRigidbody;
                if (body3d && !body3d.isKinematic)
                    body3d.AddForceAtPosition(body.forward * punchForce, col.ClosestPoint(center), ForceMode.Impulse);
                col.SendMessageUpwards("OnPunched", body.forward, SendMessageOptions.DontRequireReceiver);
            }
            Punched?.Invoke();
        }

        /// <summary>Gọi khi bấm E vào một cửa: nhân vật quay về phía cửa, đẩy hai tay rồi cửa mới mở.</summary>
        public void PushDoor(InteractiveDoor door)
        {
            if (!door || IsPushing || IsTraversing) return;
            StartCoroutine(PushRoutine(door));
        }

        /// <summary>Bấm E mà tia ngắm không trúng gì: tìm cửa gần nhất phía trước.</summary>
        public bool PushNearestDoor()
        {
            if (IsPushing || IsTraversing) return false;
            Transform body = controller.characterModel ? controller.characterModel : transform;
            InteractiveDoor best = null; float bestScore = float.MaxValue;
            int count = Physics.OverlapSphereNonAlloc(transform.position + Vector3.up * 1f, nearbyDoorRadius, overlap, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Collide);
            for (int i = 0; i < count; i++)
            {
                var door = overlap[i].GetComponentInParent<InteractiveDoor>();
                if (!door) continue;
                Vector3 to = overlap[i].ClosestPoint(transform.position + Vector3.up) - transform.position; to.y = 0f;
                float score = to.magnitude - Vector3.Dot(to.normalized, body.forward) * 0.5f;
                if (score < bestScore) { bestScore = score; best = door; }
            }
            if (!best) return false;
            PushDoor(best);
            return true;
        }

        private IEnumerator PushRoutine(InteractiveDoor door)
        {
            IsPushing = true;
            Vector3 target = door.leaf ? door.leaf.position : door.transform.position;
            var col = door.GetComponentInChildren<Collider>();
            if (col) target = col.ClosestPoint(transform.position + Vector3.up);
            controller.FaceDirection(target - transform.position, instant: true);
            controller.LockMovement(pushLockTime);
            if (animator) animator.SetTrigger(PushId);
            yield return new WaitForSeconds(pushOpenDelay);
            if (door) door.OpenAwayFrom(transform.position);
            yield return new WaitForSeconds(Mathf.Max(0f, pushLockTime - pushOpenDelay));
            IsPushing = false;
        }
    }
}
