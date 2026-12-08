using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace FastFoodPrototype
{
    [System.Serializable]
    public sealed class BicycleSaveData
    {
        public string id;
        public Vector3 position;
        public Quaternion rotation;
    }

    [DefaultExecutionOrder(-200)]
    [RequireComponent(typeof(CharacterController))]
    public sealed class BicycleRide : MonoBehaviour
    {
        public FPSController player;
        public CyclingContact contact;
        public CapsuleCollider parkedCollider;
        public Transform[] frontWheelParts, rearWheelParts;
        public Vector3 frontWheelCenter = new Vector3(0, .3571f, .5671f);
        public Vector3 rearWheelCenter = new Vector3(0, .3612f, -.5671f);
        public float useDistance = 2.4f, speed = 5.5f, fastSpeed = 8f;
        public float acceleration = 3.5f, braking = 10f, steering = 75f;
        public float reverseSpeed=1.25f, maxSteeringAngle=28;
        public float SteeringAngle {get;private set;}
        public string saveId = "district1-bicycle";
        public bool IsRiding { get; private set; }
        public float CurrentSpeed { get; private set; }
        public Camera RideCamera => view;
        public static BicycleRide Active { get; private set; }
        public Vector3 SavedPlayerPosition => TryFindDismount(out var point) ? point : safeReturn;

        readonly Dictionary<Behaviour, bool> suspended = new Dictionary<Behaviour, bool>();
        struct CameraState { public Camera camera; public bool enabled, active; }
        readonly List<CameraState> cameras = new List<CameraState>();
        readonly Dictionary<AudioListener, bool> listeners = new Dictionary<AudioListener, bool>();
        CharacterController motor, playerCapsule;
        IUHThirdPerson third;
        Animator animator;
        Transform frontWheel, rearWheel;
        Transform frontSteering;
        Camera view;
        AudioListener rideListener;
        bool oldControl, oldVisual, oldCapsule, oldCursor;
        CursorLockMode oldLock;
        Vector3 safeReturn;
        float verticalSpeed, startupUntil, nextSafeReturn, cameraYaw, cameraPitch = 15, cameraDistance = 3.5f;
        float messageUntil;
        string motion, message;
        GUIStyle hintStyle;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetSession() => Active = null;

        void Awake()
        {
            if (!player) player = FindFirstObjectByType<FPSController>();
            if (!contact) contact = GetComponentInChildren<CyclingContact>(true);
            motor = GetComponent<CharacterController>();
            if (player) { third = player.GetComponent<IUHThirdPerson>(); playerCapsule = player.GetComponent<CharacterController>(); }
            if (contact) animator = contact.GetComponent<Animator>();
            motor.enabled = false;
            frontWheel = WheelPivot("Front wheel rotation", frontWheelCenter, frontWheelParts);
            rearWheel = WheelPivot("Rear wheel rotation", rearWheelCenter, rearWheelParts);
            frontSteering=new GameObject("Front steering").transform;frontSteering.SetParent(transform,false);frontSteering.localPosition=new Vector3(0,.9f,.43f);
            frontWheel.SetParent(frontSteering,true);
            if(contact&&contact.leftGripAnchor)contact.leftGripAnchor.SetParent(frontSteering,true);
            if(contact&&contact.rightGripAnchor)contact.rightGripAnchor.SetParent(frontSteering,true);
            foreach(var renderer in GetComponentsInChildren<MeshRenderer>(true))
            {
                if(renderer.transform.IsChildOf(frontSteering)||contact&&renderer.transform.IsChildOf(contact.transform))continue;
                var p=transform.InverseTransformPoint(renderer.bounds.center);
                if(p.y>.9f&&p.z>.2f&&p.z<.8f&&renderer.bounds.size.y<.35f)renderer.transform.SetParent(frontSteering,true);
            }
        }

        void Start()
        {
            if (contact) contact.gameObject.SetActive(false);
            if (parkedCollider) parkedCollider.enabled = true;
        }

        Transform WheelPivot(string name, Vector3 center, Transform[] parts)
        {
            var pivot = new GameObject(name).transform;
            pivot.SetParent(transform, false); pivot.localPosition = center;
            if (parts != null) foreach (var part in parts) if (part) part.SetParent(pivot, true);
            return pivot;
        }

        bool Modal => ControlsMenu.BlocksGameplay || StaffTaskUI.IsModal || BuildMenuUI.IsOpenNow || BuildMenuUI.JustClosed ||
            third && third.modes && (third.modes.IsBuildMode || third.modes.computer && third.modes.computer.IsVisible || third.modes.placement && third.modes.placement.IsPlacing);

        public bool IsNear
        {
            get
            {
                if (!player || Mathf.Abs(player.transform.position.y - transform.position.y) > 1.1f) return false;
                return Vector3.ProjectOnPlane(player.transform.position - transform.position, Vector3.up).sqrMagnitude <= useDistance * useDistance;
            }
        }

        bool ClearApproach()
        {
            var start = player.transform.position + Vector3.up;
            var delta = transform.position + Vector3.up * .8f - start;
            foreach (var hit in Physics.RaycastAll(start, delta.normalized, delta.magnitude, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                if (!hit.transform.IsChildOf(transform) && !hit.transform.IsChildOf(player.transform)) return false;
            return true;
        }

        public bool TryMount()
        {
            if (IsRiding || Active || !player || !contact || !animator || !motor || Modal || !player.enabled || !player.CanControl || !IsNear || !ClearApproach()) return false;
            var carry = player.GetComponent<KitchenCarry>();
            if (carry && !carry.HandsFree) { Tell("Đặt đồ đang cầm xuống trước khi lên xe."); return false; }
            if (third && (third.IsClimbing || third.IsInNarrowPassage || third.IsPushing) || playerCapsule.height < 1.2f) return false;
            var tennis = FindFirstObjectByType<TennisPractice>();
            if (tennis && tennis.IsActive) return false;
            CreateCamera();
            oldControl = player.CanControl; oldCapsule = playerCapsule.enabled;
            oldVisual = third && third.visual && third.visual.gameObject.activeSelf;
            oldLock = Cursor.lockState; oldCursor = Cursor.visible; safeReturn = player.transform.position;
            cameras.Clear(); listeners.Clear();
            if (third) SaveCamera(third.followCamera);
            SaveCamera(player.cameraTransform.GetComponent<Camera>());
            foreach (var listener in FindObjectsByType<AudioListener>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (listener != rideListener) listeners[listener] = listener.enabled;
            IsRiding = true; Active = this;
            messageUntil = 0;
            Suspend(player); Suspend(third);
            foreach (var behaviour in FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None))
                if (behaviour is PlayerInteraction || behaviour is CameraModeManager || behaviour is GridPlacement || behaviour is KitchenCarry ||
                    behaviour is StaffTaskUI || behaviour is BuildSystem || behaviour is BuildMenuUI || behaviour is DemolitionTool) Suspend(behaviour);
            foreach (var state in cameras) if (state.camera) state.camera.enabled = false;
            foreach (var state in listeners) if (state.Key) state.Key.enabled = false;
            player.CanControl = false; playerCapsule.enabled = false;
            if (third && third.visual) third.visual.gameObject.SetActive(false);
            if (parkedCollider) parkedCollider.enabled = false;
            motor.enabled = true; verticalSpeed = 0; CurrentSpeed = 0;
            contact.gameObject.SetActive(true); motion = null; SetMotion(CyclingContact.StoppedState);
            cameraYaw = 0; cameraPitch = 15;
            view.gameObject.SetActive(true); view.enabled = true; rideListener.enabled = true;
            player.transform.SetPositionAndRotation(transform.position, transform.rotation);
            UpdateCamera(); player.LockCursor(); GameBindings.Consume(GameAction.UseBicycle);
            return true;
        }

        void SaveCamera(Camera camera)
        {
            if (camera && !cameras.Exists(s => s.camera == camera)) cameras.Add(new CameraState { camera = camera, enabled = camera.enabled, active = camera.gameObject.activeSelf });
        }

        void Suspend(Behaviour behaviour)
        {
            if (behaviour && !suspended.ContainsKey(behaviour)) { suspended[behaviour] = behaviour.enabled; behaviour.enabled = false; }
        }

        void CreateCamera()
        {
            if (view) return;
            var go = new GameObject("Bicycle third person camera"); go.SetActive(false); go.transform.SetParent(transform, false);
            view = go.AddComponent<Camera>();
            var source = third && third.followCamera ? third.followCamera : player.cameraTransform.GetComponent<Camera>();
            view.CopyFrom(source); view.tag = "MainCamera"; view.fieldOfView = 60; view.nearClipPlane = .08f;
            rideListener = go.AddComponent<AudioListener>();
        }

        public bool TryDismount()
        {
            if (!IsRiding || Modal) return false;
            GameBindings.Consume(GameAction.UseBicycle);
            if (!TryFindDismount(out var point)) { Tell("Chưa có chỗ xuống xe. Dừng ở nơi rộng hơn."); return false; }
            RestorePlayer(point);
            return true;
        }

        public BicycleSaveData Capture() => new BicycleSaveData { id = saveId, position = transform.position, rotation = transform.rotation };

        public void RestoreParkedPose(Vector3 position, Quaternion rotation)
        {
            if (IsRiding) RestorePlayer(safeReturn);
            motor.enabled = false;
            if (parkedCollider) parkedCollider.enabled = false;
            transform.SetPositionAndRotation(position, rotation);
            if (contact) contact.gameObject.SetActive(false);
            if (parkedCollider) parkedCollider.enabled = true;
            CurrentSpeed = 0;
        }

        public bool TryFindDismount(out Vector3 point)
        {
            point = safeReturn;
            if (!playerCapsule) return false;
            var offsets = new[] { -transform.right * 1.15f, transform.right * 1.15f, -transform.forward * 1.5f, transform.forward * 1.5f };
            float radius = playerCapsule.radius, height = Mathf.Max(playerCapsule.height, radius * 2);
            foreach (var offset in offsets)
            {
                var at = transform.position + offset;
                var hits = Physics.RaycastAll(at + Vector3.up * 2.5f, Vector3.down, 4, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
                float best = float.PositiveInfinity; Vector3 ground = default; bool found = false;
                foreach (var hit in hits)
                {
                    if (hit.transform.IsChildOf(transform) || hit.transform.IsChildOf(player.transform) || hit.normal.y < .8f || Mathf.Abs(hit.point.y - transform.position.y) > .6f) continue;
                    if (hit.distance < best) { best = hit.distance; ground = hit.point; found = true; }
                }
                if (!found) continue;
                at.y = ground.y + .04f;
                var bottom = at + Vector3.up * radius;
                var top = at + Vector3.up * (height - radius);
                bool blocked = false;
                foreach (var collider in Physics.OverlapCapsule(bottom, top, radius * .98f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                    if (!collider.transform.IsChildOf(transform) && !collider.transform.IsChildOf(player.transform)) { blocked = true; break; }
                if (!blocked) { point = at; return true; }
            }
            return false;
        }

        void RestorePlayer(Vector3 point)
        {
            CurrentSpeed = 0; IsRiding = false; if (Active == this) Active = null;
            messageUntil = 0;
            SetMotion(CyclingContact.StoppedState);
            if (view) view.gameObject.SetActive(false);
            if (motor) motor.enabled = false;
            if (contact) contact.gameObject.SetActive(false);
            if (parkedCollider) parkedCollider.enabled = true;
            if (player)
            {
                if (playerCapsule) playerCapsule.enabled = false;
                player.transform.SetPositionAndRotation(point, transform.rotation);
            }
            foreach (var entry in suspended) if (entry.Key) entry.Key.enabled = entry.Value;
            suspended.Clear();
            if (third && third.visual) third.visual.gameObject.SetActive(oldVisual);
            if (playerCapsule) playerCapsule.enabled = oldCapsule;
            foreach (var state in cameras) if (state.camera) { state.camera.gameObject.SetActive(state.active); state.camera.enabled = state.enabled; }
            foreach (var state in listeners) if (state.Key) state.Key.enabled = state.Value;
            cameras.Clear(); listeners.Clear();
            if (player) { player.CanControl = oldControl; if (oldLock == CursorLockMode.Locked) player.LockCursor(); }
            Cursor.lockState = oldLock; Cursor.visible = oldCursor;
        }

        void Update()
        {
            if (Modal) { if (IsRiding) Stop(); return; }
            if (GameBindings.Pressed(GameAction.UseBicycle))
            {
                if (IsRiding) TryDismount();
                else if (IsNear && ClearApproach())
                {
                    GameBindings.Consume(GameAction.UseBicycle);
                    TryMount();
                }
                return;
            }
            if (!IsRiding) return;
            if (GameBindings.Pressed(GameAction.Cancel)) player.UnlockCursor();
            if (Cursor.lockState != CursorLockMode.Locked)
            {
                Stop();
                if (GameBindings.Pressed(GameAction.Primary)) player.LockCursor();
                return;
            }
            Drive(GameBindings.Movement, GameBindings.Held(GameAction.Run), Time.deltaTime);
        }

        void Stop()
        {
            CurrentSpeed = 0;if(contact)contact.SetReversing(0); SetMotion(CyclingContact.StoppedState);
        }

        void Drive(Vector2 input, bool fast, float dt)
        {
            if (dt <= 0) return;
            bool pedal = input.y > .1f;
            if (pedal && motion == CyclingContact.StoppedState) { SetMotion("Idle_To_Riding_Start__01"); startupUntil = Time.time + .35f; }
            float target = input.y < -.1f ? -reverseSpeed : pedal && Time.time >= startupUntil ? fast ? fastSpeed : speed : 0;
            CurrentSpeed = Mathf.MoveTowards(CurrentSpeed, target, (input.y < -.1f ? braking : target > CurrentSpeed ? acceleration : 4f) * dt);
            SteeringAngle=Mathf.Lerp(SteeringAngle,input.x*maxSteeringAngle,1-Mathf.Exp(-10*dt));
            frontSteering.localRotation=Quaternion.Euler(0,SteeringAngle,0);
            bool blocked = false;
            if (Mathf.Abs(CurrentSpeed) > .05f)
            {
                float yaw = input.x * steering * Mathf.Clamp01(Mathf.Abs(CurrentSpeed) / 2) * Mathf.Sign(CurrentSpeed)*dt;
                var rotation = transform.rotation * Quaternion.Euler(0, yaw, 0);
                var heading = rotation * Vector3.forward*Mathf.Sign(CurrentSpeed);
                // The forward probe protects the wheels beyond the upright character capsule.
                foreach (var hit in Physics.SphereCastAll(transform.position + Vector3.up * .65f, .27f, heading, .82f + Mathf.Abs(CurrentSpeed) * dt, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                    if (!hit.transform.IsChildOf(transform) && !hit.transform.IsChildOf(player.transform) && hit.normal.y < .65f) { blocked = true; break; }
                if (blocked) CurrentSpeed = 0;
                else transform.rotation = rotation;
            }
            if (motor.isGrounded && verticalSpeed < 0) verticalSpeed = -2;
            verticalSpeed = Mathf.Max(verticalSpeed - 20 * dt, -20);
            var before = transform.position;
            motor.Move((transform.forward * CurrentSpeed + Vector3.up * verticalSpeed) * dt);
            float distance = Vector3.ProjectOnPlane(transform.position - before, Vector3.up).magnitude;
            if (Mathf.Abs(CurrentSpeed) > .1f && distance < Mathf.Abs(CurrentSpeed) * dt * .15f) { CurrentSpeed = 0; blocked = true; }
            float signedDistance=Vector3.Dot(transform.position-before,transform.forward);
            if (frontWheel) frontWheel.Rotate(Vector3.right, signedDistance / .3571f * Mathf.Rad2Deg, Space.Self);
            if (rearWheel) rearWheel.Rotate(Vector3.right, signedDistance / .3571f * Mathf.Rad2Deg, Space.Self);
            if (CurrentSpeed <= .05f && (!pedal || blocked)) SetMotion(CyclingContact.StoppedState);
            else if (motion == "Idle_To_Riding_Start__01" && animator.GetCurrentAnimatorStateInfo(0).IsName("Relaxed_Pedal_Seated_Loop")) motion = "Relaxed_Pedal_Seated_Loop";
            contact.SetReversing(CurrentSpeed<-.05f?-CurrentSpeed:0);
            player.transform.SetPositionAndRotation(transform.position, transform.rotation);
            if (Time.time >= nextSafeReturn)
            {
                if (TryFindDismount(out var point)) safeReturn = point;
                nextSafeReturn = Time.time + .5f;
            }
        }

        void SetMotion(string state)
        {
            if (!animator || !contact || motion == state) return;
            motion = state; animator.speed = 1; contact.RequestState(state);
            if (animator.gameObject.activeInHierarchy) animator.CrossFadeInFixedTime(state, .25f, 0, 0);
        }

        void LateUpdate()
        {
            if (IsRiding && view) UpdateCamera();
        }

        void UpdateCamera()
        {
            if (!Modal && Cursor.lockState == CursorLockMode.Locked && Mouse.current != null)
            {
                var delta = Mouse.current.delta.ReadValue() * .12f;
                cameraYaw += delta.x; cameraPitch = Mathf.Clamp(cameraPitch - delta.y, -10, 50);
                cameraDistance = Mathf.Clamp(cameraDistance - Mouse.current.scroll.ReadValue().y * .0025f, 1.8f, 6);
            }
            var pivot = transform.position + Vector3.up * 1.15f;
            var rotation = Quaternion.Euler(cameraPitch, transform.eulerAngles.y + cameraYaw, 0);
            var back = rotation * Vector3.back; float distance = cameraDistance;
            foreach (var hit in Physics.SphereCastAll(pivot, .18f, back, distance, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                if (!hit.transform.IsChildOf(transform) && !hit.transform.IsChildOf(player.transform)) distance = Mathf.Min(distance, Mathf.Max(.2f, hit.distance - .06f));
            view.transform.SetPositionAndRotation(pivot + back * distance, rotation);
        }

        void Tell(string value) { message = value; messageUntil = Time.unscaledTime + 3; }

        void OnGUI()
        {
            if (!player || Modal || (!IsRiding && (!player.enabled || !player.CanControl || !IsNear))) return;
            if (hintStyle == null) hintStyle = new GUIStyle(GUI.skin.box) { fontSize = 17, alignment = TextAnchor.MiddleCenter };
            string text = Time.unscaledTime < messageUntil ? message : GameBindings.Label(GameAction.UseBicycle) + (IsRiding ? " · Xuống xe" : " · Sử dụng xe đạp");
            GUI.Box(new Rect((Screen.width - 470) * .5f, Screen.height - 58, 470, 34), text, hintStyle);
        }

        void OnDisable()
        {
            if (IsRiding) RestorePlayer(safeReturn);
            if (Active == this) Active = null;
        }
    }
}
