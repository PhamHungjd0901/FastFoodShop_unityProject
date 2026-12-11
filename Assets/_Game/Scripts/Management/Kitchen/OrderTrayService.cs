using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.AI;

namespace FastFoodPrototype
{
    public sealed class OrderTrayService : MonoBehaviour
    {
        MealService meals;
        BurgerStation[] stations;
        ServingTray[] counter;
        readonly List<ServingTray> trays = new List<ServingTray>();
        public static OrderTrayService Current { get; private set; }
        public int DirtyCount => trays.Count(t => t && t.IsOnTable && t.Dirty);
        StockSlot cleanShelf;
        public KitchenAppliance WashStation => FindObjectsByType<KitchenAppliance>(FindObjectsSortMode.None)
            .Where(a => a.process == KitchenProcess.Wash && a.workPoint)
            .OrderBy(a => Vector3.Distance(a.transform.position, meals.day.burger.transform.position)).FirstOrDefault();

        StockSlot CleanShelf()
        {
            if (cleanShelf) return cleanShelf;
            var wash = WashStation;
            if (!wash) return null;
            cleanShelf = FindObjectsByType<StockSlot>(FindObjectsSortMode.None)
                .Where(s => s.storage == SlotStorage.Utensils && !s.item && !s.reserved && !StockArea.IsWarehouse(s))
                .OrderBy(s => Vector3.Distance(s.transform.position, wash.workPoint.position)).FirstOrDefault();
            return cleanShelf;
        }

        public bool CanWashTray(ServingTray tray, KitchenAppliance wash) =>
            tray && tray.Dirty && wash && wash == WashStation && CleanShelf();

        public bool TryWashTray(ServingTray tray, KitchenAppliance wash)
        {
            if (!CanWashTray(tray, wash)) return false;
            var shelf = CleanShelf();
            if (meals.day.burger.carry.HeldTray == tray) meals.day.burger.carry.HeldTray = null;
            tray.Wash();
            StackClean(tray, shelf);
            return true;
        }

        void StackClean(ServingTray tray, StockSlot shelf)
        {
            cleanShelf = shelf;
            shelf.reserved = true;
            int count = trays.Count(t => t && t != tray && t.CleanStored && t.surface == shelf.transform);
            var anchor = shelf.anchor ? shelf.anchor : shelf.transform;
            tray.CleanStored = true;
            tray.SetDown(shelf.transform, anchor.position + Vector3.up * (.025f * count), anchor.rotation);
        }

        internal void Bind(MealService service)
        {
            meals = service;
            var flow = meals.day.burger;
            stations = new BurgerStation[flow.orderBurgers.Length];
            counter = new ServingTray[stations.Length];
            foreach (var station in FindObjectsByType<BurgerStation>(FindObjectsSortMode.None))
                if (station.workflow == flow && station.action == BurgerAction.Order && station.orderSlot >= 0 && station.orderSlot < stations.Length)
                    stations[station.orderSlot] = station;
            Current = this;
            for (int i = 0; i < stations.Length; i++) EnsureCounterTray(i);
        }

        void OnDestroy() { if (Current == this) Current = null; }

        ServingTray Create(Vector3 position, Quaternion rotation)
        {
            var tray = ServingTray.Create(this, position, rotation);
            trays.Add(tray);
            return tray;
        }

        IEnumerable<GameObject> CounterFoods(int slot)
        {
            yield return meals.day.burger.orderBurgers[slot];
            yield return meals.friesTrays[slot];
            yield return meals.drinkTrays[slot];
        }

        public bool CounterReserved(int slot)
        {
            var actor = meals.day.customers.actors[slot];
            return actor && actor.OrderAccepted && !actor.leaving || CounterFoods(slot).Any(food => food.activeSelf);
        }

        internal bool EnsureCounterTray(int slot)
        {
            if (counter[slot]) return true;
            var station = stations[slot];
            if (!station) return false;
            var tray = Create(station.transform.position, station.transform.rotation);
            tray.counterSlot = slot;
            tray.transform.SetParent(station.transform, true);
            tray.GetComponent<BoxCollider>().enabled = false;
            counter[slot] = tray;
            FitCounterFood(slot);
            return true;
        }

