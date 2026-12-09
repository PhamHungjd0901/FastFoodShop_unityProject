using UnityEngine;
namespace FastFoodPrototype
{
    public sealed class DemolitionPart : MonoBehaviour
    {
        public string title;
        public bool wall;
        public bool CanRemove(out string why)
        {
            why="";
            var movable=GetComponent<MovableEquipment>();if(movable&&!movable.CanMove(out why))return false;
            if(GetComponentInChildren<SleepSofa>()||GetComponentInChildren<BurgerStation>()) {why="Giữ lại trạm thiết yếu của quy trình burger.";return false;}
            foreach(var slot in GetComponentsInChildren<StockSlot>())if(slot.item||slot.reserved){why="Lấy hết đồ khỏi thiết bị trước khi tháo.";return false;}
            foreach(var a in GetComponentsInChildren<KitchenAppliance>())if(a.Item){why="Thiết bị đang chứa món.";return false;}
            return true;
        }
    }
}
