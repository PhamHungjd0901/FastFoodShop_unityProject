#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;

namespace FastFoodPrototype
{
    // Deliberately absent from ordinary player builds, including its runtime attachment.
    [DefaultExecutionOrder(-900)]
    public sealed class PunkDayTwoPreview : MonoBehaviour
    {
        CityLifeController city;
        GUIStyle buttonStyle,labelStyle;
        public bool PreviewActive {get;private set;}
        public string OriginalSavePath {get;private set;}
        public string PreviewSavePath {get;private set;}
        public string ButtonLabel=>PreviewActive?"TEST: Lại ngày 2":"TEST: Tới ngày 2";
        public Rect ButtonRect=>new Rect(Screen.width-188,158,172,38);
        public bool CanShowButton=>city&&city.Ready&&city.punk&&city.day&&city.day.ready&&!city.day.sleeping&&
            !ControlsMenu.BlocksGameplay&&!StaffTaskUI.IsModal&&!BuildMenuUI.IsOpenNow&&!BicycleRide.Active&&
            (!city.day.computer||!city.day.computer.IsVisible)&&(!city.day.placement||!city.day.placement.IsPlacing)&&Time.timeScale>0;
        void Awake(){city=GetComponent<CityLifeController>();}
        void Update()
        {
            if(!CanShowButton||Mouse.current==null||Cursor.lockState==CursorLockMode.Locked)return;
            var pointer=Mouse.current.position.ReadValue();pointer.y=Screen.height-pointer.y;
            // FPSController normally uses this click to relock the cursor before GUI.Button sees MouseUp.
            // Let IMGUI own the click while hovering the debug button.
            if(ButtonRect.Contains(pointer))GameBindings.Consume(GameAction.Primary);
        }
        public bool TryPreviewDayTwo()
        {
            if(!CanShowButton)return false;
            var day=city.day;var carry=day.burger.carry;var action=carry.GetComponent<CookingPlayerAction>();
            if(!carry.HandsFree||action&&action.IsWorking)
            {city.Tell("Đặt đồ đang cầm và dừng thao tác trước khi thử Punk ngày 2.");return false;}
            if(!day.customers.EnsureNavigation())
            {city.Tell("Chưa có lối vào quán để thử Punk. Kiểm tra đường đi trước.");return false;}
            if(!PreviewActive)
            {
                OriginalSavePath=day.saves.SavePath;
                PreviewSavePath=Path.Combine(Application.temporaryCachePath,"PunkDay2Preview",Guid.NewGuid().ToString("N"),"slot1.json");
                PreviewActive=true;
            }
            // Redirect before changing any game state; all subsequent manual/auto saves stay in this test session.
            day.saves.pathOverride=PreviewSavePath;
            day.shop.SetOpen(false);
            if(day.tasks)day.tasks.EndDay();else if(day.employee)day.employee.EndShift();
            day.customers.ClearForLoad();
            if(day.police)day.police.ResetResponse();
            var reputation=city.reputation.Capture();
            city.Restore(new CityLifeSave{punk=new ProtectionCaseSave(),reputation=reputation});
            day.day=2;day.minutes=600;
            var rules = day.GetComponent<GameOutcome>();
            if (rules)
            {
                var previewOutcome = rules.Capture();
                previewOutcome.nightsCleared = 1;
                previewOutcome.lastEvaluatedDay = 1;
                rules.Restore(previewOutcome);
            }
            city.BeginDay(2);day.shop.SetOpen(true);
            day.saves.Save("Bản thử Punk ngày 2 · Lưu riêng");
            city.Tell("Đang thử Punk: ngày 2, 10:00, quán mở · Lưu riêng. Tới gần Punk và nhấn E để nói chuyện.");
            city.StartVisit();
            return true;
        }
        void OnGUI()
        {
            if(!CanShowButton)return;
            if(buttonStyle==null)
            {
                buttonStyle=new GUIStyle(GUI.skin.button){fontSize=15,wordWrap=true};
                labelStyle=new GUIStyle(GUI.skin.label){fontSize=12,alignment=TextAnchor.MiddleCenter};
                labelStyle.normal.textColor=new Color(1,.8f,.4f);
            }
            if(GUI.Button(ButtonRect,new GUIContent(ButtonLabel,"Thử Punk vào phá quán ở ngày 2. Dừng Play hoặc mở lại game để quay về lượt chơi chính."),buttonStyle))TryPreviewDayTwo();
            if(PreviewActive)GUI.Label(new Rect(Screen.width-188,198,172,22),"TEST · SAVE RIÊNG",labelStyle);
        }
    }
}
#endif