        void FitCounterFood(int slot)
        {
            var station = stations[slot].transform;
            float[] positions = { 0, -.155f, .155f };
            float[] sizes = { .19f, .12f, .11f };
            int i = 0;
            foreach (var food in CounterFoods(slot))
            {
                food.transform.SetParent(station, false);
                food.transform.localPosition = Vector3.zero;
                food.transform.localRotation = Quaternion.identity;
                CargoDelivery.Fit(food, sizes[i]);
                food.transform.position += station.TransformDirection(new Vector3(positions[i++], .031f, 0));
                foreach (var collider in food.GetComponentsInChildren<Collider>(true)) collider.enabled = false;
                ComputerStore.RepairMaterials(food);
            }
        }

        public string CounterPrompt(int slot)
        {
            if (slot < 0 || slot >= counter.Length || CounterReserved(slot)) return null;
            if (counter[slot]) return counter[slot].Prompt;
            return "Chỗ đặt mâm phục vụ đang trống";
        }

        public bool TakeCounterTray(int slot)
        {
            return slot >= 0 && slot < counter.Length && counter[slot] && TakePlayer(counter[slot]);
        }

        public bool CounterContact(int slot, out Vector3 contact)
        {
            contact = default;
            if (slot < 0 || slot >= stations.Length || !stations[slot]) return false;
            contact = stations[slot].transform.position + Vector3.up * .04f;
            return true;
        }

        public bool TakePlayer(ServingTray tray)
        {
            var carry = meals.day.burger.carry;
            if (!tray || !carry.HandsFree || tray.carrier || tray.cleaner || tray.diner) return false;
            if (tray.counterSlot >= 0)
            {
                if (CounterReserved(tray.counterSlot)) return false;
                counter[tray.counterSlot] = null;
            }
            carry.HeldTray = tray;
            var shelf = tray.surface ? tray.surface.GetComponent<StockSlot>() : null;
            tray.CleanStored = false;
            if (shelf)
            {
                var remaining = trays.Where(t => t && t != tray && t.CleanStored && t.surface == shelf.transform)
                    .OrderBy(t => t.transform.position.y).ToArray();
                shelf.reserved = remaining.Length > 0;
                var anchor = shelf.anchor ? shelf.anchor : shelf.transform;
                for (int i = 0; i < remaining.Length; i++)
                    remaining[i].transform.SetPositionAndRotation(anchor.position + Vector3.up * (.025f * i), anchor.rotation);
            }
            tray.Carry(carry.transform);
            return true;
        }

        internal bool HandOver(CustomerActor actor)
        {
            int slot = actor.slot;
            if (!EnsureCounterTray(slot)) return false;
            var tray = counter[slot];
            var served = new GameObject("Món đã giao").transform;
            served.SetParent(tray.transform, false);
            var originals = CounterFoods(slot).ToArray();
            var copies = new GameObject[originals.Length];
            for (int i = 0; i < originals.Length; i++)
            {
                copies[i] = Instantiate(originals[i], stations[slot].transform, false);
                copies[i].SetActive(false);
            }
            var visible = originals.Select(obj => obj.activeSelf).ToArray();
            meals.ClearTray(slot);
            meals.day.burger.orderBurgers[slot] = copies[0];
            meals.friesTrays[slot] = copies[1];
            meals.drinkTrays[slot] = copies[2];
            for (int i = 0; i < originals.Length; i++)
            {
                if (!visible[i]) { Destroy(originals[i]); continue; }
                originals[i].transform.SetParent(served, true);
                originals[i].SetActive(true);
            }
            if (visible[0]) tray.AddDiningPlate(originals[0].transform);
            else if (visible[1]) tray.AddDiningPlate(originals[1].transform);
            counter[slot] = null;
            actor.DiningTray = tray;
            tray.diner = actor;
            tray.Carry(actor.transform);
            return true;
        }

