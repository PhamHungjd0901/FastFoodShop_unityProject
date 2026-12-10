using System.Collections.Generic;
using UnityEngine;

namespace FastFoodPrototype
{
    public sealed class StockStackDisplay : MonoBehaviour
    {
        public StockSlot slot;
        public int maxVisible = 6;
        public float spacing = .035f;
        readonly List<GameObject> layers = new List<GameObject>();
        GameObject template;
        int lastCount = -1;

        void Update()
        {
            var item = slot ? slot.item : null;
            var source = item && item.ingredient == IngredientKind.Beef ? item.visual : null;
            int count = source ? Mathf.Clamp(item.units, 1, maxVisible) - 1 : 0;
            if (template == source && lastCount == count) return;
            Clear(); template = source; lastCount = count;
            for (int i = 0; i < count; i++)
            {
                var copy = Instantiate(source, transform);
                copy.name = "Thịt xếp chồng " + (i + 2);
                copy.hideFlags = HideFlags.DontSave;
                copy.transform.position = source.transform.position + Vector3.up * spacing * (i + 1);
                copy.transform.rotation = source.transform.rotation;
                copy.transform.localScale = new Vector3(source.transform.lossyScale.x / transform.lossyScale.x,
                    source.transform.lossyScale.y / transform.lossyScale.y, source.transform.lossyScale.z / transform.lossyScale.z);
                foreach (var collider in copy.GetComponentsInChildren<Collider>()) collider.enabled = false;
                layers.Add(copy);
            }
        }

        void Clear()
        {
            foreach (var layer in layers) if (layer)
            {
                if (Application.isPlaying) Destroy(layer); else DestroyImmediate(layer);
            }
            layers.Clear();
        }
        void OnDisable() { Clear(); template = null; lastCount = -1; }
    }
}
