using UnityEngine;
using System.Collections.Generic;

namespace FastFoodPrototype
{
    // The interaction target exists only while an item is on the ground.
    public sealed class DroppedItem : KitchenStation
    {
        // Keep proximity UI queries bounded to live dropped items instead of finding every
        // component in the scene on every frame.
        static readonly HashSet<DroppedItem> activeItems = new HashSet<DroppedItem>();
        public static IEnumerable<DroppedItem> ActiveItems => activeItems;
        public static int RegistryVersion { get; private set; }

        public StockItem stock;
        public MealKind meal;
        public float mealCost;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetRegistry()
        {
            activeItems.Clear();
            RegistryVersion = 0;
        }

        void OnEnable()
        {
            if (activeItems.Add(this)) RegistryVersion++;
        }

        void OnDisable()
        {
            if (activeItems.Remove(this)) RegistryVersion++;
        }

        public override string Prompt
        {
            get
            {
                var package = stock ? stock.GetComponent<DeliveryPackage>() : null;
                if (package && package.sealedBox) return "[E] Nhặt thùng " + package.ContentName + " · Đặt vào bếp hoặc kho để mở";
                return "[E] Nhặt " + (stock ? stock.Status : meal == MealKind.Fries ? "khoai chiên" : meal == MealKind.Burger ? "burger" : "nước uống");
            }
        }

        public override void Interact()
        {
            var carry = FindFirstObjectByType<KitchenCarry>();
            if (!carry || !carry.HandsFree) { if (carry) carry.Tell("Tay đang bận. Đặt món đang cầm xuống trước."); return; }
            bool picked = stock ? carry.TakeFromAppliance(stock) : MealService.Current && MealService.Current.PickUpDropped(this);
            if (picked) { enabled = false; Destroy(this); }
        }

        public static void PreparePhysics(GameObject item)
        {
            foreach (var t in item.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = 0;
            var colliders = item.GetComponentsInChildren<Collider>(true);
            bool usable = false;
            foreach (var c in colliders)
            {
                // Non-convex mesh colliders cannot be used with a dynamic Rigidbody.
                var mesh = c as MeshCollider;
                if (mesh && !mesh.convex) { c.enabled = false; continue; }
                c.enabled = true; c.isTrigger = false; c.material = GroundedMaterial; usable = true;
            }
            if (!usable)
            {
                var box = item.AddComponent<BoxCollider>();
                var renderers = item.GetComponentsInChildren<Renderer>();
                if (renderers.Length > 0)
                {
                    var bounds = renderers[0].bounds;
                    foreach (var renderer in renderers) bounds.Encapsulate(renderer.bounds);
                    box.center = item.transform.InverseTransformPoint(bounds.center);
                    var scale = item.transform.lossyScale;
                    box.size = new Vector3(bounds.size.x / Mathf.Max(Mathf.Abs(scale.x), .001f), bounds.size.y / Mathf.Max(Mathf.Abs(scale.y), .001f), bounds.size.z / Mathf.Max(Mathf.Abs(scale.z), .001f));
                }
                box.material = GroundedMaterial;
            }
            var body = item.GetComponent<Rigidbody>();
            if (!body) body = item.AddComponent<Rigidbody>();
            body.mass = Mathf.Max(body.mass, 3f);
            body.isKinematic = false; body.useGravity = true;
            body.linearVelocity = Vector3.zero; body.angularVelocity = Vector3.zero;
            body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        }

        static PhysicsMaterial groundedMaterial;
        static PhysicsMaterial GroundedMaterial
        {
            get
            {
                if (!groundedMaterial) groundedMaterial = new PhysicsMaterial("DroppedItemGrounded") { bounciness = 0f, bounceCombine = PhysicsMaterialCombine.Minimum };
                return groundedMaterial;
            }
        }
    }
}