        public bool TrySetBackAtCounter(ServingTray tray, RaycastHit hit)
        {
            if (!CanSetBackAtCounter(tray, hit)) return false;
            var station = hit.collider.GetComponentInParent<BurgerStation>();
            int slot = station.orderSlot;
            tray.SetDown(station.transform, station.transform.position, station.transform.rotation);
            tray.counterSlot = slot;
            tray.GetComponent<BoxCollider>().enabled = false;
            counter[slot] = tray;
            FitCounterFood(slot);
            return true;
        }

        public bool CanSetBackAtCounter(ServingTray tray, RaycastHit hit)
        {
            var station = hit.collider.GetComponentInParent<BurgerStation>();
            if (!station || station.action != BurgerAction.Order || tray.Dirty) return false;
            int slot = station.orderSlot;
            return slot >= 0 && slot < stations.Length && stations[slot] == station && !counter[slot] &&
                !Physics.OverlapBox(station.transform.position + Vector3.up * .095f,
                    new Vector3(ServingTray.HalfSize.x, .025f, ServingTray.HalfSize.y), station.transform.rotation,
                    Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore).Any(c => c.GetComponentInParent<ServingTray>());
        }

        public ServingTray ClaimDirty(StaffMember staff)
        {
            var tray = trays.Where(t => t && t.Dirty && t.IsOnTable && !t.cleaner && !t.diner)
                .OrderBy(t => (t.transform.position - staff.transform.position).sqrMagnitude).FirstOrDefault();
            if (tray) tray.cleaner = staff;
            return tray;
        }

        public void ClearWashedTray(ServingTray tray)
        {
            if (!tray) return;
            trays.Remove(tray);
            tray.gameObject.SetActive(false);
            Destroy(tray.gameObject);
        }

        internal static bool TryApproach(Vector3 contact, NavMeshAgent agent, out Vector3 approach)
        {
            approach = default;
            if (!agent || !agent.enabled || !agent.isOnNavMesh) return false;
            var path = new NavMeshPath();
            float best = float.PositiveInfinity;
            for (int i = 0; i < 8; i++)
            {
                var direction = Quaternion.Euler(0, i * 45, 0) * Vector3.forward;
                var start = contact + direction * .85f;
                start.y = .15f;
                if (!NavMesh.SamplePosition(start, out var hit, .6f, agent.areaMask) ||
                    !agent.CalculatePath(hit.position, path) || path.status != NavMeshPathStatus.PathComplete) continue;
                var eye = hit.position + Vector3.up * 1.5f;
                var sight = contact - eye;
                if (Physics.Raycast(eye, sight.normalized, out var obstacle, sight.magnitude,
                    Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) &&
                    obstacle.distance < sight.magnitude - .45f) continue;
                float distance = (hit.position - agent.transform.position).sqrMagnitude;
                if (distance >= best) continue;
                approach = hit.position;
                best = distance;
            }
            return !float.IsPositiveInfinity(best);
        }

        internal ServingTraySave[] Capture()
        {
            var playerTray = meals.day.burger.carry.HeldTray;
            return trays.Where(t => t && t.counterSlot < 0 && (t.IsOnTable || t == playerTray)).Select(t => new ServingTraySave
            {
                dirty = t.Dirty || t.diner, held = t == playerTray, plate = t.HasPlate, cleanStored = t.CleanStored,
                position = t.transform.position, rotation = t.transform.rotation
            }).ToArray();
        }

        internal bool[] CaptureCounter() => counter.Select(t => t != null).ToArray();

