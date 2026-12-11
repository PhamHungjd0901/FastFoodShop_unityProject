using UnityEngine;

namespace FastFoodPrototype
{
    public enum FoodStorage { Dry, Chilled, Frozen, Utensil }
    public sealed class StockItem : MonoBehaviour
    {
        public string displayName;
        public CarryItemType carryType;
        public bool IsServingWare => GetComponent<DeliveryPackage>() is DeliveryPackage package &&
            !package.sealedBox && package.storeItem != null;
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
        public bool CanWash => canWash || ingredient == IngredientKind.Lettuce;
        public bool NeedsWashBeforeCut => ingredient == IngredientKind.Lettuce && !washed;
        public bool ReadyForBurger => ingredient != IngredientKind.Lettuce || washed && processed && visualState == 2;
        public bool IsRaw(IngredientKind kind) => ingredient==kind&&units>0&&!processed&&!(GetComponent<DeliveryPackage>()&&GetComponent<DeliveryPackage>().sealedBox);

        void Start() => ComputerStore.RepairMaterials(visual);

        public StockItem SplitOne()
        {
            if(units<=1)return this;
            var portion=Instantiate(gameObject).GetComponent<StockItem>();
            portion.name=displayName+" / 1 phần";portion.units=1;units--;
            PersistIdentity.Ensure(portion.gameObject);
            var identity=portion.GetComponent<PersistIdentity>();
            identity.id=System.Guid.NewGuid().ToString("N");identity.spawned=true;
            var day=ShopDay.Current;
            if(day&&day.delivery&&day.delivery.catalogue)
            {
                var product=System.Array.Find(day.delivery.catalogue.products,p=>p.ingredient&&p.ingredient.ingredient==ingredient);
                if(product!=null)identity.productId=product.id;
            }
            return portion;
        }
        public string Status => displayName + (ingredient != IngredientKind.None ? " · " + units + " phần" : "") + (processed ? " · đã sơ chế" : "") + (washed ? " · sạch" : "");

        public void ReplaceVisual(GameObject prefab)
        {
            if (!prefab) return;
            if (visual) Destroy(visual);
            visual = Instantiate(prefab, transform);
            visual.transform.localPosition = Vector3.zero;
            visual.transform.localRotation = Quaternion.identity;
            ComputerStore.RepairMaterials(visual);
            foreach (var c in visual.GetComponentsInChildren<Collider>()) Destroy(c);
            foreach (var t in visual.GetComponentsInChildren<Transform>()) t.gameObject.layer = gameObject.layer;
        }
    }
}
