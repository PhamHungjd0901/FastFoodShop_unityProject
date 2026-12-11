using UnityEngine;
using UnityEngine.InputSystem;
namespace FastFoodPrototype
{
    public enum CityDialogueKind {Business,Punk,Police}
    [DefaultExecutionOrder(-900)]
    public sealed class CityDialogueUI:MonoBehaviour
    {
        public static CityDialogueUI Current {get;private set;}
        public static bool IsOpen=>Current&&Current.open;
        bool open,oldControl,oldCursor;CursorLockMode oldLock;float oldScale;
        CityDialogueKind kind;CityLifeController city;FPSController player;
        GUIStyle body,title,button;
        string notice;
        void Awake(){Current=this;city=GetComponent<CityLifeController>();}
        public void Open(CityDialogueKind value)
        {
            if(value==CityDialogueKind.Punk&&city.punk&&NpcChatUI.Current){city.punk.Interact();return;}
            if(open||ControlsMenu.IsOpen||PlayerInventory.IsOpen||IngredientStockUI.IsOpen||StaffTaskUI.IsModal)return;
            player=city.day.burger.carry.GetComponent<FPSController>();if(!player||!player.enabled)return;
            kind=value;notice=null;oldControl=player.CanControl;oldCursor=Cursor.visible;oldLock=Cursor.lockState;oldScale=Time.timeScale;
            open=true;player.CanControl=false;player.UnlockCursor();Time.timeScale=0;
        }
        public void Close(){if(!open)return;open=false;Time.timeScale=oldScale;if(player)player.CanControl=oldControl;Cursor.visible=oldCursor;Cursor.lockState=oldLock;}
        bool CanShowButtons=>city&&city.Ready&&!ControlsMenu.BlocksGameplay&&!StaffTaskUI.IsModal&&!BicycleRide.Active;
        Rect BusinessRect=>new Rect(Screen.width-188,78,172,32);
        Rect PoliceRect=>new Rect(Screen.width-188,116,172,32);
        void Update()
        {
            if(open){if(Keyboard.current!=null&&Keyboard.current.escapeKey.wasPressedThisFrame)Close();return;}
            if(!CanShowButtons||Mouse.current==null||Cursor.lockState==CursorLockMode.Locked)return;
            var pointer=Mouse.current.position.ReadValue();pointer.y=Screen.height-pointer.y;
            // Nút giao diện nhận cú bấm trước khi FPSController khóa chuột trở lại.
            if(BusinessRect.Contains(pointer)||city.data.refused&&!city.data.arrested&&PoliceRect.Contains(pointer))GameBindings.Consume(GameAction.Primary);
        }
        bool Choice(string text)=>GUILayout.Button(text,button,GUILayout.Height(42));
        void OnGUI()
        {
            if(!city||!city.Ready)return;
            if(body==null){body=new GUIStyle(GUI.skin.label){fontSize=17,wordWrap=true};title=new GUIStyle(body){fontSize=23,fontStyle=FontStyle.Bold};button=new GUIStyle(GUI.skin.button){fontSize=16,wordWrap=true};}
            if(!open)
            {
                if(!CanShowButtons)return;
                if(GUI.Button(BusinessRect,"Quán & khách",button))Open(CityDialogueKind.Business);
                if(city.data.refused&&!city.data.arrested&&GUI.Button(PoliceRect,"Gọi cảnh sát",button))city.ContactPolice();
                GUI.Label(new Rect(Screen.width-260,Screen.height-30,244,26),GameBindings.Label(GameAction.ToggleCursor)+(Cursor.lockState==CursorLockMode.Locked?": hiện chuột":": ẩn chuột"),body);
                return;
            }
            float width=Mathf.Min(690,Screen.width-32),height=Mathf.Min(610,Screen.height-32);
            GUILayout.BeginArea(new Rect((Screen.width-width)/2,(Screen.height-height)/2,width,height),GUI.skin.box);
            GUILayout.Label(kind==CityDialogueKind.Punk?"PUNK · ĐÒI BẢO KÊ":kind==CityDialogueKind.Police?"CẢNH SÁT MINH":"QUÁN & KHÁCH",title);
            if(kind==CityDialogueKind.Punk)
            {
                GUILayout.Label("Muốn yên ổn làm ăn thì trả phí mỗi ngày. Hãy nói chuyện với Punk qua khung chat.",body);
                GUILayout.Space(12);
                if(Choice("Đồng ý trả $"+city.data.demand+"/ngày")){if(city.AcceptProtection())Close();else notice="Không đủ tiền. Chưa ký thỏa thuận và chưa trừ tiền.";}
                if(Choice("Chống lại · Từ chối trả tiền")){city.RefuseProtection();Close();}
                if(city.data.refused&&Choice(city.OfficerNear?"Yêu cầu hắn nhắc lại lời đòi tiền · Cảnh sát đang chứng kiến":"Chờ cảnh sát tới để chứng kiến lời đòi tiền")){if(city.WitnessThreat())Close();else notice="Cần đứng gần Punk; cảnh sát phải có mặt gần đó và không bị tường che.";}
                if(city.data.refused&&Choice("Liên hệ cảnh sát")){Close();city.ContactPolice();}
            }
            else if(kind==CityDialogueKind.Police)
            {
                GUILayout.Label(city.data.arrested?"Đối tượng đã bị bắt quả tang. Vụ việc đã được xử lý.":"Tôi đã nhận trình báo. Khi chứng kiến Punk uy hiếp hoặc phá quán, chúng tôi sẽ xử lý.",body);
                if(!city.data.refused&&Choice("Trình báo vụ bảo kê"))city.ReportExtortion();
            }
            else
            {
                GUILayout.Label("Hài lòng: "+Mathf.RoundToInt(city.reputation.satisfaction*100)+"% · Vệ sinh: "+Mathf.RoundToInt(city.reputation.Cleanliness*100)+"%",body);
                GUILayout.Label("Lượng khách: "+city.reputation.ArrivalMultiplier.ToString("F2")+" lần. Ra món nhanh và giữ quán sạch giúp khách tới đông hơn.",body);
                GUILayout.Label("Đánh giá: "+city.reputation.reviews+" · Tốt: "+city.reputation.happy+" · Chưa tốt: "+city.reputation.unhappy,body);
                GUILayout.Space(12);GUILayout.Label(city.Status,body);
                if(!city.data.arrested)GUILayout.Label("Punk tới vào ngày chơi 2, 4, 6 mỗi tuần. Lượt tới: ngày "+city.NextVisitDay()+" khi quán mở từ "+city.visitHour.ToString("00")+":00.",body);
                if(city.data.protection)GUILayout.Label("Đã trả bảo kê hôm nay: "+(city.data.lastPaidDay==city.day.day?"Có":"Chưa đủ tiền"),body);
                if(!city.data.arrested&&!city.data.refused&&(city.data.protection||city.data.lastVisitDay>0)&&Choice("Ngừng trả bảo kê · Trình báo vụ đòi tiền"))city.ReportExtortion();
                if(city.data.refused&&!city.data.arrested&&Choice("Gọi cảnh sát tới quán")){Close();city.ContactPolice();}
            }
            if(!string.IsNullOrEmpty(notice))GUILayout.Label(notice,body);
            GUILayout.FlexibleSpace();if(Choice("Đóng · Esc"))Close();GUILayout.EndArea();
        }
        void OnDisable(){Close();if(Current==this)Current=null;}
    }
}
