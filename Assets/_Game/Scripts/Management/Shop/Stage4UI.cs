using TMPro;
using UnityEngine;
namespace FastFoodPrototype
{
    [DefaultExecutionOrder(200)]
    public sealed class Stage4UI : MonoBehaviour
    {
        public ShopDay day; public VietnameseVoice voice; public DemolitionTool demolition;
        public TMP_Text dayText,inventoryText,voiceText,computerReport,sleepText;
        public GameObject sleepPanel;
        public UnityEngine.UI.Image volumeFill,highHoldFill;
        public TMP_Text volumeText;
        void LateUpdate()
        {
            if(!day.ready)return;
            dayText.text=day.Clock+$"\nBán {day.sales} · Thu ${day.revenue:N0} · Lãi/lỗ ${day.Profit:N1}\nTAB tổng quan · O đóng/mở";
            dayText.transform.parent.gameObject.SetActive(!day.computer.IsVisible&&!StaffTaskUI.IsModal);
            inventoryText.transform.parent.gameObject.SetActive(!day.computer.IsVisible&&!StaffTaskUI.IsModal);
            voiceText.transform.parent.gameObject.SetActive(!day.computer.IsVisible&&!StaffTaskUI.IsModal);
            inventoryText.text=day.inventory.Summary+"\n"+day.customers.OrderSummary;
            voiceText.text=GameBindings.FormatHint("V nói · Tab phân công · Y nói chuyện\n")+voice.Status+"\n"+(string.IsNullOrEmpty(voice.LastText)?"‘Lan, nướng thịt’ / ‘làm bánh’ / ‘giao burger’": "Bạn nói: "+voice.LastText)+"\n"+(day.employee?day.employee.Status:"")+"\n"+(day.police?day.police.Status:"");
            computerReport.text=day.lastReport+"\n"+day.lastSave;
            sleepPanel.SetActive(day.sleeping);sleepText.text="ĐANG NGỦ\nNghỉ tới 06:00 · Kết ngày và lưu game";
            if(demolition.IsActive){day.hud.promptText.text=demolition.Hint;day.hud.progressFill.fillAmount=demolition.Progress;}
            if(StaffTaskUI.Current&&StaffTaskUI.Current.Target&&!StaffTaskUI.IsModal)day.hud.promptText.text=GameBindings.Label(GameAction.ContextAction)+" · Nói chuyện với "+StaffTaskUI.Current.Target.displayName+"\n"+GameBindings.Label(GameAction.StaffBoard)+" · Bảng phân công nhân viên";
            day.hud.promptText.text=GameBindings.FormatHint(day.hud.promptText.text);
            if(day.hud.isActiveAndEnabled)day.hud.modeText.text=GameBindings.FormatHint(day.hud.modeText.text)+"\nEnter · Phím điều khiển";
            if(day.hud.heldText)day.hud.heldText.text=GameBindings.FormatHint(day.hud.heldText.text);
            dayText.text=GameBindings.FormatHint(dayText.text);
        }
    }
}
