using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;

namespace FastFoodPrototype
{
    [DefaultExecutionOrder(-100)]
    public sealed class GridPlacement : MonoBehaviour
    {
        [System.Serializable] public struct Zone { public Vector2 min, max; public bool Contains(Bounds b) => b.min.x >= min.x && b.max.x <= max.x && b.min.z >= min.y && b.max.z <= max.y; }
        [System.Serializable] public struct Passage { public Vector3 a, b; public float width; }
        public ShopManagement shop;
        public PurchasingComputer computer;
        public CameraModeManager modes;
        public PlayerInteraction interaction;
        public KitchenCarry carry;
        public BurgerWorkflow burger;
        public PrototypeHUD hud;
        public Zone[] zones;
        public Passage[] passages;
        public float gridSize = .5f, floorHeight = .1f, holdSeconds = 2;
        public Material validMaterial, invalidMaterial, pathMaterial;
        public MovableEquipment Selected { get; private set; }
        public MovableEquipment Target { get; private set; }
        public bool IsPlacing => Selected;
        public bool IsValid { get; private set; }
        public string Reason { get; private set; }
        public float HoldProgress => Mathf.Clamp01(heldTime / holdSeconds);
        public Vector3 Candidate { get; private set; }
        public Quaternion CandidateRotation { get; private set; }
        private float heldTime;
        private MovableEquipment holdTarget;
        private GameObject ghost, cells, paths;
        private Vector3 originalPosition;
        private Quaternion originalRotation;
        private bool groundTarget;
        private Vector3 lastCellPosition = Vector3.positiveInfinity;
        private Quaternion lastCellRotation;
        private Material lastCellMaterial;
        private readonly List<Renderer> previewRenderers = new List<Renderer>();
        int beganFrame;
        public string Hint => IsPlacing ? (IsValid ? "XANH · " + GameBindings.Label(GameAction.ContextAction) + " đặt thiết bị" : "ĐỎ · " + Reason) + "\nR / T xoay 90 độ · Esc hủy"
            : Target ? shop.IsOpen ? "Đóng quán (O) để dời " + Target.displayName : $"Giữ {GameBindings.Label(GameAction.ContextAction)} {holdSeconds:0} giây để dời " + Target.displayName + (heldTime > 0 ? $"  {HoldProgress:P0}" : "") : "";

