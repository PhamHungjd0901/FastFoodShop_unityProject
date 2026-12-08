using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;

namespace FastFoodPrototype
{
    // Optional adapter: existing shop systems keep the original Player and aiming camera.
    public sealed class IUHThirdPerson : MonoBehaviour
    {
        public FPSController player;
        public Animator animator;
        public Transform visual;
        public Camera followCamera;
        public CameraModeManager modes;
        public PlayerInteraction interaction;
        public Transform toolHand;
        [Min(.1f)] public float walkSpeed = 3.2f;
        [Min(.1f)] public float runSpeed = 6.6f;
        public IUHPickaxe equippedPickaxe;
        public IUHFlashlight equippedFlashlight;
        public bool HasHandTool => equippedPickaxe || equippedFlashlight;
        public bool IsPushing { get; private set; }
        public bool IsInNarrowPassage => passage;
        // Two-handed carry (stock item, plated meal, burger tray): while standing still the body turns back to the aim.
        public bool IsHolding
        {
            get
            {
                var carry = GetComponent<KitchenCarry>();
                if (!carry) return false;
                var flow = carry.PlayerBurger;
                bool platedMeal = MealService.Current && MealService.Current.Held == MealKind.Fries && MealService.Current.HeldVisual;
                bool burgerPlate = flow && (flow.Step == BurgerStep.TrayHeld || flow.Step == BurgerStep.CompleteHeld);
                return carry.Held || platedMeal || burgerPlate;
            }
        }
        public string ContextHint
        {
            get
            {
                if (equippedFlashlight) return "ĐÈN PIN · " + (equippedFlashlight.IsOn ? "ĐANG BẬT" : "ĐANG TẮT") + "\nChuột trái bật / tắt · Chuột phải đặt xuống";
                if (equippedPickaxe) return "ĐANG CẦM CUỐC\nChuột trái cuốc · Chuột phải đặt xuống";
                if (ladder) return "W leo lên · S leo xuống · Thả phím để dừng";
                if (passage) return "Giữ Alt + phím hướng để lách qua khe";
                if (Physics.Raycast(transform.position + Vector3.up * .75f, transform.forward, out var hit, 1.5f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) && hit.collider.GetComponentInParent<IUHPushable>())
                    return "Đến sát thùng · Giữ Shift + W + chuột trái để đẩy";
                foreach (var nearby in Physics.OverlapSphere(transform.position + Vector3.up * .8f, 1, ~0, QueryTriggerInteraction.Collide))
                {
                    var zone = nearby.GetComponentInParent<IUHNarrowPassage>();
                    if (zone && zone.Near(transform.position)) return "KHE HẸP · Alt + phím hướng để lách qua";
                    var stair = nearby.GetComponentInParent<IUHLadder>();
                    if (stair && stair.CanEnter(transform)) return "THANG · Giữ W để leo";
                }
                return null;
            }
        }
        public bool IsClimbing => ladder;
        public float distance = 3.4f;
        public bool MenuOpen => ControlsMenu.IsOpen;
        public bool CanMouseInteract => !MenuOpen && player.CanControl && Cursor.lockState == CursorLockMode.Locked && !Blocked;
        bool Blocked => ControlsMenu.BlocksGameplay || StaffTaskUI.IsModal || BuildMenuUI.IsOpenNow || BuildMenuUI.JustClosed ||
            modes && (modes.IsBuildMode || modes.computer && modes.computer.IsVisible || modes.placement && modes.placement.IsPlacing);
        CharacterController capsule;
        Camera aim;
        int aimMask;
        bool aimEnabled;
        CameraClearFlags aimFlags;
        float fullHeight, fullRadius, actionUntil, rollUntil, nextRoll;
        Vector3 fullCenter, eye;
        string motion;
        string[] states;
        IUHLadder ladder;
        IUHNarrowPassage passage;
        int equippedFrame;
        void Awake()
        {
            capsule = GetComponent<CharacterController>();
            fullHeight = capsule.height; fullCenter = capsule.center; fullRadius = capsule.radius;
            aim = player.cameraTransform.GetComponent<Camera>(); eye = aim.transform.localPosition;
            aimMask = aim.cullingMask; aimFlags = aim.clearFlags; aimEnabled = aim.enabled;
            var preview = animator.GetComponent<IUHAnimationPreview>();
            states = preview.animationStates;
            preview.enabled = false;
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        }
        void Update()
        {
            if (CanMouseInteract && HasHandTool && GameBindings.Pressed(GameAction.Secondary))
            {
                Transform tool = equippedPickaxe ? equippedPickaxe.transform : equippedFlashlight.transform;
                if (equippedFlashlight && equippedFlashlight.IsOn) equippedFlashlight.Toggle();
                equippedPickaxe = null; equippedFlashlight = null; actionUntil = 0;
                tool.transform.SetParent(null, true);
                var drop = transform.position + transform.forward * .8f;
                if (Physics.Raycast(drop + Vector3.up * 1.5f, Vector3.down, out var floor, 3, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) drop.y = floor.point.y;
                tool.transform.SetPositionAndRotation(drop + Vector3.up * .43f, Quaternion.identity);
                foreach (var t in tool.GetComponentsInChildren<Transform>()) t.gameObject.layer = 0;
                foreach (var c in tool.GetComponentsInChildren<Collider>()) c.enabled = true;
                Play("Idle");
            }
            if (!player.enabled || !player.CanControl || Blocked)
            {
                if (player.enabled) Play("Idle");
                return;
            }
            if (CanMouseInteract && !HasHandTool && Keyboard.current != null && GameBindings.Pressed(GameAction.PickupReturn))
            {
                interaction.RefreshTarget();
                if (interaction.Target is IUHFlashlight || interaction.Target is IUHPickaxe) interaction.Target.Interact();
            }
            if (CanMouseInteract && equippedFlashlight && Time.frameCount > equippedFrame && GameBindings.Pressed(GameAction.Primary))
                equippedFlashlight.Toggle();
            if (CanMouseInteract && equippedPickaxe && Time.frameCount > equippedFrame && GameBindings.Pressed(GameAction.Primary) && Time.time >= actionUntil)
            {
                PlayAction("Mining_PickAxe_2H_01_Loop_01");
                equippedPickaxe.Strike(this);
            }
        }
        public void TickMovement(Vector2 input, Keyboard keyboard, ref Vector3 direction, ref float speed)
        {
            IsPushing = false;
            bool ctrl = keyboard != null && GameBindings.Held(GameAction.Crawl);
            bool shift = keyboard != null && GameBindings.Held(GameAction.Run);
            bool alt = keyboard != null && GameBindings.Held(GameAction.Narrow);
            if (passage && !passage.Inside(transform.position)) passage = null;
            if (!ctrl && !ladder && alt && input.sqrMagnitude > .01f && !passage)
                foreach (var hit in Physics.OverlapSphere(transform.position + Vector3.up * .8f, 1, ~0, QueryTriggerInteraction.Collide))
                {
                    var zone = hit.GetComponentInParent<IUHNarrowPassage>();
                    if (zone && zone.Near(transform.position) && Mathf.Abs(Vector3.Dot(direction.normalized, zone.transform.forward)) > .4f) { passage = zone; break; }
                }
            if (passage)
            {
                capsule.radius = .18f;
                float along = alt ? Vector3.Dot(direction, passage.transform.forward) : 0;
                direction = passage.transform.forward * Mathf.Sign(along);
                if (Mathf.Abs(along) < .1f) direction = Vector3.zero;
                speed = .75f;
                visual.rotation = Quaternion.LookRotation(passage.transform.right);
                Play("NarrowPassage_01_a_Loop_R"); animator.speed = direction.sqrMagnitude > .01f ? 1 : 0;
                return;
            }
            if (capsule.radius < fullRadius)
            {
                var bottom = transform.position + Vector3.up * fullRadius;
                var top = transform.position + Vector3.up * (capsule.height - fullRadius);
                if (!Physics.CheckCapsule(bottom, top, fullRadius * .98f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) capsule.radius = fullRadius;
            }
            var carry = GetComponent<KitchenCarry>();
            if (!ctrl && !alt && !ladder && !HasHandTool && (!carry || carry.HandsFree) && GameBindings.Held(GameAction.Push))
            {
                if (Physics.Raycast(transform.position + Vector3.up * .75f, transform.forward, out var contact, capsule.radius + .5f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                {
                    var box = contact.collider.GetComponentInParent<IUHPushable>();
                    if (box)
                    {
                        IsPushing = true; actionUntil = 0; visual.localRotation = Quaternion.identity;
                        direction = box.TryPush(transform.forward, Time.deltaTime, transform) ? transform.forward : Vector3.zero;
                        speed = box.pushSpeed; Play("Push_Heavy_01_Loop"); animator.speed = direction.sqrMagnitude > .01f ? 1 : 0;
                        return;
                    }
                }
            }
            if (!ctrl && !ladder && input.y > .1f)
            {
                foreach (var hit in Physics.OverlapSphere(transform.position + Vector3.up, 1.3f, ~0, QueryTriggerInteraction.Collide))
                {
                    var candidate = hit.GetComponentInParent<IUHLadder>();
                    if (candidate && candidate.CanEnter(transform)) { ladder = candidate; actionUntil = 0; break; }
                }
            }
            if (ladder)
            {
                capsule.height = fullHeight; capsule.center = fullCenter;
                var local = ladder.transform.InverseTransformPoint(transform.position);
                bool leave = input.y < 0 && local.y <= .12f;
                if (local.y >= ladder.height - .05f) { capsule.Move(-ladder.transform.forward * .9f + Vector3.up * .15f); leave = true; }
                if (!leave)
                {
                    transform.rotation = Quaternion.LookRotation(-ladder.transform.forward);
                    visual.localRotation = Quaternion.identity;
                    var aligned = ladder.transform.TransformPoint(new Vector3(0, local.y, .42f));
                    capsule.Move(Vector3.ProjectOnPlane(aligned - transform.position, Vector3.up));
                    direction = Vector3.up * input.y; speed = 1.25f;
                    Play("Ladder_Up_Loop"); animator.speed = Mathf.Abs(input.y) > .1f ? Mathf.Sign(input.y) : 0;
                    return;
                }
                ladder = null;
            }
            bool rollChord = GameBindings.Pressed(GameAction.Roll);
            if (rollChord && Time.time >= nextRoll && capsule.isGrounded)
            { rollUntil = Time.time + .8f; nextRoll = Time.time + 1.1f; actionUntil = 0; Play("Roll_IdleFwd"); }
            bool rolling = Time.time < rollUntil;
            bool low = ctrl || rolling;
            if (!low && capsule.height < fullHeight)
            {
                var bottom = transform.position + Vector3.up * capsule.radius;
                var top = transform.position + Vector3.up * (fullHeight - capsule.radius);
                low = Physics.CheckCapsule(bottom, top, capsule.radius * .95f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            }
            capsule.height = low ? .9f : fullHeight;
            capsule.center = low ? new Vector3(fullCenter.x, .45f, fullCenter.z) : fullCenter;
            // Camera height follows stance, independent of the crawl clip's paused frame.
            aim.transform.localPosition = Vector3.Lerp(aim.transform.localPosition,low ? new Vector3(eye.x, 1.05f, eye.z) : eye,1-Mathf.Exp(-12*Time.deltaTime));
            if (rolling) { direction = transform.forward; speed = 4.2f; return; }
            if (input.sqrMagnitude > .01f)
            {
                actionUntil = 0;
                // The root yaws with the mouse: W alone keeps the body on the aim (angle 0); S/A/D turn it toward the move,
                // carrying or not, so only the natural forward walk/run clips are ever used.
                visual.localRotation = Quaternion.Slerp(visual.localRotation, Quaternion.Euler(0, Mathf.Atan2(input.x, input.y) * Mathf.Rad2Deg, 0), 14 * Time.deltaTime);
                speed = low ? 1.1f : shift ? runSpeed : walkSpeed;
                bool upstairs = capsule.isGrounded && capsule.velocity.y > .15f;
                Play(low ? "DBNO_02_Fwd_Loop" : upstairs ? "Stairs_WalkFwd_Up_Loop" : shift ? "RunFwd_Loop" : "JogFwd_Loop");
            }
            else
            {
                // Standing still with a carried item: turn back to face the aim.
                if (!low && IsHolding) visual.localRotation = Quaternion.Slerp(visual.localRotation, Quaternion.identity, 14 * Time.deltaTime);
                if (Time.time >= actionUntil) Play(low ? "DBNO_02_Fwd_Loop" : equippedFlashlight ? "Flashlight_Idle_01_R" : "Idle");
            }
            animator.speed = low && input.sqrMagnitude < .01f && !rolling ? 0 : !low && input.sqrMagnitude > .01f ? (shift ? runSpeed / 5.5f : walkSpeed / 2.5f) : 1;
        }
        public void PlayAction(string state)
        {
            actionUntil = Time.time + 2.8f;
            motion = null;
            Play(state);
            var clip = animator.runtimeAnimatorController.animationClips.FirstOrDefault(c => c.name == state);
            if (clip) actionUntil = Time.time + Mathf.Clamp(clip.length, .6f, 6f);
        }
        public void AnimateInteraction(KitchenStation target)
        {
            if (target is InteractiveDoor || target is KitchenFridge) PlayAction("LockerSingleKnob_100cm_Open_R");
            else if (target is StockSlot || target is StorageStation || target is BurgerStation || target is SideDishStation)
                PlayAction(target.transform.position.y < transform.position.y + .55f ? "Lift_Light_PickUp_0cm_02_R" : "ItemPickup_fromIdle_RH_100cm");
        }
        public void Equip(IUHPickaxe tool)
        {
            if (HasHandTool) return;
            equippedPickaxe = tool; equippedFrame = Time.frameCount;
            tool.transform.SetParent(toolHand, false);
            tool.transform.localPosition = Vector3.zero;
            tool.transform.localRotation = Quaternion.Euler(0, 0, 90);
            foreach (var c in tool.GetComponentsInChildren<Collider>()) c.enabled = false;
            foreach (var t in tool.GetComponentsInChildren<Transform>()) t.gameObject.layer = 2;
            PlayAction("ItemPickup_fromIdle_RH_100cm");
        }
        public void Equip(IUHFlashlight tool)
        {
            if (HasHandTool) return;
            tool.FitForHand();
            equippedFlashlight = tool; equippedFrame = Time.frameCount;
            tool.transform.SetParent(toolHand, false);
            tool.transform.localPosition = Vector3.zero; tool.transform.localRotation = Quaternion.identity;
            foreach (var c in tool.GetComponentsInChildren<Collider>()) c.enabled = false;
            foreach (var t in tool.GetComponentsInChildren<Transform>()) t.gameObject.layer = 2;
            actionUntil = 0; Play("Flashlight_Idle_01_R");
        }
        void Play(string state)
        {
            if (motion == state) return;
            motion = state; animator.speed = 1;
            animator.SetInteger("Motion", System.Array.IndexOf(states, state));
            animator.CrossFadeInFixedTime(state, .15f, 0, 0);
        }
        void LateUpdate()
        {
            if (equippedFlashlight) equippedFlashlight.Aim(player.cameraTransform);
            bool third = player.enabled && aim.gameObject.activeInHierarchy;
            followCamera.gameObject.SetActive(third);
            // A second active base camera with an empty mask consumes URP's overlay UI pass.
            // Keep its transform for shop targeting, but render only the following camera.
            aim.enabled = third ? false : aimEnabled;
            aim.cullingMask = third ? 0 : aimMask;
            aim.clearFlags = third ? CameraClearFlags.Nothing : aimFlags;
            if (visual) visual.gameObject.SetActive(player.enabled);
            if (!third) return;
            if (Mouse.current != null && !MenuOpen && player.CanControl && !Blocked)
                distance = Mathf.Clamp(distance - Mouse.current.scroll.ReadValue().y * .0025f, 1.5f, 5.5f);
            var pivot = aim.transform.position;
            var back = -aim.transform.forward;
            float actual = distance;
            foreach (var hit in Physics.SphereCastAll(pivot, .18f, back, distance, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            {
                if (hit.transform.IsChildOf(transform)) continue;
                actual = Mathf.Min(actual, Mathf.Max(.25f, hit.distance - .08f));
            }
            followCamera.transform.SetPositionAndRotation(pivot + back * actual, aim.transform.rotation);
        }
        void OnDisable()
        {
            if (aim) { aim.cullingMask = aimMask; aim.clearFlags = aimFlags; aim.enabled = aimEnabled; }
            if (followCamera) followCamera.gameObject.SetActive(false);
        }
    }
}
