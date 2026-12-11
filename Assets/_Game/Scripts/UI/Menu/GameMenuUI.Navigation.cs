using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;

namespace FastFoodPrototype
{
    [DefaultExecutionOrder(-1100)]
    public sealed partial class GameMenuUI
    {
        public static GameMenuUI Current { get; private set; }
        public static bool IsOpen => Current && Current.panel && Current.panel.gameObject.activeSelf;
        public static bool skipMainMenu;
        static bool skipOnce, shownThisSession;
        static bool introOnNextLoad;
        ShopDay day;
        GameOutcome rules;
        FPSController player;
        float previousScale;
        bool previousControl, previousVisible;
        CursorLockMode previousLock;
        enum Page { Main, Pause, NewGame, Leave, End, Intro, Stages, StageDetail }
        Page stagesReturn;
        Page page, returnPage;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetSession()
        {
            Current = null;
            skipOnce = shownThisSession = false;
            introOnNextLoad=false;
#if UNITY_EDITOR
            skipMainMenu = UnityEditor.SessionState.GetBool("FastFood.SkipMenuOnce", false);
            UnityEditor.SessionState.EraseBool("FastFood.SkipMenuOnce");
#else
            skipMainMenu = false;
#endif
        }

        void Awake()
        {
            Current = this;
            day = GetComponent<ShopDay>();
            rules = GetComponent<GameOutcome>();
            player = day.burger.carry.GetComponent<FPSController>();
            BuildUI(day.hud);
            launcher = Choice(overlay, "MENU [Esc]", Pause);
            var rect = launcher.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0, 1);
            rect.anchoredPosition = new Vector2(184, -16);
            rect.sizeDelta = new Vector2(135, 38);
        }

        public void Begin()
        {
            if (day.saves.DaySelectionFailed)
            {
                skipOnce = false;
                shownThisSession = true;
                StageList();
                return;
            }
            if(introOnNextLoad){introOnNextLoad=false;skipOnce=false;StartStoryIntro(false);return;}
            if (skipOnce || skipMainMenu || shownThisSession && rules.Outcome == OutcomeState.None)
            {
                skipOnce = false;
                if (day.day == 1) day.hud.Notify("Ngày 1 bắt đầu");
                return;
            }
            shownThisSession = true;
            Main();
        }

        void Update()
        {
            if(page==Page.Intro)return;
            if (ControlsMenu.IsOpen || Keyboard.current == null || !Keyboard.current.escapeKey.wasPressedThisFrame) return;
            // Cooking owns Esc while a step is in progress: cancel the step before opening a pause menu.
            if(!IsOpen&&player.GetComponent<CookingPlayerAction>()?.IsWorking==true)return;
            if (IsOpen)
            {
                if (page == Page.Pause) Resume();
                else if (page == Page.Leave) PausePage();
                else if (page == Page.NewGame) Previous();
                else if (page == Page.StageDetail) StageList();
                else if (page == Page.Stages) BackFromStages();
            }
            else if (Cursor.lockState == CursorLockMode.Locked) Pause();
        }

