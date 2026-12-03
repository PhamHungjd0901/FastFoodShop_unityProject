using UnityEngine;
namespace FastFoodPrototype
{
    public sealed class CookingLane : MonoBehaviour
    {
        public int index;
        public BurgerWorkflow workflow;
        public bool compact;
        public bool relativeApproach;
        public Transform workSurface;
        public Vector3 approachOffset=new Vector3(0,0,-1.2f);
        public StaffMember cook;
        public bool fittedCookingContacts;
        public KitchenWorkPoint grillSite, pickupSite, assemblySite, prepSite;
        public KitchenWorkPoint Site(BurgerAction action)
        {
            if(action==BurgerAction.Grill||action==BurgerAction.RawPatty)return grillSite;
            if(action==BurgerAction.PickupTray)return pickupSite?pickupSite:grillSite;
            if(action==BurgerAction.Lettuce&&prepSite)return prepSite;
            return assemblySite;
        }
        public Vector3 MotionContact(BurgerAction action)
        {
            var site=Site(action);if(site)return site.transform.position;
            if(action==BurgerAction.Grill||action==BurgerAction.RawPatty||action==BurgerAction.PickupTray)
                return workflow.grillPatty.transform.position;
            var p=workflow.bottomBun.transform.position;p.y=workSurface.position.y;
            if(action==BurgerAction.Lettuce)p+=(workSurface?workSurface.right:transform.right)*.45f;
            return p;
        }
        public bool Available => gameObject.activeInHierarchy&&!cook&&!workflow.EmployeeOwns&&!workflow.PlayerOwns;
        public Vector3 Approach(BurgerAction action)
        {
            var site=Site(action);if(site)return site.StandPosition;
            if(fittedCookingContacts)
            {
                var p=MotionContact(action);p+=(workSurface?workSurface.forward:transform.forward)*(compact?.70f:-.60f);p.y=.15f;return p;
            }
            if(compact){var p=relativeApproach?workSurface.TransformPoint(approachOffset):workSurface.position+approachOffset;p.y=.15f;return p;}
            var stations=FindObjectsByType<BurgerStation>(FindObjectsSortMode.None);
            foreach(var s in stations)if(s.workflow==workflow&&s.action==action&&s.action!=BurgerAction.Order)
                return new Vector3(s.transform.position.x,.15f,s.transform.position.z-1.3f);
            return new Vector3(-5,.15f,18.9f);
        }
    }
}
