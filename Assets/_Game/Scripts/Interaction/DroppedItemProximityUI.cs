using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace FastFoodPrototype
{
    [RequireComponent(typeof(PlayerInteraction))]
    public sealed class DroppedItemProximityUI : MonoBehaviour
    {
        public float pickupRange = 3f;
        [Min(.04f)] public float refreshInterval = .1f;
        const int VisibleRows = 5;
        PlayerInteraction interaction;
        readonly List<DroppedItem> nearby = new List<DroppedItem>();
        float nextRefresh;
        int lastRegistryVersion = -1;
        Vector3 lastPosition;
        GUIStyle panelStyle, rowStyle, priorityStyle, headerStyle;
        public IReadOnlyList<DroppedItem> Nearby => nearby;
        public DroppedItem First => nearby.Count > 0 ? nearby[0] : null;

        void Awake()
        {
            interaction = GetComponent<PlayerInteraction>();
            if (pickupRange <= 0) pickupRange = interaction.interactionDistance;
        }

        void Update()
        {
            // The registry version catches items entering/leaving the world immediately;
            // the short interval catches range changes and items changing state in place.
            if (Time.unscaledTime >= nextRefresh || lastRegistryVersion != DroppedItem.RegistryVersion ||
                (transform.position - lastPosition).sqrMagnitude > .01f)
            {
                RefreshNearby();
                nextRefresh = Time.unscaledTime + Mathf.Max(.04f, refreshInterval);
                lastPosition = transform.position;
                lastRegistryVersion = DroppedItem.RegistryVersion;
            }
            if (nearby.Count == 0 || ControlsMenu.BlocksGameplay || PlayerInventory.IsOpen ||
                BicycleRide.Active || StaffTaskUI.IsModal || NpcChatUI.IsOpen ||
                CityMapUI.Current && CityMapUI.Current.IsOpen ||
                !GameBindings.Pressed(GameAction.PickupNearby)) return;

            var item = nearby[0];
            if (PlayerInventory.Current && PlayerInventory.Current.TryStoreDropped(item)) RefreshNearby();
            else if (!IsValid(item)) RefreshNearby();
        }

        public void RefreshNearby()
        {
            nearby.Clear();
            float range = Mathf.Max(.1f, pickupRange > 0 ? pickupRange : interaction ? interaction.interactionDistance : 3f);
            float rangeSqr = range * range;
            foreach (var item in DroppedItem.ActiveItems)
            {
                if (!IsValid(item)) continue;
                var delta = item.transform.position - transform.position;
                if (delta.sqrMagnitude <= rangeSqr) nearby.Add(item);
            }
            nearby.Sort((a, b) =>
            {
                if (!a) return b ? 1 : 0;
                if (!b) return -1;
                int distance = (a.transform.position - transform.position).sqrMagnitude.CompareTo(
                    (b.transform.position - transform.position).sqrMagnitude);
                return distance != 0 ? distance : a.GetInstanceID().CompareTo(b.GetInstanceID());
            });
        }

        static bool IsValid(DroppedItem item)
        {
            if (!item || !item.isActiveAndEnabled || !item.gameObject.activeInHierarchy || (!item.stock && item.meal == MealKind.None)) return false;
            return !item.stock || !PlayerInventory.Current || !PlayerInventory.Current.Contains(item.stock);
        }

        string ItemName(DroppedItem item)
        {
            if (item.stock) return item.stock.Status;
            return item.meal == MealKind.Burger ? "Burger" : item.meal == MealKind.Fries ? "Khoai chiên" : "Nước uống";
        }

        void OnGUI()
        {
            if (nearby.Count == 0 || PlayerInventory.IsOpen || ControlsMenu.BlocksGameplay || StaffTaskUI.IsModal ||
                NpcChatUI.IsOpen || CityMapUI.Current && CityMapUI.Current.IsOpen) return;
            if (panelStyle == null)
            {
                panelStyle = new GUIStyle(GUI.skin.box) { alignment = TextAnchor.UpperLeft, padding = new RectOffset(12, 12, 10, 10) };
                rowStyle = new GUIStyle(GUI.skin.label) { fontSize = 15, richText = true, wordWrap = true };
                priorityStyle = new GUIStyle(rowStyle) { fontStyle = FontStyle.Bold };
                headerStyle = new GUIStyle(priorityStyle) { fontSize = 16 };
            }
            float width = Mathf.Max(1f, Mathf.Min(320f, Screen.width - 16f));
            int maxRows = Mathf.Clamp(Mathf.FloorToInt((Screen.height - 92f) / 24f), 1, VisibleRows);
            int rows = Mathf.Min(nearby.Count, maxRows);
            bool hasMore = nearby.Count > rows;
            float height = Mathf.Min(Screen.height - 16f, 54f + rows * 24f + (hasMore ? 20f : 0f));

            Vector2 mouse = Mouse.current != null ? Mouse.current.position.ReadValue() : new Vector2(Screen.width * .5f, Screen.height * .5f);
            Vector2 cursor = new Vector2(mouse.x, Screen.height - mouse.y);
            float x = cursor.x + 18f, y = cursor.y + 18f;
            if (x + width > Screen.width - 8f) x = cursor.x - width - 18f;
            if (y + height > Screen.height - 8f) y = cursor.y - height - 18f;
            x = Mathf.Clamp(x, 8f, Mathf.Max(8f, Screen.width - width - 8f));
            y = Mathf.Clamp(y, 8f, Mathf.Max(8f, Screen.height - height - 8f));

            GUI.BeginGroup(new Rect(x, y, width, height));
            GUI.Box(new Rect(0, 0, width, height), GUIContent.none, panelStyle);
            float rowY = 9f;
            GUI.Label(new Rect(12f, rowY, width - 24f, 24f), "VẬT PHẨM GẦN ĐÂY · " + nearby.Count, headerStyle);
            rowY += 25f;
            for (int i = 0; i < rows; i++)
            {
                var item = nearby[i];
                if (!item) continue;
                string label = i == 0 ? "<color=#ffd15c>[0] ƯU TIÊN</color>  " + ItemName(item) : "[" + i + "]  " + ItemName(item);
                GUI.Label(new Rect(12f, rowY, width - 24f, 24f), label, i == 0 ? priorityStyle : rowStyle);
                rowY += 24f;
            }
            if (hasMore)
            {
                GUI.Label(new Rect(12f, rowY, width - 24f, 20f), "+ " + (nearby.Count - rows) + " vật phẩm khác", rowStyle);
                rowY += 20f;
            }
            GUI.Label(new Rect(12f, rowY, width - 24f, 22f), GameBindings.Label(GameAction.PickupNearby) + " nhặt món [0] vào túi", rowStyle);
            GUI.EndGroup();
        }
    }
}
