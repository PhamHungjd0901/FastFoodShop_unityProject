using System;
using System.Collections;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace FastFoodPrototype
{
    // Nói chuyện với người đi đường / khách (phím hành động ngữ cảnh khi đứng gần) + phát hiện va chạm.
    // Tự gắn vào người chơi khi mở scene Restaurant_District1 -> không cần sửa scene hay builder.
    public sealed class NpcChatUI : MonoBehaviour
    {
        public static NpcChatUI Current { get; private set; }
        public static bool IsOpen { get; private set; }
        public NpcTalkable Target { get; private set; }

        const string SceneName = "Restaurant_District1";
        const string BaseUrl = "https://fastfoodshop-unityproject.onrender.com";
#if UNITY_EDITOR
        public static string TestBaseUrl;
#endif
        static string Endpoint
        {
            get
            {
                string root = BaseUrl;
#if UNITY_EDITOR
                if(!string.IsNullOrEmpty(TestBaseUrl))root=TestBaseUrl;
#endif
                return root + (StaffCloudAI.UseTestEndpoint ? "/npc/test" : "/npc");
            }
        }
        const int MaxHistory = 6;

        FPSController player;
        NpcTalkable talking;
        Coroutine pending;
        GameObject panel;
        TMP_Text title, body, guidance;
        TMP_InputField input;
        GameObject inviteButton;
        const string Pedestrian = "Người đi đường";
        const int MaxInviteTries = 3;
        static readonly string[] QuickInvites =
        {
            "Mời anh chị ghé quán burger của tui ăn thử nha, bánh mới nướng nóng hổi!",
            "Trưa rồi, ghé quán tui làm phần burger khoai chiên cho chắc bụng nha!",
            "Quán burger ngay đây nè, hôm nay có nước uống mát lạnh, vào ngồi nghỉ chân chút nha!",
        };
        bool oldControl, oldCursor;
        CursorLockMode oldLock;
        float nextStaffScan, nextStaffBump;
        DemolitionTool demolition;

        // ================= 1) TỰ GẮN VÀO NGƯỜI CHƠI =================
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
            Install();
        }
        static void OnSceneLoaded(Scene scene, LoadSceneMode mode) => Install();
        static void Install()
        {
            if (SceneManager.GetActiveScene().name != SceneName) return;
            var fps = FindFirstObjectByType<FPSController>();
            if (fps && !fps.GetComponent<NpcChatUI>()) fps.gameObject.AddComponent<NpcChatUI>();
        }

        void Awake()
        {
            Current = this;
            player = GetComponent<FPSController>();
            NpcTalkable.Player = transform;
            demolition = FindFirstObjectByType<DemolitionTool>();
            BuildUI();
        }
        void OnDestroy() { if (Current == this) { Current = null; IsOpen = false; } }

        // ================= 2) MỖI FRAME: dò người gần nhất và nhận phím hành động ngữ cảnh =================
        void Update()
        {
            if (Time.time >= nextStaffScan) { nextStaffScan = Time.time + 1; GiveStaffBodies(); }

            if (IsOpen)
            {
                if (!talking || !talking.gameObject.activeInHierarchy) { Close(); return; } // khách đã rời quán / bị xoá
                if (GameBindings.Pressed(GameAction.Cancel)) Close();
                return;
            }

            Target = FindTarget();
            if (Target && GameBindings.Pressed(GameAction.ContextAction)) Open(Target);
        }

        bool Blocked()
        {
            var day = ShopDay.Current;
            return ControlsMenu.BlocksGameplay || StaffTaskUI.IsModal || BuildMenuUI.IsOpenNow
                || Cursor.lockState != CursorLockMode.Locked || !player || !player.CanControl
                || StaffTaskUI.Current && StaffTaskUI.Current.Target            // đang nhìn nhân viên -> F là nói với nhân viên
                || demolition && demolition.IsActive                             // chế độ tháo dỡ cũng dùng F
                || BicycleRide.Active && (BicycleRide.Active.IsRiding || BicycleRide.Active.IsNear)
                || day && (day.sleeping || day.computer && day.computer.IsVisible || day.placement && day.placement.IsPlacing);
        }

        NpcTalkable FindTarget()
        {
            if (Blocked()) return null;
            var cam = Camera.main; if (!cam) return null;
            NpcTalkable best = null; float bestDot = .75f; // phải nhìn gần đúng hướng
            foreach (var npc in NpcTalkable.All)
            {
                if (!npc.canChat) continue;
                var flat = npc.transform.position - transform.position; flat.y = 0;
                if (flat.sqrMagnitude > 2.6f * 2.6f) continue; // xa hơn 2,6 m thì thôi
                var toNpc = (npc.transform.position + Vector3.up * 1.4f - cam.transform.position).normalized;
                float dot = Vector3.Dot(cam.transform.forward, toNpc);
                if (dot > bestDot) { bestDot = dot; best = npc; }
            }
            return best;
        }

        // ================= 3) VA CHẠM: Unity gọi hàm này khi CharacterController đụng collider =================
        void OnControllerColliderHit(ControllerColliderHit hit)
        {
            if (hit.collider.gameObject.layer != 2) return; // thân va chạm của nhân vật nằm ở layer 2
            var npc = hit.collider.GetComponentInParent<NpcTalkable>();
            if (npc) { npc.Bumped(); return; }
            var staff = hit.collider.GetComponentInParent<StaffMember>();
            if (staff && Time.time >= nextStaffBump && ShopDay.Current && ShopDay.Current.hud)
            {
                nextStaffBump = Time.time + 5;
                ShopDay.Current.hud.Notify(staff.displayName + ": Ối, sếp đi từ từ thôi kẻo đổ đồ!");
            }
        }

        // Nhân viên có thể được thêm giữa chừng (nút "Thêm nhân viên thử") -> quét lại mỗi giây
        void GiveStaffBodies()
        {
            var tasks = RestaurantTasks.Current; if (!tasks) return;
            foreach (var staff in tasks.staff) if (staff) NpcTalkable.AddBody(staff.gameObject, .25f);
        }

        // ================= 4) MỞ / ĐÓNG HỘI THOẠI =================
        static readonly string[] PedestrianHello = { "Ủa, chào bạn! Có chuyện gì hông?", "Dạ, bạn kêu tui hả?", "Chào chủ quán burger! Hôm nay đông khách hông?" };
        static readonly string[] CustomerHello = { "Dạ chào chủ quán!", "Ủa anh/chị là chủ quán hả? Chào nha!", "Chủ quán ơi, món của tui sắp xong chưa?" };
        static readonly string[] FallbackLines = { "Ờ… tui chưa nghĩ ra nói gì, để lát nha.", "Hả? Ồn quá tui nghe không rõ.", "Ừa, vậy hả. Hay ghê!" };

        public void Open(NpcTalkable npc)
        {
            if (IsOpen || !npc) return;
            talking = npc; npc.InConversation = true; IsOpen = true;
            oldControl = player.CanControl; oldLock = Cursor.lockState; oldCursor = Cursor.visible;
            player.CanControl = false; Cursor.lockState = CursorLockMode.None; Cursor.visible = true;

            var hello = npc.kind == "Khách trong quán" ? CustomerHello : PedestrianHello;
            string line = hello[UnityEngine.Random.Range(0, hello.Length)];
            var city = CityLifeController.Current;
            if (npc.kind == "Punk" && city) { line = city.PunkOpening; if (city.data.greetedDay != city.day.day) { Remember(npc, "npc", line); city.data.greetedDay = city.day.day; } }
            title.text = TitleOf(npc);
            if (guidance) guidance.text = npc.kind == "Punk" ? "Enter để trả lời · Esc để kết thúc · Trình báo qua mục Quán & khách" : "Enter để gửi · Esc để kết thúc · Chào mời khéo giúp khách muốn ghé quán";
            if (inviteButton) inviteButton.SetActive(CanInvite(npc));
            var lines = StaffCloudAI.ChatLines(npc.history, npc.displayName); // nói chuyện lần trước vẫn còn
            if (npc.kind != "Punk") lines.Add(StaffCloudAI.ChatLine(npc.displayName, line, false));
            body.text = StaffCloudAI.FitChat(body, lines);
            npc.Say(line);
            panel.SetActive(true);
            input.text = "";
            StartCoroutine(FocusInput());
        }

        IEnumerator FocusInput()
        {
            yield return null; // đợi qua frame nhấn phím hành động để chữ phím không lọt vào ô nhập
            if (IsOpen) input.ActivateInputField();
        }

        public void Close()
        {
            if (pending != null) { StopCoroutine(pending); pending = null; }
            if (!IsOpen) return;
            if (talking) talking.InConversation = false;
            talking = null; IsOpen = false; panel.SetActive(false);
            if (player) player.CanControl = oldControl;
            Cursor.lockState = oldLock; Cursor.visible = oldCursor;
        }

        // ================= 5) GỬI CÂU NÓI LÊN BACKEND =================
        [Serializable]
        class NpcChatRequest
        {
            public string name, kind, personality, situation, message;
            public int hour; public int demand = 200, visit_day, escalation;
            public bool shop_open;
            public StaffCloudAI.ChatTurn[] history;
        }
        [Serializable] class NpcAnswer { public string reply; public int interest = -1; public bool invite; public string decision, mood; }

        static bool CanInvite(NpcTalkable npc)
        {
            var day = ShopDay.Current;
            return npc && npc.kind == Pedestrian && !npc.acceptedInvite && npc.inviteTries < MaxInviteTries && day && day.shop && day.shop.IsOpen;
        }
        static string TitleOf(NpcTalkable npc)
        {
            string text = npc.displayName + " · " + npc.kind;
            if (npc.kind == "Punk" && CityLifeController.Current) return "Punk · Đòi $" + CityLifeController.Current.data.demand + "/ngày";
            if (npc.kind != Pedestrian) return text;
            if (npc.acceptedInvite) return text + " · <color=#7f7>đã đồng ý ghé quán</color>";
            if (npc.interest >= 0) return text + $" · hứng thú vào quán {npc.interest}%";
            return text + " · <size=70%><color=#ccc>nói lời chào mời để rủ vào quán</color></size>";
        }
        void QuickInvite() { if (talking) Send(QuickInvites[UnityEngine.Random.Range(0, QuickInvites.Length)]); }

        // AI chấm lời mời (interest 0-100) -> tung xác suất đúng bằng điểm đó; đồng ý thì người đi đường đổi đường vào quán
        string TryInvite(NpcTalkable npc, NpcAnswer answer)
        {
            if (!npc || npc.kind != Pedestrian || npc.acceptedInvite || answer == null || answer.interest < 0) return null;
            npc.interest = Mathf.Clamp(answer.interest, 0, 100);
            if (!answer.invite) return null;
            npc.inviteTries++;
            var day = ShopDay.Current;
            if (!day || !day.shop || !day.shop.IsOpen) return "<color=#f99>Quán đang đóng cửa, khách không vào được.</color>";
            float roll = UnityEngine.Random.value * 100;
            if (roll >= npc.interest)
                return $"<color=#f99>Chưa thuyết phục được (tỉ lệ {npc.interest}%)</color>" + (npc.inviteTries >= MaxInviteTries ? " · <color=#ccc>người này không muốn nghe mời nữa</color>" : " · thử nói khéo hơn");
            var town = day.customers ? day.customers.town : null;
            string why = "khu phố chưa có người đi bộ";
            if (!town || !town.Invite(npc, out why)) return $"<color=#fd6>Khách muốn ghé nhưng: {why ?? "chưa vào được"}</color>";
            npc.acceptedInvite = true;
            day.hud.Notify($"{npc.displayName} đồng ý ghé quán (tỉ lệ thuyết phục {npc.interest}%).");
            StartCoroutine(CloseSoon(npc));
            return $"<color=#7f7>{npc.displayName} đồng ý vào quán! (tỉ lệ {npc.interest}%)</color>";
        }
        IEnumerator CloseSoon(NpcTalkable npc)
        {
            yield return new WaitForSecondsRealtime(2.2f); // cho người chơi đọc câu trả lời rồi khách mới đi
            if (talking == npc) Close();
        }

        void Send(string text)
        {
            text = (text ?? "").Trim();
            if (text.Length == 0 || !talking || pending != null) return;
            input.text = "";
            var npc = talking;
            var lines = StaffCloudAI.ChatLines(npc.history, npc.displayName);
            lines.Add(StaffCloudAI.ChatLine("Bạn", text, true));
            lines.Add("<i>" + npc.displayName + " đang trả lời…</i>");
            body.text = StaffCloudAI.FitChat(body, lines);
            pending = StartCoroutine(Ask(npc, text));
            input.ActivateInputField();
        }

        IEnumerator Ask(NpcTalkable npc, string message)
        {
            var day = ShopDay.Current;
            var payload = new NpcChatRequest
            {
                name = npc.displayName,
                kind = npc.kind,
                personality = npc.personality,
                situation = npc.Situation,
                message = message,
                hour = day ? day.Hour : 12,
                shop_open = day && day.shop && day.shop.IsOpen,
                demand = npc.kind == "Punk" && CityLifeController.Current ? CityLifeController.Current.data.demand : 200,
                visit_day = day ? day.day : 1,
                escalation = CityLifeController.Current ? CityLifeController.Current.data.escalation : 0,
                history = npc.history.ToArray()
            };
            string reply = null; NpcAnswer answer = null;
            using (var request = new UnityWebRequest(Endpoint, "POST"))
            {
                request.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(JsonUtility.ToJson(payload)));
                request.downloadHandler = new DownloadHandlerBuffer();
                request.SetRequestHeader("Content-Type", "application/json");
                request.timeout = 50;
                yield return request.SendWebRequest();
                if (request.result == UnityWebRequest.Result.Success)
                {
                    try { answer = JsonUtility.FromJson<NpcAnswer>(request.downloadHandler.text); reply = answer?.reply; }
                    catch (Exception e) { Debug.LogWarning("[NPC AI] JSON lỗi: " + e.Message); }
                }
                else Debug.LogWarning($"[NPC AI] HTTP {request.responseCode} {request.error}\n{request.downloadHandler.text}");
            }
            pending = null;
            bool failed = string.IsNullOrWhiteSpace(reply);
            if (failed) reply = npc.kind == "Punk" ? "Tôi chưa nghe rõ. Cô nói lại đi." : FallbackLines[UnityEngine.Random.Range(0, FallbackLines.Length)];
            else
            {
                Remember(npc, "player", message);
                Remember(npc, "npc", reply);
            }
            if (!npc) yield break;
            npc.Say(reply, 6);
            string verdict = failed ? null : npc.kind == "Punk" && CityLifeController.Current ? CityLifeController.Current.ApplyPunkReply(answer.decision, answer.mood, reply) : TryInvite(npc, answer);
            if (talking != npc) yield break; // người chơi đã đóng hội thoại
            title.text = TitleOf(npc);
            if (inviteButton) inviteButton.SetActive(CanInvite(npc));
            var lines = StaffCloudAI.ChatLines(npc.history, npc.displayName);
            if (failed) // câu có sẵn không lưu vào lịch sử -> thêm tay để vẫn thấy
            {
                lines.Add(StaffCloudAI.ChatLine("Bạn", message, true));
                lines.Add(StaffCloudAI.ChatLine(npc.displayName, reply, false)
                    + "\n<size=75%><color=#f99>(AI chưa trả lời được, dùng câu có sẵn)</color></size>");
            }
            if (verdict != null) lines.Add("<size=85%>" + verdict + "</size>");
            body.text = StaffCloudAI.FitChat(body, lines);
        }

        static void Remember(NpcTalkable npc, string speaker, string text)
        {
            npc.history.Add(new StaffCloudAI.ChatTurn { speaker = speaker, text = text });
            while (npc.history.Count > MaxHistory) npc.history.RemoveAt(0);
        }

        // ================= 6) GIAO DIỆN: khung chat ở cuối màn hình, tạo bằng code =================
        void BuildUI()
        {
            var root = new GameObject("NPC chat UI", typeof(RectTransform));
            root.transform.SetParent(transform, false);
            var canvas = root.AddComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 55;
            var scaler = root.AddComponent<CanvasScaler>(); scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1600, 900); scaler.matchWidthOrHeight = .5f;
            root.AddComponent<GraphicRaycaster>();

            var box = Panel("Khung chat", root.transform, Vector2.zero, new Vector2(900, 430), new Color(.025f, .045f, .065f, .94f));
            box.anchorMin = box.anchorMax = box.pivot = new Vector2(.5f, 0); box.anchoredPosition = new Vector2(0, 30);
            panel = box.gameObject;
            title = Text("Tên", box, new Vector2(24, -14), new Vector2(850, 40), "", 28);
            // Khung cao hơn để hiện các câu cũ; câu mới ở dưới cùng, đầy khung thì câu cũ nhất bị bỏ (FitChat)
            body = Text("Lời thoại", box, new Vector2(24, -62), new Vector2(850, 280), "", 21);
            body.paragraphSpacing = 8; body.overflowMode = TextOverflowModes.Truncate;

            var field = Panel("Ô nhập", box, new Vector2(24, -350), new Vector2(540, 54), new Color(.08f, .13f, .17f));
            field.gameObject.SetActive(false); // tắt tạm để TMP_InputField khởi tạo đúng khi bật lại
            var area = Rect("Text Area", field, new Vector2(14, -7), new Vector2(512, 40));
            area.gameObject.AddComponent<RectMask2D>();
            var placeholder = Text("Placeholder", area, Vector2.zero, new Vector2(512, 40), "Nói gì đó / chào mời rồi Enter…", 20);
            placeholder.color = new Color(1, 1, 1, .4f);
            var typed = Text("Text", area, Vector2.zero, new Vector2(512, 40), "", 20);
            typed.textWrappingMode = TextWrappingModes.NoWrap;
            input = field.gameObject.AddComponent<TMP_InputField>();
            input.targetGraphic = field.GetComponent<Image>();
            input.textViewport = area; input.textComponent = typed; input.placeholder = placeholder;
            input.characterLimit = 300; input.lineType = TMP_InputField.LineType.SingleLine;
            input.onSubmit.AddListener(Send);
            field.gameObject.SetActive(true);

            var invite = Panel("Nút mời vào quán", box, new Vector2(578, -350), new Vector2(150, 54), new Color(.45f, .28f, .06f));
            invite.gameObject.AddComponent<Button>().onClick.AddListener(QuickInvite);
            Text("Chữ", invite, new Vector2(0, -10), new Vector2(150, 34), "Mời vào quán", 19).alignment = TextAlignmentOptions.Center;
            inviteButton = invite.gameObject;
            var send = Panel("Nút gửi", box, new Vector2(740, -350), new Vector2(136, 54), new Color(.12f, .25f, .3f));
            send.gameObject.AddComponent<Button>().onClick.AddListener(() => Send(input.text));
            Text("Chữ", send, new Vector2(0, -10), new Vector2(136, 34), "Gửi", 20).alignment = TextAlignmentOptions.Center;
            guidance = Text("Gợi ý", box, new Vector2(24, -410), new Vector2(850, 24), "Enter để gửi · Esc để kết thúc · Lời mời càng khéo, AI chấm tỉ lệ khách vào quán càng cao", 16); guidance.color = new Color(1, 1, 1, .55f);
            panel.SetActive(false);
        }

        static RectTransform Rect(string name, Transform parent, Vector2 pos, Vector2 size)
        {
            var r = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            r.SetParent(parent, false); r.anchorMin = r.anchorMax = r.pivot = new Vector2(0, 1);
            r.anchoredPosition = pos; r.sizeDelta = size; return r;
        }
        static RectTransform Panel(string name, Transform parent, Vector2 pos, Vector2 size, Color color)
        { var r = Rect(name, parent, pos, size); r.gameObject.AddComponent<Image>().color = color; return r; }
        static TMP_Text Text(string name, Transform parent, Vector2 pos, Vector2 size, string value, int fontSize)
        {
            var t = Rect(name, parent, pos, size).gameObject.AddComponent<TextMeshProUGUI>();
            if (RestaurantTasks.Current && RestaurantTasks.Current.font) t.font = RestaurantTasks.Current.font;
            t.fontSize = fontSize; t.color = Color.white; t.text = value; t.raycastTarget = false;
            t.textWrappingMode = TextWrappingModes.Normal; return t;
        }
    }
}
