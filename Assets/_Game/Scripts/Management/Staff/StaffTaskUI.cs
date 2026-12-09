using System;
using System.Collections;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
namespace FastFoodPrototype
{
    [DefaultExecutionOrder(-100)]
    public sealed class StaffTaskUI : MonoBehaviour
    {
        public static StaffTaskUI Current { get; private set; }
        public static bool IsModal => Current && Current.IsVisible || NpcChatUI.IsOpen; // chat với người đi đường cũng khoá game
        public RestaurantTasks tasks;
        public GameObject board, dialog;
        public TMP_Text boardSummary, selectionText, dialogTitle, dialogBody;
        public TMP_Text[] demands, roleBadges, employeeTexts, optionTexts;
        public UnityEngine.UI.Button[] roleButtons, employeeButtons, optionButtons;
        public UnityEngine.UI.Button addButton, closeBoard, pauseButton, clearButton;
        public StaffMember Target { get; private set; }
        public StaffMember selected, talking;
        public bool IsVisible => board && board.activeSelf || dialog && dialog.activeSelf;
        bool oldControl; CursorLockMode oldLock; bool oldCursor;
        Canvas oldHudCanvas; bool oldHudEnabled;
        int dialogPage; float nextRefresh;

        private Coroutine pendingAiReply;
        // AI CHAT: ô nhập chữ tự do
        TMP_InputField chatInput;
        UnityEngine.UI.Button sendButton;
        bool AiEnabled => gameObject.scene.name == "Restaurant_District1";
        bool Typing => chatInput && chatInput.isFocused;
        // AI
        private void StopPendingAiReply()
        {
            if (pendingAiReply == null) return;

            StopCoroutine(pendingAiReply);
            pendingAiReply = null;
        }
        void Awake() { Current = this; EnsureDeliveryRole(); Wire(); EnsureChatInput(); }
        // Bảng dựng sẵn trong scene chỉ có 4 vị trí: nhân bản nút cuối thành "Giao hàng tận nơi" và xếp lại 5 nút cho vừa
        void EnsureDeliveryRole()
        {
            if (roleButtons == null || roleButtons.Length != 4 || demands == null || demands.Length != 4) return;
            var source = roleButtons[3];
            var clone = Instantiate(source.gameObject, source.transform.parent); clone.name = "Role 4";
            var button = clone.GetComponent<UnityEngine.UI.Button>(); button.onClick.RemoveAllListeners();
            var texts = clone.GetComponentsInChildren<TMP_Text>(true);
            var badge = texts.FirstOrDefault(t => t.transform.parent != clone.transform);
            var label = texts.FirstOrDefault(t => t != badge);
            roleButtons = roleButtons.Concat(new[] { button }).ToArray();
            demands = demands.Concat(new[] { label }).ToArray();
            roleBadges = roleBadges.Concat(new[] { badge }).ToArray();
            var first = roleButtons[0].GetComponent<RectTransform>(); var second = roleButtons[1].GetComponent<RectTransform>();
            float top = first.anchoredPosition.y, step = (second.anchoredPosition.y - top) * .8f, height = first.sizeDelta.y * .82f;
            for (int i = 0; i < roleButtons.Length; i++)
            {
                var r = roleButtons[i].GetComponent<RectTransform>();
                r.anchoredPosition = new Vector2(r.anchoredPosition.x, top + step * i); r.sizeDelta = new Vector2(r.sizeDelta.x, height);
                if (demands[i]) { demands[i].fontSize = Mathf.Min(demands[i].fontSize, 17); demands[i].rectTransform.sizeDelta = new Vector2(demands[i].rectTransform.sizeDelta.x, height - 16); }
            }
        }
        void OnDestroy() { if (Current == this) Current = null; }
        void Wire()
        {
            if (roleButtons == null) return;
            for (int i = 0; i < roleButtons.Length; i++) { int n = i; roleButtons[i].onClick.AddListener(() => AssignRole((StaffRole)(n + 1))); }
            for (int i = 0; i < employeeButtons.Length; i++) { int n = i; employeeButtons[i].onClick.AddListener(() => { if (n < tasks.staff.Count) { selected = tasks.staff[n]; Refresh(); } }); }
            for (int i = 0; i < optionButtons.Length; i++) { int n = i; optionButtons[i].onClick.AddListener(() => ChooseOption(n)); }
            addButton.onClick.AddListener(() => { var member = tasks.TryHire(); if (member) selected = member; Refresh(); }); closeBoard.onClick.AddListener(Close);
            EnsureFireButton();
            pauseButton.onClick.AddListener(() => { if (selected) selected.SetPaused(!selected.manuallyPaused); Refresh(); }); clearButton.onClick.AddListener(() => { if (selected) selected.SetRole(StaffRole.None); Refresh(); });
        }
        // Nút sa thải dựng lúc chạy (không sửa scene): thu hẹp 3 nút cũ ở hàng dưới để đủ chỗ. Bấm 2 lần để xác nhận.
        UnityEngine.UI.Button fireButton; TMP_Text addLabel, fireLabel; StaffMember fireConfirm; float fireConfirmUntil;
        void EnsureFireButton()
        {
            if (fireButton || !addButton || !pauseButton || !clearButton) return;
            void Fit(UnityEngine.UI.Button b, float x, float width, string label = null)
            { var r = b.GetComponent<RectTransform>(); r.anchoredPosition = new Vector2(x, r.anchoredPosition.y); r.sizeDelta = new Vector2(width, r.sizeDelta.y); var t = b.GetComponentInChildren<TMP_Text>(true); if (!t) return; t.rectTransform.sizeDelta = new Vector2(width - 28, t.rectTransform.sizeDelta.y); if (label != null) t.text = label; }
            addLabel = addButton.GetComponentInChildren<TMP_Text>(true);
            Fit(addButton, 520, 310); Fit(pauseButton, 840, 230); Fit(clearButton, 1080, 220, "Bỏ phân công");
            float y = addButton.GetComponent<RectTransform>().anchoredPosition.y;
            fireButton = Button("Fire employee", addButton.transform.parent, new Vector2(1310, y), new Vector2(245, 48), "Sa thải", out fireLabel);
            fireButton.GetComponent<UnityEngine.UI.Image>().color = new Color(.42f, .13f, .14f);
            fireButton.onClick.AddListener(() =>
            {
                if (!selected) return;
                if (fireConfirm != selected || Time.unscaledTime > fireConfirmUntil) { fireConfirm = selected; fireConfirmUntil = Time.unscaledTime + 3; Refresh(); return; }
                fireConfirm = null; if (tasks.Fire(selected)) selected = tasks.staff.FirstOrDefault(); Refresh();
            });
        }
        void Update()
        {
            var keys = Keyboard.current; if (keys == null || !tasks.day.ready) return;
            if (NpcChatUI.IsOpen) { Target = null; return; } // đang chat với người đi đường: không mở bảng / nói với nhân viên
            if (IsVisible)
            { if (GameBindings.Pressed(GameAction.Cancel) || (!Typing && GameBindings.Pressed(GameAction.StaffBoard))) { Close(); return; } if (Time.unscaledTime >= nextRefresh) { Refresh(); nextRefresh = Time.unscaledTime + .2f; } return; }
            if (tasks.day.sleeping || tasks.day.computer.IsVisible || tasks.day.placement.IsPlacing) return;
            if (GameBindings.Pressed(GameAction.StaffBoard)) { OpenBoard(); return; }
            RefreshTarget();
            if (Target && GameBindings.Pressed(GameAction.ContextAction)) { var demo = FindFirstObjectByType<DemolitionTool>(); if (!demo || !demo.IsActive) OpenDialogue(Target); }
        }
        public void RefreshTarget()
        {
            Target = null; if (IsVisible || Cursor.lockState != CursorLockMode.Locked || tasks.day.hud.modes.IsBuildMode) return;
            var camera = tasks.day.hud.interaction.fpsCamera; float best = .85f;
            foreach (var member in tasks.staff.Where(s => s && s.gameObject.activeInHierarchy))
            {
                var point = member.transform.position + Vector3.up * 1.25f; var delta = point - camera.transform.position; float distance = delta.magnitude; if (distance > 2.8f) continue;
                float dot = Vector3.Dot(camera.transform.forward, delta.normalized); if (dot < best) continue;
                if (Physics.Raycast(camera.transform.position, delta.normalized, out var hit, distance - .2f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) continue;
                best = dot; Target = member;
            }
        }
        void LateUpdate()
        {if(Target&&!IsVisible&&!tasks.day.computer.IsVisible)tasks.day.hud.promptText.text=GameBindings.Label(GameAction.ContextAction)+" · Nói chuyện với "+Target.displayName+"\n"+GameBindings.Label(GameAction.StaffBoard)+" · Bảng công việc và phân công";}
        void EnterModal()
        {
            var player = tasks.day.burger.carry.GetComponent<FPSController>(); oldControl = player.CanControl; oldLock = Cursor.lockState; oldCursor = Cursor.visible; player.CanControl = false; Cursor.lockState = CursorLockMode.None; Cursor.visible = true;
            oldHudCanvas = tasks.day.hud.GetComponentInParent<Canvas>(); if (oldHudCanvas && oldHudCanvas != GetComponent<Canvas>()) { oldHudEnabled = oldHudCanvas.enabled; oldHudCanvas.enabled = false; }
        }
        public void OpenBoard()
        {
            if (IsVisible || tasks.day.sleeping || tasks.day.computer.IsVisible) return; EnterModal(); board.SetActive(true); dialog.SetActive(false); selected = selected ? selected : tasks.staff.FirstOrDefault(); Refresh();
        }
        public void OpenDialogue(StaffMember member)
        {
            if (IsVisible || !member) return; EnterModal(); talking = member; member.conversationPause = true; member.worker.motor.paused = true;
            if (member.worker.motor.agent.enabled && member.worker.motor.agent.isOnNavMesh) { member.worker.motor.agent.isStopped = true; member.worker.motor.agent.velocity = Vector3.zero; }
            var face = tasks.day.burger.carry.transform.position - member.transform.position; face.y = 0; if (face.sqrMagnitude > .01f) member.transform.rotation = Quaternion.LookRotation(face);
            board.SetActive(false); dialog.SetActive(true); dialogPage = 0;
            dialogBody.paragraphSpacing = 8; // khung này nằm sẵn trong scene -> chỉnh lúc chạy
            var lines = StaffCloudAI.ChatLines(member); lines.Add("Bạn muốn giao việc hay trao đổi chuyện gì?"); // còn thấy lần nói chuyện trước
            dialogBody.text = StaffCloudAI.FitChat(dialogBody, lines); Refresh();
        }
        public void Close()
        {
            //AI 
            StopPendingAiReply();
            if (!IsVisible) return; if (talking) { talking.conversationPause = false; talking.worker.motor.paused = talking.IsPaused; }
            talking = null; board.SetActive(false); dialog.SetActive(false);
            var player = tasks.day.burger.carry.GetComponent<FPSController>(); player.CanControl = oldControl; Cursor.lockState = oldLock; Cursor.visible = oldCursor;
            if (oldHudCanvas) oldHudCanvas.enabled = oldHudEnabled;
        }
        public void AssignRole(StaffRole role)
        { if (selected) { selected.SetRole(role); Refresh(); } }
        public void Refresh()
        {
            if (board.activeSelf)
            {
                boardSummary.text = $"{tasks.staff.Count}/{tasks.maxStaff} nhân viên · {tasks.KitchenWork} phiếu chờ / đang nấu · {tasks.UnrecordedCount} khách chưa nhận order";
                selectionText.text = selected ? "Đang chọn " + selected.displayName + " · Bấm vị trí bên trái để phân công" : "Chọn nhân viên ở danh sách bên phải";
                for (int i = 0; i < Mathf.Min(roleButtons.Length, demands.Length); i++)
                {
                    var demand = tasks.Demand((StaffRole)(i + 1)); demands[i].text = RestaurantTasks.RoleName((StaffRole)(i + 1)) + $"\nViệc {demand.work} · Đã phân {demand.assigned} · Gợi ý {demand.recommended} người\n" + (i == 0 ? "Rảnh thì vào phụ người đang nấu cho nhanh." : i == 1 ? "Nhận khách, in phiếu và đặt lên khay." : i == 2 ? "Lau bàn, quét / lau sàn, lau kính." : i == 3 ? "Nhận hàng vào kho, tiếp ra tủ / kệ bếp." : "Lấy túi ở bàn giao hàng, đi tới tận chỗ khách.");
                    roleBadges[i].transform.parent.gameObject.SetActive(demand.Missing > 0); roleBadges[i].text = "!  +" + demand.Missing;
                }
                for (int i = 0; i < employeeButtons.Length; i++)
                {
                    bool visible = i < tasks.staff.Count; employeeButtons[i].gameObject.SetActive(visible); if (!visible) continue; var s = tasks.staff[i]; employeeTexts[i].text = (selected == s ? "● " : "") + s.displayName + " · " + RestaurantTasks.RoleName(s.role) + "\n" + (s.IsPaused ? "Tạm dừng" : s.worker.IsBusy ? s.worker.Status : s.activity);
                    employeeButtons[i].GetComponent<UnityEngine.UI.Image>().color = selected == s ? new Color(.15f, .34f, .4f) : new Color(.11f, .16f, .2f);
                }
                addButton.interactable = tasks.staff.Count < tasks.maxStaff && tasks.day.shop.Money >= tasks.hireCost;
                if (addLabel) addLabel.text = tasks.staff.Count >= tasks.maxStaff ? "Đã đủ " + tasks.maxStaff + " nhân viên" : $"Tuyển nhân viên (${tasks.hireCost})";
                boardSummary.text += $" · Lương ${tasks.TotalDailyWages}/ngày (${tasks.dailyWagePerStaff}/người)";
                if (fireButton)
                {
                    bool confirming = selected && fireConfirm == selected && Time.unscaledTime <= fireConfirmUntil;
                    fireButton.interactable = selected && tasks.staff.Count > 1;
                    fireLabel.text = confirming ? "Bấm lần nữa để sa thải" : selected ? "Sa thải " + selected.displayName : "Sa thải";
                }
            }
            if (dialog.activeSelf && talking)
            {
                dialogTitle.text = talking.displayName + " · " + RestaurantTasks.RoleName(talking.role);
                string[] labels = dialogPage == 1 ? new[] { "Phụ trách bếp", "Phụ trách order và in phiếu", "Phụ trách dọn dẹp", "Phụ trách kho và tiếp hàng", "Giao hàng tận nơi", "Bỏ phân công hiện tại", "Quay lại" } : dialogPage == 2 ? new[] { "Công việc hiện tại thế nào?", "Nguyên liệu có thiếu không?", "Quy trình phục vụ ra sao?", "Bạn có ổn không?", "Quay lại", "Kết thúc", "" } : new[] { "Giao việc theo vị trí", "Làm một burger", "Nướng một miếng thịt", "Giao burger đã làm xong", "Nói chuyện khác", talking.manuallyPaused ? "Tiếp tục làm việc" : "Tạm dừng làm việc", "Kết thúc" };
                for (int i = 0; i < optionButtons.Length; i++) { optionButtons[i].gameObject.SetActive(!string.IsNullOrEmpty(labels[i])); optionTexts[i].text = labels[i]; }
            }
        }
        public void ChooseOption(int n)
        {
            if (!talking) return;
            if (dialogPage == 1) { if (n < 5) { var actor = talking; Close(); actor.SetRole((StaffRole)(n + 1)); return; } if (n == 5) { talking.SetRole(StaffRole.None); dialogBody.text = "Đã bỏ phân công. Nhân viên chờ việc mới."; } if (n == 6) dialogPage = 0; Refresh(); return; }
            if (dialogPage == 2)
            {
                StopPendingAiReply();

                if (n >= 0 && n < 4)
                {
                    string originalReply = talking.Talk(n);

                    if (gameObject.scene.name == "Restaurant_District1")
                    {
                        AskAi(optionTexts[n].text, originalReply);
                    }
                    else
                    {
                        dialogBody.text = originalReply;
                    }
                }
                else if (n == 4)
                {
                    dialogPage = 0;
                    dialogBody.text = "Bạn muốn giao việc hay trao đổi chuyện gì?";
                }
                else if (n == 5)
                {
                    Close();
                }

                Refresh();
                return;
            }
            // AI
            if (n == 0) { dialogPage = 1; dialogBody.text = "Chọn vị trí để nhân viên tự xử lý các việc phát sinh."; }
            else if (n >= 1 && n <= 3) { var actor = talking; Close(); actor.SetRole(StaffRole.None); actor.worker.Assign(n == 1 ? EmployeeJob.MakeBurger : n == 2 ? EmployeeJob.CookMeat : EmployeeJob.DeliverBurger); return; }
            else if (n == 4) { dialogPage = 2; dialogBody.text = "Chọn một chủ đề trao đổi."; }
            else if (n == 5) { talking.SetPaused(!talking.manuallyPaused); dialogBody.text = talking.manuallyPaused ? "Đã tạm dừng. Hãy nhấn tiếp tục khi sẵn sàng." : "Đã tiếp tục công việc."; }
            else Close(); Refresh();
        }
        // ================= AI CHAT =================
        void EnsureChatInput()
        {
            if (chatInput || !dialog || !AiEnabled) return;
            var box = Panel("Chat input", dialog.transform, new Vector2(120, -700), new Vector2(530, 56), new Color(.08f, .13f, .17f));
            box.gameObject.SetActive(false); // tắt tạm để TMP_InputField khởi tạo đúng khi bật lại
            var area = Rect("Text Area", box, new Vector2(14, -8), new Vector2(502, 40));
            area.gameObject.AddComponent<UnityEngine.UI.RectMask2D>();
            var placeholder = Text("Placeholder", area, Vector2.zero, new Vector2(502, 40), "Nói gì đó với nhân viên rồi Enter…", 20);
            placeholder.color = new Color(1, 1, 1, .4f);
            var text = Text("Text", area, Vector2.zero, new Vector2(502, 40), "", 20);
            text.textWrappingMode = TextWrappingModes.NoWrap;
            chatInput = box.gameObject.AddComponent<TMP_InputField>();
            chatInput.targetGraphic = box.GetComponent<UnityEngine.UI.Image>();
            chatInput.textViewport = area;
            chatInput.textComponent = text;
            chatInput.placeholder = placeholder;
            chatInput.characterLimit = 300;
            chatInput.lineType = TMP_InputField.LineType.SingleLine;
            chatInput.onSubmit.AddListener(SendChat);
            box.gameObject.SetActive(true);
            sendButton = Button("Send chat", dialog.transform, new Vector2(660, -700), new Vector2(70, 56), "Gửi", out _);
            sendButton.onClick.AddListener(() => SendChat(chatInput.text));
        }

        void SendChat(string text)
        {
            text = (text ?? "").Trim();
            if (text.Length == 0 || !talking || pendingAiReply != null) return;
            chatInput.text = "";
            AskAi(text, talking.Talk(0)); // Talk(0) = câu có sẵn, dùng khi AI lỗi
            chatInput.ActivateInputField();
        }

        void AskAi(string message, string fallback)
        {
            if (!talking || pendingAiReply != null) return; // đang chờ AI thì không gửi thêm
            var member = talking;
            var lines = StaffCloudAI.ChatLines(member); // hiện cả các câu đã nói trước đó
            lines.Add(StaffCloudAI.ChatLine("Bạn", message, true));
            lines.Add("<i>" + member.displayName + " đang trả lời…</i>");
            dialogBody.text = StaffCloudAI.FitChat(dialogBody, lines);
            pendingAiReply = StartCoroutine(StaffCloudAI.Ask(member, tasks, message, fallback,
                (reply, action) => OnAiAnswer(member, message, reply, action)));
        }

        void OnAiAnswer(StaffMember member, string message, string reply, StaffCloudAI.StaffAction action)
        {
            pendingAiReply = null;
            if (talking != member) return; // người chơi đã đóng hội thoại
            var lines = StaffCloudAI.ChatLines(member);
            if (lines.Count == 0 || !lines[lines.Count - 1].EndsWith(reply)) // AI lỗi -> câu có sẵn chưa nằm trong lịch sử
            {
                lines.Add(StaffCloudAI.ChatLine("Bạn", message, true));
                lines.Add(StaffCloudAI.ChatLine(member.displayName, reply, false));
            }
            dialogBody.text = StaffCloudAI.FitChat(dialogBody, lines);
            if (StaffAiActions.IsNone(action)) return;
            if (StaffAiActions.ClosesDialog(action)) { StartCoroutine(CloseThenApply(member, action)); return; }
            string error = StaffAiActions.Apply(member, action);
            if (error != null) dialogBody.text += "\n<size=75%><color=#f99>" + error + "</color></size>";
            else if (action.type == "order_stock") dialogBody.text += "\n<size=75%><color=#9f9>(" + tasks.day.delivery.Status + ")</color></size>";
            Refresh();
        }

        IEnumerator CloseThenApply(StaffMember member, StaffCloudAI.StaffAction action)
        {
            dialogBody.text += "\n<size=75%><color=#9f9>(Đang đi làm…)</color></size>";
            yield return new WaitForSecondsRealtime(1.5f); // cho người chơi kịp đọc câu trả lời
            if (talking == member) Close();
            string error = StaffAiActions.Apply(member, action);
            if (error != null) tasks.day.hud.Notify(member.displayName + ": " + error);
        }
        // ================= HẾT AI CHAT =================

        RectTransform Rect(string name, Transform parent, Vector2 pos, Vector2 size)
        { var r = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>(); r.SetParent(parent, false); r.anchorMin = r.anchorMax = r.pivot = new Vector2(0, 1); r.anchoredPosition = pos; r.sizeDelta = size; return r; }
        TMP_Text Text(string name, Transform parent, Vector2 pos, Vector2 size, string value, int fontSize = 20)
        { var t = Rect(name, parent, pos, size).gameObject.AddComponent<TextMeshProUGUI>(); t.font = tasks.font; t.fontSize = fontSize; t.color = Color.white; t.text = value; t.raycastTarget = false; t.textWrappingMode = TextWrappingModes.Normal; return t; }
        RectTransform Panel(string name, Transform parent, Vector2 pos, Vector2 size, Color color)
        { var r = Rect(name, parent, pos, size); var image = r.gameObject.AddComponent<UnityEngine.UI.Image>(); image.color = color; return r; }
        UnityEngine.UI.Button Button(string name, Transform parent, Vector2 pos, Vector2 size, string value, out TMP_Text label)
        { var r = Panel(name, parent, pos, size, new Color(.12f, .25f, .3f)); var button = r.gameObject.AddComponent<UnityEngine.UI.Button>(); label = Text("Label", r, new Vector2(14, -9), size - new Vector2(28, 12), value, 19); return button; }
        public void CreateElements()
        {
            var canvas = gameObject.AddComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 60; var scaler = gameObject.AddComponent<UnityEngine.UI.CanvasScaler>(); scaler.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize; scaler.referenceResolution = new Vector2(1600, 900); scaler.matchWidthOrHeight = .5f; gameObject.AddComponent<UnityEngine.UI.GraphicRaycaster>();
            var br = Panel("Restaurant task board", transform, new Vector2(0, 0), new Vector2(1600, 900), new Color(.025f, .045f, .065f, 1)); br.anchorMin = new Vector2(0, 0); br.anchorMax = new Vector2(1, 1); br.offsetMin = br.offsetMax = Vector2.zero; board = br.gameObject;
            Text("Title", br, new Vector2(40, -25), new Vector2(1300, 45), "PHÂN CÔNG CÔNG VIỆC CỦA QUÁN", 30);
            boardSummary = Text("Summary", br, new Vector2(40, -79), new Vector2(1450, 38), "");
            Text("Role hint", br, new Vector2(40, -119), new Vector2(440, 48), "Dấu đỏ = số người có thể bổ sung.\nĐây là gợi ý, không bắt buộc đủ người.", 17);
            selectionText = Text("Selected employee", br, new Vector2(520, -125), new Vector2(1030, 40), "", 19);
            demands = new TMP_Text[4]; roleBadges = new TMP_Text[4]; roleButtons = new UnityEngine.UI.Button[4];
            for (int i = 0; i < 4; i++)
            {
                roleButtons[i] = Button("Role " + i, br, new Vector2(40, -180 - i * 145), new Vector2(450, 130), "", out demands[i]); demands[i].fontSize = 18; demands[i].rectTransform.sizeDelta = new Vector2(420, 110);
                var badge = Panel("Uncovered work", roleButtons[i].transform, new Vector2(349, -8), new Vector2(90, 29), new Color(.72f, .14f, .16f)); roleBadges[i] = Text("Count", badge, new Vector2(8, -2), new Vector2(80, 26), "", 18);
            }
            employeeTexts = new TMP_Text[8]; employeeButtons = new UnityEngine.UI.Button[8];
            for (int i = 0; i < 8; i++) employeeButtons[i] = Button("Employee " + i, br, new Vector2(520, -180 - i * 67), new Vector2(1035, 59), "", out employeeTexts[i]);
            addButton = Button("Add prototype employee", br, new Vector2(520, -735), new Vector2(315, 48), "Thêm nhân viên thử", out _);
            pauseButton = Button("Pause resume", br, new Vector2(850, -735), new Vector2(295, 48), "Dừng / tiếp tục", out _);
            clearButton = Button("Clear assignment", br, new Vector2(1160, -735), new Vector2(395, 48), "Bỏ phân công người đang chọn", out _);
            Text("Footer hint", br, new Vector2(40, -810), new Vector2(1400, 50), "Chọn nhân viên bên phải rồi bấm vị trí bên trái. Shift + V hoặc Esc để đóng.\nMỗi nhân viên nhận một vị trí; có thể xử lý nhiều việc lần lượt.", 18);
            closeBoard = Button("Close board", br, new Vector2(1450, -25), new Vector2(105, 45), "Đóng", out _);
            var dr = Panel("Employee conversation", transform, Vector2.zero, new Vector2(1600, 900), new Color(.025f, .045f, .065f, 1)); dr.anchorMin = new Vector2(0, 0); dr.anchorMax = new Vector2(1, 1); dr.offsetMin = dr.offsetMax = Vector2.zero; dialog = dr.gameObject;
            dialogTitle = Text("Talk title", dr, new Vector2(120, -80), new Vector2(1300, 70), "", 34);
            dialogBody = Text("Conversation response", dr, new Vector2(120, -180), new Vector2(530, 500), "", 24);
            optionTexts = new TMP_Text[7]; optionButtons = new UnityEngine.UI.Button[7]; for (int i = 0; i < 7; i++) optionButtons[i] = Button("Conversation option " + i, dr, new Vector2(740, -175 - i * 76), new Vector2(730, 60), "", out optionTexts[i]);
            Text("Talk hint", dr, new Vector2(120, -810), new Vector2(1300, 40), "Hội thoại theo lựa chọn · Esc để kết thúc · Shift + V mở bảng khi đã đóng hội thoại", 18);
            board.SetActive(false); dialog.SetActive(false);
        }
    }
}