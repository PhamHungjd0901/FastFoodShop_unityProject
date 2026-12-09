using UnityEngine;

namespace FastFoodPrototype
{
    public sealed partial class GameMenuUI
    {
        public void StartStoryIntro(bool preview)
        {
            Show(Page.Intro);
            content.gameObject.SetActive(false);
            var background=panel.GetComponent<UnityEngine.UI.Image>();
            var color=background.color;background.color=Color.clear;
            var intro=gameObject.AddComponent<HanStoryIntro>();
            intro.Play(day,font,()=>
            {
                if(!this)return;
                background.color=color;content.gameObject.SetActive(true);
                if(preview)Main();
                else
                {
                    Resume();player.CanControl=true;player.LockCursor();
                    day.hud.Notify($"NGÀY {day.day} · Hân bắt đầu\nMục tiêu lãi ${rules.DailyTarget:N0} · Nợ ${rules.RemainingDebt:N0}");
                }
            });
        }
    }
}
