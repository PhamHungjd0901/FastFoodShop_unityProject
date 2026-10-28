using UnityEngine;
using UnityEngine.AI;
namespace FastFoodPrototype
{
    public sealed class CustomerActor : MonoBehaviour
    {
        public CustomerDirector director; public NavMeshAgent agent; public TMPro.TextMeshPro label;
        public int slot; public bool arrived, leaving; public float patience;
        public bool OrderAccepted;
        public OrderTicket ticket;
        public StaffMember orderReceiver;
        public MenuOrder order=new MenuOrder();
        public bool IsWaiting => arrived && !leaving;
        void Update()
        {
            if(!agent || !agent.isOnNavMesh)return;
            if(leaving)
            {
                if(!agent.pathPending && agent.remainingDistance<.3f){director.actors[slot]=null;Destroy(gameObject);}return;
            }
            if(!arrived && !agent.pathPending && agent.remainingDistance<.25f){arrived=true;director.day.hud.Notify("Khách gọi "+order.Summary+" ở mâm "+(slot+1));}
            if(!arrived)return;
            bool hasTasks=RestaurantTasks.Current;
            label.text=$"{order.Summary} · ${order.Price}\nMÂM {slot+1} · {Mathf.CeilToInt(patience)}s"+(hasTasks&&!OrderAccepted?"\nCHỜ NHẬN ORDER":"");
            bool collected=(!hasTasks||OrderAccepted)&&(MealService.Current?MealService.Current.Collect(this):director.day.burger.TakeOrder(slot));
            if(collected){director.day.RecordSale(MealService.Current?order.Price:director.burgerPrice);if(hasTasks)RestaurantTasks.Current.Paid(this);Leave("Cảm ơn! Đã thanh toán.");return;}
            patience-=Time.deltaTime;if(patience<=0){director.day.missed++;Leave("Chờ lâu quá, tôi đi đây.");}
        }
        void LateUpdate(){if(label&&Camera.main)label.transform.rotation=Quaternion.LookRotation(label.transform.position-Camera.main.transform.position);}
        public void Leave(string text){leaving=true;label.text=text;agent.SetDestination(director.entrance);director.day.hud.Notify(text);}
    }
}