        internal void Restore(ServingTraySave[] saved, bool[] occupiedCounter)
        {
            var carry = meals.day.burger.carry;
            carry.HeldTray = null;
            if (cleanShelf) cleanShelf.reserved = false;
            cleanShelf = null;
            foreach (var tray in trays.Where(t => t && t.counterSlot < 0).ToArray())
            {
                tray.gameObject.SetActive(false);
                ClearWashedTray(tray);
            }
            for (int i = 0; i < counter.Length; i++)
            {
                bool useTray = occupiedCounter == null || i >= occupiedCounter.Length || occupiedCounter[i];
                if (useTray) EnsureCounterTray(i);
                else if (counter[i])
                {
                    ClearWashedTray(counter[i]);
                    counter[i] = null;
                }
            }
            if (saved == null) return;
            foreach (var item in saved)
            {
                var tray = Create(item.position, item.rotation);
                if (item.plate) tray.AddDiningPlate(null);
                if (item.dirty) tray.FinishDining();
                if (item.cleanStored && CleanShelf())
                {
                    StackClean(tray, CleanShelf());
                    continue;
                }
                if (item.held && !carry.HeldTray)
                {
                    carry.HeldTray = tray;
                    tray.Carry(carry.transform);
                }
                else if (ServingSurface.FindBelow(item.position + Vector3.up * .12f, out var tabletop, out _, .35f))
                    tray.SetDown(tabletop, item.position, item.rotation);
            }
        }
    }

    internal static class ServingSurface
    {
        static readonly Vector2[] Corners = { new Vector2(-1,-1), new Vector2(-1,1), new Vector2(1,-1), new Vector2(1,1) };

        internal static Transform TableOf(Transform hit)
        {
            for (var current = hit; current; current = current.parent)
            {
                string name = current.name;
                if (name.IndexOf("table", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    name.IndexOf("counter", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    name.StartsWith("Bàn ", StringComparison.OrdinalIgnoreCase)) return current;
            }
            return null;
        }

        internal static bool FindBelow(Vector3 origin, out Transform table, out Vector3 point, float distance = 2f)
        {
            table = null;
            point = default;
            foreach (var hit in Physics.RaycastAll(origin, Vector3.down, distance, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore).OrderBy(h => h.distance))
            {
                if (hit.normal.y < .75f || hit.collider.GetComponentInParent<KitchenStation>()) continue;
                table = TableOf(hit.collider.transform);
                if (!table) continue;
                point = hit.point + Vector3.up * .005f;
                return true;
            }
            return false;
        }

        internal static bool HasSpace(Transform table, Vector3 position, Quaternion rotation, Vector2 halfSize)
        {
            foreach (var corner in Corners)
            {
                Vector3 offset = rotation * new Vector3(corner.x * halfSize.x, 0, corner.y * halfSize.y);
                if (!FindBelow(position + offset + Vector3.up * .06f, out var support, out _, .12f) || support != table) return false;
            }
            var half = new Vector3(halfSize.x, .115f, halfSize.y);
            var center = position + Vector3.up * .125f;
            foreach (var collider in Physics.OverlapBox(center, half, rotation, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            {
                if (collider.bounds.max.y < position.y + .025f) continue;
                if (collider.GetComponentInParent<StockSlot>() is StockSlot slot && !slot.item) continue;
                if (collider.GetComponentInParent<CleaningSpot>()) continue;
                return false;
            }
            var area = new Bounds(center, 2 * new Vector3(halfSize.magnitude, half.y, halfSize.magnitude));
            foreach (var item in table.GetComponentsInChildren<StockItem>())
                if (item.visual && item.visual.GetComponentsInChildren<Renderer>().Any(r => r.bounds.Intersects(area))) return false;
            return true;
        }

        internal static bool TryDiningPlace(CustomerSeat seat, out Transform table, out Vector3 point)
        {
            table = null;
            point = default;
            if (!seat || !seat.table) return false;
            Vector3 heading = seat.Facing * Vector3.forward;
            Vector3 right = seat.Facing * Vector3.right;
            for (int i = 0; i < 9; i++)
            {
                float forward = .42f + (i / 3) * .13f;
                float lateral = i % 3 == 0 ? 0 : i % 3 == 1 ? -.22f : .22f;
                Vector3 sample = seat.transform.position + heading * forward + right * lateral;
                sample.y = seat.floorHeight + 1.8f;
                if (FindBelow(sample, out table, out point) && HasSpace(table, point, seat.Facing, ServingTray.HalfSize)) return true;
            }
            return false;
        }
    }
}
