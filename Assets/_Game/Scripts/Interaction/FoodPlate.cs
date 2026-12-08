using UnityEngine;

namespace FastFoodPrototype
{
    public enum CarryItemType { Automatic, Ordinary, Food }
    // A presentation child: the StockItem or meal remains the gameplay and physics owner.
    public sealed class FoodPlate : MonoBehaviour
    {
        public Transform anchor;
        public static FoodPlate Ensure(GameObject food)
        {
            var existing=food.GetComponentInChildren<FoodPlate>();if(existing)return existing;
            var prefab=Resources.Load<GameObject>("CarryPlate");if(!prefab)return null;
            var renderers=food.GetComponentsInChildren<Renderer>();
            var bounds=renderers.Length>0?renderers[0].bounds:new Bounds(food.transform.position,Vector3.one*.2f);
            foreach(var r in renderers)bounds.Encapsulate(r.bounds);
            var plate=Instantiate(prefab,food.transform);plate.name="Carry plate";
            var result=plate.GetComponent<FoodPlate>();
            plate.transform.rotation=Quaternion.identity;
            plate.transform.position=new Vector3(bounds.center.x,bounds.min.y,bounds.center.z);
            if(result.anchor)plate.transform.position+=plate.transform.position-result.anchor.position;
            foreach(var t in plate.GetComponentsInChildren<Transform>(true))t.gameObject.layer=food.layer;
            foreach(var c in plate.GetComponentsInChildren<Collider>(true))c.enabled=false;
            result.Fit();
            return result;
        }
        // Widest food (left-right) that still fits between the two supporting hands without clipping them.
        const float MaxWidthBetweenHands=.28f;
        // Faces the food and plate with the carrier, turning long food lengthwise so it stays clear of the hands,
        // then seats the food in the exact centre of the plate surface.
        public void Seat(Transform food,Quaternion facing)
        {
            food.rotation=facing;transform.rotation=facing;
            if(FoodBounds(out var size)&&size.size.x>MaxWidthBetweenHands&&size.size.z<size.size.x)
            {food.rotation=facing*Quaternion.Euler(0,90,0);transform.rotation=facing;}
            Fit();
        }
        // Moves the plate (a child of the food) so the anchor sits under the food's centre and the food rests on the surface.
        public bool Fit()
        {
            if(!anchor||!FoodBounds(out var food))return false;
            var surface=transform.InverseTransformPoint(anchor.position);
            transform.position+=transform.TransformVector(new Vector3(food.center.x-surface.x,food.min.y-surface.y,food.center.z-surface.z));
            return true;
        }
        // Bounds of the visible food (the plate excluded), measured in the plate's own space so the carrier's yaw does not skew them.
        bool FoodBounds(out Bounds bounds)
        {
            bounds=default;bool any=false;
            var owner=transform.parent;if(!owner)return false;
            foreach(var r in owner.GetComponentsInChildren<Renderer>())
            {
                if(!r.enabled||r.transform.IsChildOf(transform))continue;
                var local=r.localBounds;
                for(int i=0;i<8;i++)
                {
                    var corner=local.center+Vector3.Scale(local.extents,new Vector3((i&1)==0?-1:1,(i&2)==0?-1:1,(i&4)==0?-1:1));
                    var p=transform.InverseTransformPoint(r.transform.TransformPoint(corner));
                    if(any)bounds.Encapsulate(p);else{bounds=new Bounds(p,Vector3.zero);any=true;}
                }
            }
            return any;
        }
        public static void Remove(GameObject food)
        {
            var plate=food.GetComponentInChildren<FoodPlate>(true);if(plate){plate.gameObject.SetActive(false);Destroy(plate.gameObject);}
        }
    }
}
