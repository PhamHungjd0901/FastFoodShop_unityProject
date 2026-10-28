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
            voiceText.text="V nói · Shift + V phân công · F nói chuyện\n"+voice.Status+"\n"+(string.IsNullOrEmpty(voice.LastText)?"‘Lan, nướng thịt’ / ‘làm bánh’ / ‘giao burger’": "Bạn nói: "+voice.LastText)+"\n"+(day.employee?day.employee.Status:"")+"\n"+(day.police?day.police.Status:"");
            if(volumeFill)
            {
                var audio=voice.CurrentAudio;
                volumeFill.fillAmount=Mathf.Clamp01(audio.rms/(voice.highThreshold*1.8f));
                volumeFill.color=audio.level==VoiceLevel.High?new Color(1,.3f,.22f):audio.level==VoiceLevel.Medium?new Color(1,.8f,.2f):new Color(.3f,.85f,.6f);
                highHoldFill.fillAmount=Mathf.Clamp01(audio.longestHigh/voice.requiredHighSeconds);
                volumeText.text=$"MIC: {VietnameseVoice.LevelName(audio.level)}  ·  Cao {audio.longestHigh:0.0}/{voice.requiredHighSeconds:0.0}s\nCứu với: cần CAO đủ lâu · PgUp/PgDn độ nhạy {voice.inputGain:0.00}x";
            }
            computerReport.text=day.lastReport+"\n"+day.lastSave;
            sleepPanel.SetActive(day.sleeping);sleepText.text="ĐANG NGỦ\nNghỉ tới 06:00 · Kết ngày và lưu game";
            if(demolition.IsActive){day.hud.promptText.text=demolition.Hint;day.hud.progressFill.fillAmount=demolition.Progress;}
            if(StaffTaskUI.Current&&StaffTaskUI.Current.Target&&!StaffTaskUI.IsModal)day.hud.promptText.text="[F] Nói chuyện với "+StaffTaskUI.Current.Target.displayName+"\nShift + V · Bảng phân công nhân viên";
        }
    }
}
