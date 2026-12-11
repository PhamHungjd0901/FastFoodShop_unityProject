using System;
using UnityEngine;

namespace FastFoodPrototype
{
    [Serializable]
    public sealed class ServingTraySave
    {
        public bool dirty, held, plate, cleanStored;
        public Vector3 position;
        public Quaternion rotation;
    }

    [DefaultExecutionOrder(220)]
    public sealed class ServingTray : KitchenStation
    {
        internal OrderTrayService service;
        internal int counterSlot = -1;
        internal StaffMember cleaner;
        internal CustomerActor diner;
        internal Transform surface;
        internal Transform carrier;
        Transform diningPlate, platedFood;
        Vector3 plateLocalPosition;
        public bool Dirty { get; private set; }
        public bool CleanStored { get; internal set; }
        internal bool HasPlate => diningPlate;
        public bool IsOnTable => !carrier && counterSlot < 0;
        BoxCollider body;
        public static readonly Vector2 HalfSize = new Vector2(.24f, .16f);
        public Vector3 FoodCenter => transform.TransformPoint(new Vector3(0, .036f, 0));

        internal static ServingTray Create(OrderTrayService service, Vector3 position, Quaternion rotation)
        {
            var tray = new GameObject("Mâm phục vụ").AddComponent<ServingTray>();
            tray.service = service;
            tray.stationName = "Mâm phục vụ";
            var model = Instantiate(ComputerStore.Catalog.Find("trays").prefab, tray.transform, false);
            foreach (var collider in model.GetComponentsInChildren<Collider>(true)) collider.enabled = false;
            ComputerStore.RepairMaterials(model);
            CargoDelivery.Fit(model, HalfSize.x * 2);
            tray.body = tray.gameObject.AddComponent<BoxCollider>();
            tray.body.size = new Vector3(HalfSize.x * 2, .07f, HalfSize.y * 2);
            tray.body.center = new Vector3(0, .035f, 0);
            tray.transform.SetPositionAndRotation(position, rotation);
            return tray;
        }

        public override string Prompt
        {
            get
            {
                if (cleaner || diner) return diner ? "Khách đang dùng mâm" : "Nhân viên đang dọn mâm";
                if (counterSlot >= 0 && service.CounterReserved(counterSlot)) return "Mâm đang dùng cho đơn hàng";
                return Dirty ? "[E] Nhấc mâm đã dùng" : "[E] Cầm mâm";
            }
        }
        public override bool CanInteractFrom(Vector3 position) => !carrier && Vector3.Distance(position, transform.position) < 3.25f;
        public override void Interact() => service.TakePlayer(this);

        internal void Carry(Transform owner)
        {
            carrier = owner;
            surface = null;
            counterSlot = -1;
            body.enabled = false;
            transform.SetParent(owner, true);
            FollowCarrier();
        }

        internal void SetDown(Transform table, Vector3 position, Quaternion rotation)
        {
            carrier = null;
            surface = table;
            transform.SetParent(table, true);
            transform.SetPositionAndRotation(position, rotation);
            body.enabled = true;
            Physics.SyncTransforms();
        }

        internal void FinishDining()
        {
            if (diningPlate)
            {
                if (platedFood) Destroy(platedFood.gameObject);
                diningPlate.SetParent(transform, false);
                diningPlate.SetLocalPositionAndRotation(plateLocalPosition, Quaternion.identity);
            }
            var food = transform.Find("Món đã giao");
            if (food) Destroy(food.gameObject);
            diner = null;
            Dirty = true;
        }

        internal void Wash()
        {
            var food = transform.Find("Món đã giao");
            if (food) Destroy(food.gameObject);
            if (platedFood) Destroy(platedFood.gameObject);
            platedFood = null;
            diner = null;
            cleaner = null;
            Dirty = false;
        }

        internal void AddDiningPlate(Transform food)
        {
            var position = food ? food.position - Vector3.up * .015f : FoodCenter;
            var prefab = Resources.Load<GameObject>("CarryPlate");
            if (!prefab) return;
            diningPlate = Instantiate(prefab, food ? food.parent : transform).transform;
            foreach (var collider in diningPlate.GetComponentsInChildren<Collider>(true)) collider.enabled = false;
            CargoDelivery.Fit(diningPlate.gameObject, .21f);
            var plate = diningPlate.GetComponent<FoodPlate>();
            diningPlate.position = position;
            if (food)
            {
                if (plate && plate.anchor) food.position = plate.anchor.position;
                food.SetParent(diningPlate, true);
                platedFood = food;
            }
            plateLocalPosition = diningPlate.localPosition;
        }

        void LateUpdate()
        {
            if (carrier) FollowCarrier();
            if (!diningPlate || !diner || carrier) return;
            var animation = diner.GetComponent<CookingNpcAnimation>();
            if (diner.Phase == CustomerPhase.Eating && animation && animation.props && animation.IsActive)
            {
                Vector3 position = animation.props.GripPoint(true) + Vector3.up * .015f;
                diningPlate.SetPositionAndRotation(position, diner.Seat ? diner.Seat.Facing : diner.transform.rotation);
            }
            else diningPlate.SetLocalPositionAndRotation(plateLocalPosition, Quaternion.identity);
        }

        void FollowCarrier()
        {
            var animation = carrier.GetComponent<CookingNpcAnimation>();
            var animator = animation ? animation.animator : null;
            var hips = animation ? animation.Bone(HumanBodyBones.Hips) : null;
            var third = carrier.GetComponent<IUHThirdPerson>();
            Vector3 direction = third && third.visual ? third.visual.forward : carrier.forward;
            direction.y = 0;
            var rotation = direction.sqrMagnitude > .001f ? Quaternion.LookRotation(direction) : Quaternion.identity;
            var center = (hips ? hips.position : carrier.position + Vector3.up * .85f) + rotation * new Vector3(0, .22f, .44f);
            if (animation && animation.props && animator && animator.avatar && animator.isHuman && !animation.IsActive)
                animation.props.HoldServingPlate(transform, center, rotation);
            else transform.SetPositionAndRotation(center, rotation);
        }
    }
}