        private void Update()
        {
            if (ControlsMenu.BlocksGameplay) return;
            if(StaffTaskUI.IsModal||StaffTaskUI.Current&&StaffTaskUI.Current.Target){heldTime=0;holdTarget=null;return;}
            var keys = Keyboard.current;
            if (keys != null && GameBindings.Held(GameAction.Run) || ShopDay.Current && ShopDay.Current.GetComponent<DemolitionTool>() && ShopDay.Current.GetComponent<DemolitionTool>().IsActive) { heldTime = 0; holdTarget = null; return; }
            if (computer && computer.IsVisible || modes.IsBuildMode || Cursor.lockState != CursorLockMode.Locked || BuildSystem.Current && BuildSystem.Current.IsHolding) { heldTime = 0; holdTarget = null; return; }
            if (IsPlacing)
            {
                if (keys != null && GameBindings.Pressed(GameAction.Cancel)) { Cancel(); return; }
                if (keys != null && GameBindings.Pressed(GameAction.RotateCW)) Rotate(90);
                if (keys != null && GameBindings.Pressed(GameAction.RotateCCW)) Rotate(-90);
                if (keys != null && GameBindings.Pressed(GameAction.RotateHalf)) Rotate(180);
                UpdateGroundTarget(); UpdatePreview();
                if(Time.frameCount>beganFrame+1&&keys!=null&&GameBindings.Pressed(GameAction.ContextAction))Confirm();
                return;
            }
            RefreshTarget();
            if (keys == null || !GameBindings.Held(GameAction.ContextAction) || shop.IsOpen || !Target) { heldTime = 0; holdTarget = null; return; }
            if (holdTarget != Target) { holdTarget = Target; heldTime = 0; }
            heldTime += Time.deltaTime;
            if (heldTime >= holdSeconds) { Begin(Target); heldTime = 0; holdTarget = null; }
        }
        public void RefreshTarget()
        {
            Target = null; var camera = interaction.fpsCamera;
            if (Physics.Raycast(camera.transform.position, camera.transform.forward, out var hit, interaction.interactionDistance, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) Target = hit.collider.GetComponentInParent<MovableEquipment>();
        }
        public bool Begin(MovableEquipment item)
        {
            if (IsPlacing || shop.IsOpen || !item) return false;
            if(ShopDay.Current&&((ShopDay.Current.tasks&&ShopDay.Current.tasks.AnyBusy)||ShopDay.Current.employee&&ShopDay.Current.employee.IsBusy)){hud.Notify("Chờ nhân viên làm xong rồi di dời thiết bị.");return false;}
            if (!carry.HandsFree || burger.Step != BurgerStep.Empty) { hud.Notify("Đặt đồ đang cầm xuống và hoàn tất burger trước khi di dời."); return false; }
            if (!item.CanMove(out string why)) { hud.Notify(why); return false; }
            Selected = item; originalPosition = item.transform.position; originalRotation = item.transform.rotation;
            Candidate = originalPosition; CandidateRotation = Quaternion.Euler(0, Mathf.Round(originalRotation.eulerAngles.y / 90) * 90, 0);
            ghost = new GameObject("Placement preview"); ghost.transform.SetPositionAndRotation(originalPosition, originalRotation); previewRenderers.Clear();
            foreach (var mesh in item.GetComponentsInChildren<MeshFilter>().Where(m => m.gameObject.activeInHierarchy))
            {
                var source = mesh.GetComponent<Renderer>(); if (!source) continue;
                var part = new GameObject(mesh.name); part.transform.SetPositionAndRotation(mesh.transform.position, mesh.transform.rotation); part.transform.localScale = mesh.transform.lossyScale; part.transform.SetParent(ghost.transform, true);
                part.AddComponent<MeshFilter>().sharedMesh = mesh.sharedMesh; var renderer = part.AddComponent<MeshRenderer>(); renderer.sharedMaterials = Enumerable.Repeat(validMaterial, source.sharedMaterials.Length).ToArray(); previewRenderers.Add(renderer);
                part.layer = 2;
            }
            cells = new GameObject("Placement grid cells"); paths = new GameObject("Reserved walkways");
            lastCellPosition = Vector3.positiveInfinity;
            foreach (var passage in passages)
            {
                var d = passage.b - passage.a; var p = GameObject.CreatePrimitive(PrimitiveType.Cube); Destroy(p.GetComponent<Collider>()); p.layer = 2;
                p.transform.SetParent(paths.transform); p.transform.position = (passage.a + passage.b) / 2 + Vector3.up * .015f; p.transform.rotation = Quaternion.LookRotation(d);
                p.transform.localScale = new Vector3(passage.width, .012f, d.magnitude + passage.width); p.GetComponent<Renderer>().sharedMaterial = pathMaterial;
            }
            beganFrame=Time.frameCount;groundTarget = true; UpdatePreview(); return true;
        }
        private void UpdateGroundTarget()
        {
            var ray = new Ray(interaction.fpsCamera.transform.position, interaction.fpsCamera.transform.forward);
            var floor = new Plane(Vector3.up, new Vector3(0, floorHeight, 0));
            groundTarget = floor.Raycast(ray, out float distance) && distance <= 7 && distance > .1f;
            if (!groundTarget) return;
            var point = ray.GetPoint(distance); Candidate = new Vector3(Mathf.Round(point.x / gridSize) * gridSize, floorHeight, Mathf.Round(point.z / gridSize) * gridSize);
        }
        public void SetCandidate(Vector3 position, float yaw) { Candidate = position; CandidateRotation = Quaternion.Euler(0, yaw, 0); groundTarget = true; UpdatePreview(); }
        public void Rotate(float angle) { CandidateRotation *= Quaternion.Euler(0, angle, 0); }
        public bool BlocksPassage(Bounds box)
        {
            foreach (var passage in passages)
            {
                var min = Vector3.Min(passage.a, passage.b) - Vector3.one * (passage.width / 2); var max = Vector3.Max(passage.a, passage.b) + Vector3.one * (passage.width / 2);
                if (box.min.x < max.x && box.max.x > min.x && box.min.z < max.z && box.max.z > min.z) return true;
            }
            return false;
        }
        public bool Validate(MovableEquipment item, Vector3 position, Quaternion rotation, out string reason)
        {
            var box = item.Footprint(position, rotation);
            if (!zones.Any(z => z.Contains(box)) && !(BuildSystem.Current && BuildSystem.Current.InUnlockedPlot(box))) { reason = "Vượt khu vực được bố trí hoặc mặt bằng chưa mở."; return false; }
            var playerBody = carry.GetComponent<CharacterController>();
            if (playerBody && playerBody.enabled && box.Intersects(playerBody.bounds)) { reason = "Vướng người chơi. Lùi ra khỏi vị trí đặt."; return false; }
            if (box.max.y > floorHeight + .15f && BlocksPassage(box)) { reason = "Chặn lối đi của khách / nhân viên."; return false; }
            foreach (var other in FindObjectsByType<MovableEquipment>(FindObjectsSortMode.None))
            {
                if (other == item) continue;
                var b = other.Footprint(other.transform.position, other.transform.rotation);
                if(box.max.y<=b.min.y+.06f||b.max.y<=box.min.y+.06f)continue;
                if (box.min.x < b.max.x - .015f && box.max.x > b.min.x + .015f && box.min.z < b.max.z - .015f && box.max.z > b.min.z + .015f) { reason = "Trùng ô với " + other.displayName; return false; }
            }
            var half = item.size / 2 - Vector3.one * .02f; half = Vector3.Max(half, Vector3.one * .03f);
            foreach (var collider in Physics.OverlapBox(position + rotation * item.localCenter, half, rotation, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            {
                if (collider.transform.IsChildOf(item.transform) || collider.bounds.max.y <= floorHeight + .08f) continue;
                reason = "Vướng tường, đồ vật hoặc người chơi."; return false;
            }
            if(!PlacementRouteGuard.Allows(item,position,rotation)){reason="Chặn đường tới quầy, bếp hoặc kho.";return false;}
            reason = "Có thể đặt"; return true;
        }
        private void UpdatePreview()
        {
            if (!Selected) return;
            ghost.transform.SetPositionAndRotation(Candidate, CandidateRotation);
            string reason = "Nhìn xuống sàn trong phạm vi 7 m.";
            IsValid = groundTarget && Validate(Selected, Candidate, CandidateRotation, out reason); Reason = reason;
            var material = IsValid ? validMaterial : invalidMaterial;
            foreach (var renderer in previewRenderers) renderer.sharedMaterials = Enumerable.Repeat(material, renderer.sharedMaterials.Length).ToArray();
            if (lastCellPosition == Candidate && lastCellRotation == CandidateRotation && lastCellMaterial == material) return;
            lastCellPosition = Candidate; lastCellRotation = CandidateRotation; lastCellMaterial = material;
            foreach (Transform child in cells.transform) Destroy(child.gameObject);
            var b = Selected.Footprint(Candidate, CandidateRotation);
            for (float x = Mathf.Floor(b.min.x / gridSize) * gridSize; x < b.max.x - .01f; x += gridSize)
                for (float z = Mathf.Floor(b.min.z / gridSize) * gridSize; z < b.max.z - .01f; z += gridSize)
                {
                    var tile = GameObject.CreatePrimitive(PrimitiveType.Cube); Destroy(tile.GetComponent<Collider>()); tile.layer = 2; tile.transform.SetParent(cells.transform); tile.transform.position = new Vector3(x + gridSize / 2, floorHeight + .025f, z + gridSize / 2); tile.transform.localScale = new Vector3(gridSize - .035f, .015f, gridSize - .035f); tile.GetComponent<Renderer>().sharedMaterial = material;
                }
        }
        public bool Confirm()
        {
            if (!Selected || !groundTarget || !Validate(Selected, Candidate, CandidateRotation, out string why)) { if (Selected) hud.Notify("Chưa đặt được: " + Reason); return false; }
            Selected.transform.SetPositionAndRotation(Candidate, CandidateRotation); Physics.SyncTransforms();Finish();if(ShopDay.Current)ShopDay.Current.customers.InvalidateNavigation();hud.Notify("Đã dời thiết bị. Các lối đi được giữ trống."); return true;
        }
        public void Cancel() { if (!Selected) return; Selected.transform.SetPositionAndRotation(originalPosition, originalRotation);Finish();hud.Notify("Đã hủy di dời. Thiết bị trở về vị trí cũ."); }
        private void Finish() { Destroy(ghost); Destroy(cells); Destroy(paths); Selected = null; previewRenderers.Clear(); }
        private void OnDisable() { if (Selected) Cancel(); }
    }
}
