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
        public bool Available => gameObject.activeInHierarchy&&!cook&&!workflow.EmployeeOwns;
        public Vector3 Approach(BurgerAction action)
        {
            if(compact){var p=relativeApproach?workSurface.TransformPoint(approachOffset):workSurface.position+approachOffset;p.y=.15f;return p;}
            var stations=FindObjectsByType<BurgerStation>(FindObjectsSortMode.None);
            foreach(var s in stations)if(s.workflow==workflow&&s.action==action&&s.action!=BurgerAction.Order)
                return new Vector3(s.transform.position.x,.15f,s.transform.position.z-1.3f);
            return new Vector3(-5,.15f,18.9f);
        }
    }
}
