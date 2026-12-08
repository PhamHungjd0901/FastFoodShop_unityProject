using UnityEngine;
using UnityEngine.InputSystem;
namespace FastFoodPrototype
{
    public enum CityDialogueKind {Business,Punk,Police}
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
            if(open||ControlsMenu.IsOpen||PlayerInventory.IsOpen||IngredientStockUI.IsOpen||StaffTaskUI.IsModal)return;
            player=city.day.burger.carry.GetComponent<FPSController>();if(!player||!player.enabled)return;
            kind=value;notice=null;oldControl=player.CanControl;oldCursor=Cursor.visible;oldLock=Cursor.lockState;oldScale=Time.timeScale;
            open=true;player.CanControl=false;player.UnlockCursor();Time.timeScale=0;
        }
        public void Close(){if(!open)return;open=false;Time.timeScale=oldScale;if(player)player.CanControl=oldControl;Cursor.visible=oldCursor;Cursor.lockState=oldLock;}
        void Update(){if(open&&Keyboard.current!=null&&Keyboard.current.escapeKey.wasPressedThisFrame)Close();}
        bool Choice(string text)=>GUILayout.Button(text,button,GUILayout.Height(42));
        void OnGUI()
        {
            if(!city||!city.Ready)return;
            if(body==null){body=new GUIStyle(GUI.skin.label){fontSize=17,wordWrap=true};title=new GUIStyle(body){fontSize=23,fontStyle=FontStyle.Bold};button=new GUIStyle(GUI.skin.button){fontSize=16,wordWrap=true};}
            if(!open)
            {
                if(ControlsMenu.BlocksGameplay||StaffTaskUI.IsModal||BicycleRide.Active)return;
                if(GUI.Button(new Rect(Screen.width-188,78,172,32),"Quán & khách",button))Open(CityDialogueKind.Business);
                if(city.data.refused&&!city.data.arrested&&GUI.Button(new Rect(Screen.width-188,116,172,32),"Gọi cảnh sát",button))city.ContactPolice();
                return;
            }
            float width=Mathf.Min(690,Screen.width-32),height=Mathf.Min(610,Screen.height-32);
            GUILayout.BeginArea(new Rect((Screen.width-width)/2,(Screen.height-height)/2,width,height),GUI.skin.box);
            GUILayout.Label(kind==CityDialogueKind.Punk?"PUNK · ĐÒI BẢO KÊ":kind==CityDialogueKind.Police?"CẢNH SÁT MINH":"QUÁN & KHÁCH",title);
            if(kind==CityDialogueKind.Punk)
            {
                GUILayout.Label("Muốn yên ổn làm ăn thì đưa $200 mỗi ngày. Không trả thì tao sẽ tiếp tục phá quán!",body);
                GUILayout.Space(12);
                if(Choice("Đồng ý trả $200/ngày (trả $200 hôm nay)")){if(city.AcceptProtection())Close();else notice="Không đủ $200. Chưa ký thỏa thuận và chưa trừ tiền.";}
                if(Choice("Chống lại · Từ chối trả tiền")){city.RefuseProtection();Close();}
                if(city.data.planned&&Choice(city.OfficerNear?"Yêu cầu hắn nhắc lại lời đòi tiền · Cảnh sát đang chứng kiến":"Chờ cảnh sát tới rồi yêu cầu hắn nhắc lại lời đòi tiền")){if(city.WitnessThreat())Close();else notice="Cần đứng gần Punk; cảnh sát phải có mặt gần đó và không bị tường che.";}
                if(city.data.refused&&Choice("Liên hệ cảnh sát")){Close();city.ContactPolice();}
            }
            else if(kind==CityDialogueKind.Police)
            {
                GUILayout.Label(city.data.arrested?"Đối tượng đã bị bắt quả tang. Vụ việc đã được xử lý.":city.data.planned?"Khi hắn quay lại đòi tiền, hãy gọi tôi tới. Đợi tôi có mặt rồi để hắn nhắc lại lời uy hiếp; khi đó chúng tôi mới bắt quả tang.":"Tôi cần nghe trình báo và thống nhất kế hoạch trước. Chỉ gọi cảnh sát tới sẽ chưa đủ để bắt hắn về vụ đòi bảo kê.",body);
                if(!city.data.refused&&Choice("Tôi muốn ngừng trả bảo kê và trình báo"))city.RefuseProtection();
                if(city.data.refused&&!city.data.planned&&Choice("Thống nhất kế hoạch bắt quả tang lời đòi tiền và uy hiếp")){if(city.PlanSting())Close();else notice="Tới gần cảnh sát để thống nhất kế hoạch.";}
            }
            else
            {
                GUILayout.Label("Hài lòng: "+Mathf.RoundToInt(city.reputation.satisfaction*100)+"% · Vệ sinh: "+Mathf.RoundToInt(city.reputation.Cleanliness*100)+"%",body);
                GUILayout.Label("Lượng khách: "+city.reputation.ArrivalMultiplier.ToString("F2")+" lần. Ra món nhanh và giữ quán sạch giúp khách tới đông hơn.",body);
                GUILayout.Label("Đánh giá: "+city.reputation.reviews+" · Tốt: "+city.reputation.happy+" · Chưa tốt: "+city.reputation.unhappy,body);
                GUILayout.Space(12);GUILayout.Label(city.Status,body);
                if(!city.data.arrested)GUILayout.Label("Punk tới vào ngày chơi 2, 4, 6 mỗi tuần. Lượt tới: ngày "+city.NextVisitDay()+" khi quán mở từ "+city.visitHour.ToString("00")+":00.",body);
                if(city.data.protection)GUILayout.Label("Đã trả bảo kê hôm nay: "+(city.data.lastPaidDay==city.day.day?"Có":"Chưa đủ tiền"),body);
                if(!city.data.arrested&&!city.data.refused&&(city.data.protection||city.data.lastVisitDay>0)&&Choice("Ngừng trả bảo kê · Trình báo vụ đòi tiền"))city.RefuseProtection();
                if(city.data.refused&&!city.data.arrested&&Choice("Gọi cảnh sát để trình báo / thực hiện kế hoạch")){Close();city.ContactPolice();}
            }
            if(!string.IsNullOrEmpty(notice))GUILayout.Label(notice,body);
            GUILayout.FlexibleSpace();if(Choice("Đóng · Esc"))Close();GUILayout.EndArea();
        }
        void OnDisable(){Close();if(Current==this)Current=null;}
    }
}
