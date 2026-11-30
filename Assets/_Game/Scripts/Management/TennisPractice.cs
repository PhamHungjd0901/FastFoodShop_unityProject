using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace FastFoodPrototype
{
    [DefaultExecutionOrder(80)]
    public sealed class TennisPractice : MonoBehaviour
    {
        public FPSController player;
        public TennisAnimationDriver avatar;
        public Vector3 courtCenter = new Vector3(38.75f, .18f, 27.25f);
        public Vector3 gateReturn = new Vector3(22.8f, .15f, 27.25f);
        public float walkSpeed = 3.2f, runSpeed = 5.8f;
        public float nearBaseline = -11, nearNet = -1.1f, lateralLimit = 5.5f;
        public TMP_FontAsset font;
        [Header("Drag the racket asset here when available")]
        public GameObject racketPrefab;
        public Vector3 racketPosition, racketEuler;
        public Vector3 racketScale = Vector3.one;
        public bool IsActive { get; private set; }
        public Vector2 Movement { get; private set; }
        public bool IsRunning { get; private set; }
        public float CurrentSpeed => Movement.sqrMagnitude > .001f ? IsRunning ? runSpeed : walkSpeed : 0;
        public Vector3 Forward => Vector3.right;
        public Vector3 Right => Vector3.back;
        readonly Dictionary<Behaviour, bool> suspended = new Dictionary<Behaviour, bool>();
        readonly Dictionary<Canvas, bool> canvases = new Dictionary<Canvas, bool>();
        CharacterController character;
        Camera view;
        Transform cameraParent, visualParent;
        Vector3 returnPosition, cameraPosition, visualPosition;
        Quaternion returnRotation, cameraRotation, visualRotation;
        float oldFov, verticalVelocity;
        bool previousControl;
        CursorLockMode cursorLock;
        bool cursorVisible;
        GameObject practiceHud, racketInstance;
        TMP_Text actionText;
        int enteredFrame;

        public bool EnterPractice()
        {
            if (IsActive || !player || !avatar || !avatar.motions) return false;
            var carry = player.GetComponent<KitchenCarry>();
            if (carry && !carry.HandsFree) { if (carry.hud) carry.hud.Notify("Đặt đồ đang cầm xuống trước khi vào sân tennis."); return false; }
            if (StaffTaskUI.IsModal) return false;
            character = player.GetComponent<CharacterController>();
            view = player.cameraTransform.GetComponent<Camera>();
            if (!character || !view) return false;
            returnPosition = player.transform.position; returnRotation = player.transform.rotation;
            previousControl = player.CanControl; cursorLock = Cursor.lockState; cursorVisible = Cursor.visible;
            cameraParent = view.transform.parent; cameraPosition = view.transform.localPosition; cameraRotation = view.transform.localRotation; oldFov = view.fieldOfView;
            visualParent = avatar.transform.parent; visualPosition = avatar.transform.localPosition; visualRotation = avatar.transform.localRotation;
            IsActive = true;
            Suspend(player);
            foreach (var b in FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None))
                if (b is PlayerInteraction || b is CameraModeManager || b is GridPlacement || b is KitchenCarry
                    || b is StaffTaskUI || b is BuildSystem || b is DemolitionTool || b is ShopManagement || b is VietnameseVoice || b is PrototypeHUD) Suspend(b);
            foreach (var hud in FindObjectsByType<PrototypeHUD>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                var canvas = hud.GetComponentInParent<Canvas>();
                if (canvas && !canvases.ContainsKey(canvas)) { canvases[canvas] = canvas.enabled; canvas.enabled = false; }
            }
            player.CanControl = false;
            character.enabled = false;
            player.transform.SetPositionAndRotation(courtCenter - Forward * 7, Quaternion.LookRotation(Forward));
            character.enabled = true;
            avatar.transform.SetParent(player.transform, false);
            avatar.transform.localPosition = visualPosition; avatar.transform.localRotation = visualRotation;
            avatar.gameObject.SetActive(true); avatar.Initialize();
            if (racketPrefab && avatar.racketSocket)
            {
                racketInstance = Instantiate(racketPrefab, avatar.racketSocket);
                racketInstance.transform.localPosition = racketPosition; racketInstance.transform.localEulerAngles = racketEuler; racketInstance.transform.localScale = racketScale;
                foreach (var collider in racketInstance.GetComponentsInChildren<Collider>()) collider.enabled = false;
            }
            view.transform.SetParent(null, true); view.fieldOfView = 58;
            view.transform.position = CameraGoal(); view.transform.LookAt(CameraTarget());
            verticalVelocity = 0; Movement = Vector2.zero; IsRunning = false;
            Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false;
            CreateHud(); enteredFrame = Time.frameCount;
            return true;
        }

        void Suspend(Behaviour b) { if (b && !suspended.ContainsKey(b)) { suspended[b] = b.enabled; b.enabled = false; } }

        public void ExitPractice()
        {
            if (!IsActive) return;
            IsActive = false;
            if (racketInstance) Destroy(racketInstance);
            if (practiceHud) Destroy(practiceHud);
            avatar.gameObject.SetActive(false); avatar.transform.SetParent(visualParent, false);
            avatar.transform.localPosition = visualPosition; avatar.transform.localRotation = visualRotation;
            character.enabled = false;
            player.transform.SetPositionAndRotation(returnPosition, returnRotation);
            character.enabled = true;
            view.transform.SetParent(cameraParent, false); view.transform.localPosition = cameraPosition; view.transform.localRotation = cameraRotation; view.fieldOfView = oldFov;
            foreach (var item in suspended) if (item.Key) item.Key.enabled = item.Value;
            foreach (var item in canvases) if (item.Key) item.Key.enabled = item.Value;
            suspended.Clear(); canvases.Clear();
            player.CanControl = previousControl;
            Cursor.lockState = cursorLock; Cursor.visible = cursorVisible;
            Movement = Vector2.zero; IsRunning = false;
        }

        void Update()
        {
            if (ControlsMenu.BlocksGameplay) return;
            if (!IsActive || enteredFrame == Time.frameCount) return;
            var keys = Keyboard.current; var mouse = Mouse.current;
            if (keys != null && GameBindings.Pressed(GameAction.Cancel)) { ExitPractice(); return; }
            Vector2 input = keys == null ? Vector2.zero : new Vector2((GameBindings.Held(GameAction.Right) ? 1 : 0) - (GameBindings.Held(GameAction.Left) ? 1 : 0), (GameBindings.Held(GameAction.Forward) ? 1 : 0) - (GameBindings.Held(GameAction.Backward) ? 1 : 0));
            Move(input, keys != null && GameBindings.Held(GameAction.Run), Time.deltaTime);
            if (GameBindings.Pressed(GameAction.Primary)) TrySwing(TennisShot.Forehand);
            else if (GameBindings.Pressed(GameAction.Secondary)) TrySwing(TennisShot.Backhand);
            if (actionText) actionText.text = avatar.IsSwinging ? avatar.LastShot == TennisShot.Backhand ? "ĐÁNH TRÁI TAY" : "ĐÁNH THUẬN TAY" : IsRunning && Movement.sqrMagnitude > 0 ? "CHẠY ĐÓN BÓNG" : Movement.sqrMagnitude > 0 ? "DI CHUYỂN" : "SẴN SÀNG";
        }

        // Same path used by actual keyboard input and the integration test.
        public void Move(Vector2 input, bool running, float deltaTime)
        {
            if (!IsActive) return;
            Movement = Vector2.ClampMagnitude(input, 1); IsRunning = running && Movement.sqrMagnitude > 0;
            Vector3 desired = player.transform.position + (Right * Movement.x + Forward * Movement.y) * CurrentSpeed * Mathf.Max(0, deltaTime);
            var relative = desired - courtCenter;
            desired = courtCenter + Forward * Mathf.Clamp(Vector3.Dot(relative, Forward), nearBaseline, nearNet)
                + Right * Mathf.Clamp(Vector3.Dot(relative, Right), -lateralLimit, lateralLimit);
            if (character.isGrounded && verticalVelocity < 0) verticalVelocity = -2;
            verticalVelocity += -20 * deltaTime;
            var displacement = desired - player.transform.position;
            displacement.y = verticalVelocity * deltaTime;
            character.Move(displacement);
            player.transform.rotation = Quaternion.LookRotation(Forward);
            avatar.SetMovement(Movement, IsRunning);
        }

        public bool TrySwing(TennisShot shot) => IsActive && avatar.Swing(shot);
        Vector3 CameraTarget() => player.transform.position + Vector3.up * 1.25f + Forward * .7f;
        Vector3 CameraGoal() => player.transform.position - Forward * 4.5f + Vector3.up * 2.35f + Right * .35f;
        void LateUpdate()
        {
            if (!IsActive || !view) return;
            Vector3 target = CameraTarget(), desired = CameraGoal();
            Vector3 direction = desired - target;
            foreach (var hit in Physics.SphereCastAll(target, .16f, direction.normalized, direction.magnitude, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            {
                if (hit.transform == player.transform || hit.transform.IsChildOf(player.transform)) continue;
                if (hit.distance < Vector3.Distance(target, desired)) desired = target + direction.normalized * Mathf.Max(.6f, hit.distance - .18f);
            }
            view.transform.position = Vector3.Lerp(view.transform.position, desired, 1 - Mathf.Exp(-14 * Time.deltaTime));
            view.transform.LookAt(target);
        }

        void CreateHud()
        {
            practiceHud = new GameObject("Tennis practice HUD", typeof(Canvas), typeof(CanvasScaler));
            var canvas = practiceHud.GetComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 90;
            var scaler = practiceHud.GetComponent<CanvasScaler>(); scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; scaler.referenceResolution = new Vector2(1920, 1080);
            var strip = new GameObject("Instructions", typeof(RectTransform), typeof(Image)).GetComponent<RectTransform>();
            strip.SetParent(practiceHud.transform, false); strip.anchorMin = new Vector2(0, 1); strip.anchorMax = Vector2.one; strip.pivot = new Vector2(.5f, 1); strip.sizeDelta = new Vector2(0, 125); strip.anchoredPosition = Vector2.zero;
            strip.GetComponent<Image>().color = new Color(.025f, .075f, .10f, .90f);
            var text = new GameObject("Controls", typeof(RectTransform), typeof(TextMeshProUGUI)).GetComponent<TextMeshProUGUI>();
            text.transform.SetParent(strip, false); text.rectTransform.anchorMin = Vector2.zero; text.rectTransform.anchorMax = Vector2.one; text.rectTransform.offsetMin = new Vector2(24, 8); text.rectTransform.offsetMax = new Vector2(-24, -8);
            text.font = font; text.fontSize = 25; text.alignment = TextAlignmentOptions.Center;
            text.text = "TENNIS · TẬP ĐỘNG TÁC\n" + GameBindings.Label(GameAction.Forward) + "/" + GameBindings.Label(GameAction.Left) + "/" + GameBindings.Label(GameAction.Backward) + "/" + GameBindings.Label(GameAction.Right) + " di chuyển · " + GameBindings.Label(GameAction.Run) + " chạy nhanh · " + GameBindings.Label(GameAction.Primary) + " thuận tay · " + GameBindings.Label(GameAction.Secondary) + " trái tay · " + GameBindings.Label(GameAction.Cancel) + " rời sân";
            text.raycastTarget = false;
            actionText = new GameObject("Current action", typeof(RectTransform), typeof(TextMeshProUGUI)).GetComponent<TextMeshProUGUI>();
            actionText.transform.SetParent(practiceHud.transform, false); actionText.rectTransform.anchorMin = actionText.rectTransform.anchorMax = new Vector2(.5f, 0); actionText.rectTransform.pivot = new Vector2(.5f, 0); actionText.rectTransform.anchoredPosition = new Vector2(0, 32); actionText.rectTransform.sizeDelta = new Vector2(600, 50);
            actionText.font = font; actionText.fontSize = 27; actionText.alignment = TextAlignmentOptions.Center; actionText.text = "SẴN SÀNG"; actionText.raycastTarget = false;
        }
        void OnDisable() { if (IsActive) ExitPractice(); }
    }
}