        void LateUpdate()
        {
            if (!IsOpen) return;
            player.CanControl = false;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        void Pause()
        {
            if (IsOpen || ControlsMenu.BlocksGameplay || StaffTaskUI.IsModal || BuildMenuUI.IsOpenNow ||
                day.computer.IsVisible || day.placement.IsPlacing || CityMapUI.Current && CityMapUI.Current.IsOpen) return;
            PausePage();
        }

        void Show(Page next)
        {
            if (!IsOpen)
            {
                if (day.placement.IsPlacing) day.placement.Cancel();
                foreach (var voice in FindObjectsByType<VietnameseVoice>(FindObjectsSortMode.None))
                    if (voice.IsRecording) voice.FinishRecording();
                previousScale = Time.timeScale;
                previousLock = Cursor.lockState;
                previousControl = player.CanControl;
                previousVisible = Cursor.visible;
                Time.timeScale = 0;
                player.CanControl = false;
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
                panel.gameObject.SetActive(true);
                launcher.gameObject.SetActive(false);
            }
            ClearPage();
            page = next;
        }

        void Resume()
        {
            panel.gameObject.SetActive(false);
            launcher.gameObject.SetActive(true);
            Time.timeScale = previousScale;
            player.CanControl = previousControl;
            Cursor.lockState = previousLock;
            Cursor.visible = previousVisible;
            ControlsMenu.BlockClosingInput();
        }

        void Main()
        {
            Show(Page.Main);
            Label(content, "FAST FOOD QUẬN 1", 38, 60);
            Label(content, rules.Summary, 18, 80);
            var resume = Choice(content, "Tiếp tục", () => { Resume(); player.CanControl = true; player.LockCursor(); });
            resume.interactable = CanContinue();
            Label(content, SaveHint(), 16, 28);
            var newGame = Choice(content, "Chơi mới", AskNew);
            if (rules.UsesCampaign) Choice(content, "Chọn màn chơi", OpenStages);
            // The initial menu pauses simulation. Give keyboard/gamepad users a focused
            // action so Submit works immediately instead of appearing to be ignored.
            if (EventSystem.current)
                EventSystem.current.SetSelectedGameObject(resume.interactable ? resume.gameObject : newGame.gameObject);
            Choice(content,"Giới thiệu · Câu chuyện của Hân",()=>StartStoryIntro(true));
            SettingsAndQuit();
        }

        bool CanContinue() => day.saves.LoadedOnStart && !Finished();
        bool Finished() => rules.Outcome != OutcomeState.None;
        string SaveHint() => Finished() ? "Ván trước đã kết thúc" : day.saves.LoadedOnStart ? $"Ngày {day.day} · ${day.shop.Money:N0}" : "Chưa có bản lưu để tiếp tục";

        void OpenStages()
        {
            stagesReturn = page;
            StageList();
        }

        void StageList()
        {
            Show(Page.Stages);
            Label(content, "CHỌN MÀN CHƠI", 34, 58);
            UnityEngine.UI.Button first = null;
            for (int i = 1; i <= CampaignDays.Count; i++)
            {
                int number = i;
                string title = $"Ngày {number} · {CampaignDays.Title(number)} · {GameOutcome.Money(CampaignDays.Target(number))}";
                if (!day.saves.CanSelectDay(number)) title += " · Khóa";
                var button = Choice(content, title, () => StageDetail(number));
                button.GetComponent<RectTransform>().sizeDelta = new Vector2(490, 46);
                if (!first) first = button;
            }
            Choice(content, "Quay lại", BackFromStages);
            if (EventSystem.current && first) EventSystem.current.SetSelectedGameObject(first.gameObject);
        }

        void StageDetail(int number)
        {
            Show(Page.StageDetail);
            bool saved = day.saves.HasDaySave(number);
            bool available = day.saves.CanSelectDay(number);
            Label(content, $"NGÀY {number} · {CampaignDays.Title(number)}", 30, 58);
            Label(content, CampaignDays.Description(number), 21, 58);
            string target = CampaignDays.Goal(number);
            if (number == CampaignDays.Count) target += $"\nCần thêm điều kiện quỹ còn đủ {GameOutcome.Money(rules.TargetMoney)} sau chi phí để trả nợ.";
            int multiple = CampaignDays.SaleMultiplier(number);
            if (multiple > 1) target += $"\nTiền thực nhận mỗi đơn ×{multiple} trong màn này.";
            Label(content, target, 20, 105);
            var back = Choice(content, "Quay lại danh sách", StageList);
            if (!available)
            {
                Label(content, $"Đạt mốc ngày {number-1} rồi đóng quán và ngủ để mở ngày {number}.", 18, 58);
                if (EventSystem.current) EventSystem.current.SetSelectedGameObject(back.gameObject);
                return;
            }
            var play = Choice(content, saved ? "Tiếp tục màn này" : "Vào màn", () => PlayStage(number, false));
            if (day.saves.HasDayStart(number)) Choice(content, "Chơi lại từ đầu ngày", () => AskRestartStage(number));
            back.transform.SetAsLastSibling();
            if (EventSystem.current) EventSystem.current.SetSelectedGameObject(play.gameObject);
        }

        void AskRestartStage(int number)
        {
            Show(Page.StageDetail);
            Label(content, $"Bắt đầu lại ngày {number}? Tiến độ giữa ngày sẽ được thay bằng mốc đầu ngày.", 21, 78);
            Choice(content, "Chơi lại ngày này", () => PlayStage(number, true));
            var cancel = Choice(content, "Hủy", () => StageDetail(number));
            if (EventSystem.current) EventSystem.current.SetSelectedGameObject(cancel.gameObject);
        }

        void PlayStage(int number, bool restart)
        {
            if (!day.saves.CanSelectDay(number) || restart && !day.saves.HasDayStart(number)) return;
            SceneSave.SelectDay(number, restart);
            Reload(true);
        }

        void BackFromStages()
        {
            if (stagesReturn == Page.End) EndPage();
            else Main();
        }

        void PausePage()
        {
            Show(Page.Pause);
            Label(content, "TẠM DỪNG", 34, 62);
            Choice(content, "Tiếp tục chơi", Resume);
            TMPro.TMP_Text status = null;
            Choice(content, "Lưu game", () => { bool ok = day.saves.Save("Lưu từ menu"); status.text = ok ? "Đã lưu game" : day.lastSave; });
            Choice(content, "Điều khiển", ControlsMenu.Current.Open);
            Choice(content, "Về menu chính", AskLeave);
            Choice(content, "Thoát game", Quit);
            status = Label(content, "", 17, 44);
        }

        void SettingsAndQuit()
        {
            Choice(content, "Điều khiển", ControlsMenu.Current.Open);
            Choice(content, "Thoát game", Quit);
        }

        void AskLeave()
        {
            Show(Page.Leave);
            var note = Label(content, "Tiến độ từ lần lưu cuối sẽ mất. Lưu trước khi thoát?", 21, 68);
            Choice(content, "Lưu và thoát", () => { if (day.saves.Save("Lưu từ menu")) Reload(false); else note.text = day.lastSave; });
            Choice(content, "Thoát không lưu", () => Reload(false));
            Choice(content, "Hủy", PausePage);
        }

        void AskNew()
        {
            returnPage = page;
            if (!File.Exists(day.saves.SavePath)) { StartNew(); return; }
            Show(Page.NewGame);
            Label(content, "Bắt đầu lại từ đầu? Bản lưu hiện tại sẽ bị xóa.", 21, 68);
            Choice(content, "Đồng ý", StartNew);
            Choice(content, "Hủy", Previous);
        }

        void Previous() { if (returnPage == Page.End) EndPage(); else Main(); }
        public void ShowEnd()
        {
            if (ControlsMenu.IsOpen) ControlsMenu.Current.Close();
            if (IngredientStockUI.IsOpen) IngredientStockUI.Current.Close();
            if (PlayerInventory.IsOpen) PlayerInventory.Current.Close();
            if (CityDialogueUI.IsOpen) CityDialogueUI.Current.Close();
            if (NpcChatUI.IsOpen) FindFirstObjectByType<NpcChatUI>()?.Close();
            if (day.computer.IsVisible) day.computer.Close();
            EndPage();
        }

        void EndPage()
        {
            Show(Page.End);
            bool won = rules.Outcome == OutcomeState.Won;
            Label(content, won ? "CHIẾN THẮNG!" : "THUA CUỘC", 38, 62);
            Label(content, rules.OutcomeReason, 21, 54);
            var city = GetComponent<CityLifeController>();
            string punk = city.data.arrested ? "Đã bắt kẻ bảo kê" : city.data.protection ? "Đang trả phí bảo kê" : "Chưa trả phí bảo kê";
            Label(content, $"Đã chơi {rules.LastEvaluatedDay} ngày · {GameOutcome.Money(day.shop.Money)}\nĐã bán {day.totalSales} đơn · Hài lòng {city.reputation.satisfaction:P0}\n{punk}", 19, 100);
            if (won) Choice(content, "Chơi tiếp (không giới hạn)", ContinueEndless);
            if (rules.UsesCampaign) Choice(content, "Chọn màn chơi", OpenStages);
            Choice(content, "Chơi mới", AskNew);
            if (!won && EligibleBackup()) Choice(content, "Tải lại bản lưu trước", RestoreBackup);
            Choice(content, "Về menu chính", () => Reload(false));
        }

        void ContinueEndless()
        {
            var previous = rules.Capture();
            rules.ContinueEndless();
            if (day.saves.Save("Chơi tiếp không giới hạn")) Resume();
            else { rules.Restore(previous); Label(content, day.lastSave, 16, 48); }
        }

        bool EligibleBackup()
        {
            try
            {
                var data = JsonUtility.FromJson<DaySaveData>(File.ReadAllText(day.saves.SavePath + ".bak"));
                return data != null && data.version == 1 && data.scene == gameObject.scene.path &&
                    data.layout != null && data.stock != null && data.day < day.day && (data.outcome?.state ?? 0) == 0;
            }
            catch (System.Exception) { return false; }
        }

        void RestoreBackup()
        {
            if (!EligibleBackup()) return;
            string path = day.saves.SavePath;
            try
            {
                File.Copy(path + ".bak", path + ".tmp", true);
                File.Replace(path + ".tmp", path, null);
            }
            catch (System.Exception) { Label(content, "Không thể khôi phục bản lưu trước.", 17, 44); return; }
            Reload(true);
        }

        void StartNew()
        {
            var path = day.saves.SavePath;
            try { foreach (var suffix in new[] { ".tmp", ".bak", "" }) File.Delete(path + suffix); }
            catch (DirectoryNotFoundException) { }
            catch (System.Exception) { Label(content, "Không thể xóa bản lưu.", 17, 32); return; }
            introOnNextLoad=true;
            Reload(true);
        }

        void Reload(bool play)
        {
            var scene = gameObject.scene;
            skipOnce = play;
            shownThisSession = play;
            string scenePath = scene.path;
            string overridePath = day.saves.pathOverride;
            if (!string.IsNullOrEmpty(overridePath))
                SceneManager.sceneLoaded += RestoreSavePath;
            void RestoreSavePath(Scene loaded, LoadSceneMode mode)
            {
                SceneManager.sceneLoaded -= RestoreSavePath;
                if (loaded.path == scenePath && ShopDay.Current) ShopDay.Current.saves.pathOverride = overridePath;
            }
            Resume();
            if (Application.CanStreamedLevelBeLoaded(scene.path)) SceneManager.LoadScene(scene.buildIndex);
#if UNITY_EDITOR
            else UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode(scene.path, new LoadSceneParameters(LoadSceneMode.Single));
#else
            else Main();
#endif
        }

        void Quit()
        {
            Application.Quit();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#endif
        }

        void OnDestroy()
        {
            if (Current != this) return;
            if (IsOpen) Time.timeScale = previousScale;
            Current = null;
        }
    }
}
