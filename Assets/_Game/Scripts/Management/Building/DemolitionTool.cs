using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
namespace FastFoodPrototype
{
    public sealed class DemolitionTool : MonoBehaviour
    {
        public ShopDay day; public PlayerInteraction interaction;
        public bool IsActive {get;private set;}
        public float Progress => hold/2;
        public DemolitionPart Target {get;private set;}
        public string Hint => !IsActive ? "" : Target ? $"THÁO DỠ · {Target.title}\nGiữ {GameBindings.Label(GameAction.ContextAction)} 2 giây · Z hoàn tác · X thoát" : "THÁO DỠ · Nhìn mảng tường / đồ có thể tháo\nGiữ "+GameBindings.Label(GameAction.ContextAction)+" 2 giây · Z hoàn tác · X thoát";
        float hold; readonly Stack<(DemolitionPart part,Bounds bounds,HashSet<Collider> originalJoints)> undo=new Stack<(DemolitionPart,Bounds,HashSet<Collider>)>();
        static Vector3 Half(Bounds bounds) => Vector3.Max(bounds.extents-new Vector3(.03f,.15f,.03f),Vector3.one*.025f);
        void Update()
        {
            if (ControlsMenu.BlocksGameplay) return;
            if(StaffTaskUI.IsModal)return;
            var keys=Keyboard.current;if(keys==null)return;
            if(GameBindings.Pressed(GameAction.Demolish) && Cursor.lockState==CursorLockMode.Locked)
            {
                if(day.shop.IsOpen||day.customers.ActiveCount>0||day.placement.IsPlacing){day.hud.Notify("Đóng quán và chờ khách rời đi trước khi tháo dỡ.");return;}
                IsActive=!IsActive;hold=0;
            }
            if(!IsActive)return;
            if(day.shop.IsOpen||day.computer.IsVisible||day.sleeping){IsActive=false;hold=0;return;}
            if(GameBindings.Pressed(GameAction.Undo))UndoLast();
            DemolitionPart target=null;
            if(Physics.Raycast(interaction.fpsCamera.transform.position,interaction.fpsCamera.transform.forward,out var hit,3,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))target=hit.collider.GetComponentInParent<DemolitionPart>();
            if(Target!=target){Target=target;hold=0;}
            if(!Target||!GameBindings.Held(GameAction.ContextAction)){hold=0;return;}
            hold+=Time.deltaTime;if(hold>=2){Remove(Target);hold=0;Target=null;}
        }
        public bool Remove(DemolitionPart part)
        {
            if(day.tasks&&day.tasks.AnyBusy||day.employee&&day.employee.IsBusy){day.hud.Notify("Chờ nhân viên làm xong rồi tháo dỡ.");return false;}
            if(day.shop.IsOpen||day.customers.ActiveCount>0||day.placement.IsPlacing||!day.burger.carry.HandsFree)return false;
            if(!part||!part.gameObject.activeSelf)return false;
            if(!part.CanRemove(out string why)){day.hud.Notify(why);return false;}
            var renderers=part.GetComponentsInChildren<Renderer>().Where(r=>!r.GetComponent<TMPro.TMP_Text>()).ToArray();var bounds=renderers.Length>0?renderers[0].bounds:new Bounds(part.transform.position,Vector3.one);foreach(var r in renderers.Skip(1))bounds.Encapsulate(r.bounds);
            var joints=new HashSet<Collider>(Physics.OverlapBox(bounds.center,Half(bounds),Quaternion.identity,Physics.AllLayers,QueryTriggerInteraction.Ignore).Where(c=>c.gameObject.layer!=2&&!c.GetComponentInParent<MovableEquipment>()));
            part.gameObject.SetActive(false);undo.Push((part,bounds,joints));day.customers.InvalidateNavigation();Physics.SyncTransforms();day.hud.Notify("Đã tháo "+part.title+". Z hoàn tác trong chế độ tháo dỡ.");return true;
        }
        public bool UndoLast()
        {
            if(day.shop.IsOpen||day.customers.ActiveCount>0||undo.Count==0)return false;
            var record=undo.Pop();var p=record.part;if(!p)return false;
            if(Physics.OverlapBox(record.bounds.center,Half(record.bounds),Quaternion.identity,Physics.AllLayers,QueryTriggerInteraction.Ignore).Any(c=>!c.transform.IsChildOf(p.transform)&&!record.originalJoints.Contains(c)&&c.bounds.max.y>.2f))
            {undo.Push(record);day.hud.Notify("Dọn vật và lùi khỏi chỗ cũ trước khi hoàn tác.");return false;}
            p.gameObject.SetActive(true);day.customers.InvalidateNavigation();Physics.SyncTransforms();return true;
        }
    }
}
