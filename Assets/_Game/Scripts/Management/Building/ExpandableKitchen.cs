using System.Linq;
using UnityEngine;
namespace FastFoodPrototype
{
    public sealed class ExpandableKitchen : MonoBehaviour
    {
        public bool installed;
        void Start(){if(GetComponent<PersistIdentity>()&&!installed)RegisterNow();}
        GameObject Copy(GameObject source,Vector3 local)
        {
            var go=Instantiate(source,transform);go.transform.localPosition=local;go.transform.localRotation=Quaternion.identity;go.transform.localScale=source.transform.lossyScale;
            foreach(var m in go.GetComponentsInChildren<MonoBehaviour>(true)){m.enabled=false;Destroy(m);}foreach(var c in go.GetComponentsInChildren<Collider>(true))Destroy(c);foreach(var t in go.GetComponentsInChildren<Transform>(true))t.gameObject.layer=2;return go;
        }
        public void RegisterNow()
        {
            if(installed||!RestaurantTasks.Current)return;installed=true;var tasks=RestaurantTasks.Current;tasks.lanes=tasks.lanes.Where(l=>l&&l.gameObject.activeInHierarchy).ToArray();var source=tasks.day.burger;
            var lane=gameObject.AddComponent<CookingLane>();lane.index=tasks.lanes.Max(l=>l.index)+1;lane.compact=true;lane.relativeApproach=true;lane.workSurface=transform;
            var flow=gameObject.AddComponent<BurgerWorkflow>();flow.enabled=false;lane.workflow=flow;flow.recipe=source.recipe;flow.hud=source.hud;flow.carry=source.carry;flow.inventory=source.inventory;flow.customers=source.customers;flow.orderOwner=source;flow.orderBurgers=new GameObject[0];flow.orderCosts=new float[0];flow.rawPattyMaterial=source.rawPattyMaterial;flow.cookedPattyMaterial=source.cookedPattyMaterial;
            flow.grillPatty=Copy(source.grillPatty,new Vector3(-.2f,1.3f,0));flow.pickupPatty=Copy(source.pickupPatty,new Vector3(.2f,1.3f,0));flow.assemblyTray=Copy(source.assemblyTray,new Vector3(.35f,1.24f,0));flow.assemblyTrayPatty=Copy(source.assemblyTrayPatty,new Vector3(.2f,1.3f,0));flow.bottomBun=Copy(source.bottomBun,new Vector3(.35f,1.3f,0));flow.lettuce=Copy(source.lettuce,new Vector3(.35f,1.34f,0));flow.assembledPatty=Copy(source.assembledPatty,new Vector3(.35f,1.38f,0));flow.sauce=Copy(source.sauce,new Vector3(.35f,1.42f,0));flow.topBun=Copy(source.topBun,new Vector3(.35f,1.46f,0));flow.heldRaw=Copy(source.heldRaw,Vector3.zero);flow.heldPattyTray=Copy(source.heldPattyTray,Vector3.zero);flow.heldBurgerTray=Copy(source.heldBurgerTray,Vector3.zero);flow.InitializeVisuals();flow.enabled=true;tasks.lanes=tasks.lanes.Concat(new[]{lane}).ToArray();
        }
    }
}
