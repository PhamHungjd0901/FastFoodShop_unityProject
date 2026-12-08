using UnityEngine;

namespace FastFoodPrototype
{
    public enum FoodStorage { Dry, Chilled, Frozen, Utensil }
    public sealed class StockItem : MonoBehaviour
    {
        public string displayName;
        public CarryItemType carryType;
        public bool NeedsPlate => carryType == CarryItemType.Food || carryType == CarryItemType.Automatic && processed && ingredient != IngredientKind.None && !(GetComponent<DeliveryPackage>() && GetComponent<DeliveryPackage>().sealedBox);
        public IngredientKind ingredient;
        public int units = 1;
        public float portionCost;
        public int visualState;
        public GameObject rawVisual;
        public FoodStorage storage;
        public bool canHeat, canFry, canCut, canWash;
        public GameObject cookedVisual, cutVisual;
        public GameObject visual;
        public bool processed, washed;
        public string Status => displayName + (ingredient != IngredientKind.None ? " · " + units + " phần" : "") + (processed ? " · đã sơ chế" : "") + (washed ? " · sạch" : "");

        public void ReplaceVisual(GameObject prefab)
        {
            if (!prefab) return;
            if (visual) Destroy(visual);
            visual = Instantiate(prefab, transform);
            visual.transform.localPosition = Vector3.zero;
            visual.transform.localRotation = Quaternion.identity;
            foreach (var c in visual.GetComponentsInChildren<Collider>()) Destroy(c);
            foreach (var t in visual.GetComponentsInChildren<Transform>()) t.gameObject.layer = gameObject.layer;
        }
    }
}
