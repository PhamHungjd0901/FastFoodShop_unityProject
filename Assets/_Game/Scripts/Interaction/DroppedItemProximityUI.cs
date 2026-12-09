using System.Collections.Generic;
using UnityEngine;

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
        GUIStyle panelStyle, rowStyle, priorityStyle;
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
                BicycleRide.Active || StaffTaskUI.IsModal || Cursor.lockState != CursorLockMode.Locked ||
                !GameBindings.Pressed(GameAction.PickupNearby)) return;

            var item = nearby[0];
            if (PlayerInventory.Current && PlayerInventory.Current.TryStoreDropped(item)) RefreshNearby();
            else if (!item || !item.isActiveAndEnabled) RefreshNearby();
        }

        public void RefreshNearby()
        {
            nearby.Clear();
            float range = Mathf.Max(.1f, pickupRange > 0 ? pickupRange : interaction ? interaction.interactionDistance : 3f);
            float rangeSqr = range * range;
            foreach (var item in DroppedItem.ActiveItems)
            {
                if (!item || !item.isActiveAndEnabled || !item.gameObject.activeInHierarchy ||
                    (!item.stock && item.meal == MealKind.None)) continue;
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

        string ItemName(DroppedItem item)
        {
            if (item.stock) return item.stock.Status;
            return item.meal == MealKind.Burger ? "Burger" : item.meal == MealKind.Fries ? "Khoai chiên" : "Nước uống";
        }

        void OnGUI()
        {
            if (nearby.Count == 0 || PlayerInventory.IsOpen || ControlsMenu.BlocksGameplay || StaffTaskUI.IsModal ||
                NpcChatUI.IsOpen || CityMapUI.Current && CityMapUI.Current.IsOpen || Cursor.lockState != CursorLockMode.Locked) return;
            if (panelStyle == null)
            {
                panelStyle = new GUIStyle(GUI.skin.box) { alignment = TextAnchor.UpperLeft, padding = new RectOffset(12, 12, 10, 10) };
                rowStyle = new GUIStyle(GUI.skin.label) { fontSize = 16, richText = true, wordWrap = true };
                priorityStyle = new GUIStyle(rowStyle) { fontStyle = FontStyle.Bold };
            }
            int rows = Mathf.Min(nearby.Count, VisibleRows);
            float width = Mathf.Min(360, Screen.width - 32);
            float height = 42 + rows * 27 + (nearby.Count > rows ? 24 : 0);
            GUILayout.BeginArea(new Rect(16, 16, width, height), panelStyle);
            GUILayout.Label("VẬT PHẨM GẦN ĐÂY · " + nearby.Count, priorityStyle);
            for (int i = 0; i < rows; i++)
            {
                var item = nearby[i];
                if (!item) continue;
                GUILayout.Label(i == 0 ? "<color=#ffd15c>[0] ƯU TIÊN</color>  " + ItemName(item) : "[" + i + "]  " + ItemName(item),
                    i == 0 ? priorityStyle : rowStyle);
            }
            if (nearby.Count > rows) GUILayout.Label("+ " + (nearby.Count - rows) + " vật phẩm khác", rowStyle);
            GUILayout.Label(GameBindings.Label(GameAction.PickupNearby) + " nhặt món [0] vào túi", rowStyle);
            GUILayout.EndArea();
        }
    }
}
