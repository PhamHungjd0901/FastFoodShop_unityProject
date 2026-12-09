using UnityEngine;
namespace FastFoodPrototype
{
    public enum TicketState { Printed, Cooking, AtCounter, Paid, Cancelled }
    public sealed class OrderTicket : MonoBehaviour
    {
        public int number,slot,laneIndex=-1;
        public TicketState state;
        public CustomerActor customer;
        public StaffMember owner;
        public GameObject paper;
        public Material paperMaterial;
        public TMPro.TMP_Text label;
        public void Refresh()
        {if(label)label.text=$"PHIẾU #{number:000}\nMÂM {slot+1}\n"+(customer?customer.order.Summary+"\n$"+customer.order.Price:"Burger")+"\n"+(state==TicketState.Printed?"CHỜ BẾP":state==TicketState.Cooking?"ĐANG LÀM":state==TicketState.AtCounter?"ĐÃ GIAO":"KẾT THÚC");}
        public void Carry(Transform hand){if(!paper)return;paper.transform.SetParent(hand,false);paper.transform.localPosition=new Vector3(.18f,0,.05f);paper.transform.localRotation=Quaternion.identity;}
        public void Place(Transform parent,Vector3 position){if(!paper)return;paper.transform.SetParent(parent,true);paper.transform.SetPositionAndRotation(position,Quaternion.identity);Refresh();}
        void OnDestroy(){if(paper)Destroy(paper);if(paperMaterial)Destroy(paperMaterial);}
    }
}
