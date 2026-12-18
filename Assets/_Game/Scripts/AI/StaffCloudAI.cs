using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.Networking;

namespace FastFoodPrototype
{
    // Gửi câu nói + trạng thái quán lên backend Python, nhận lại câu trả lời + 1 hành động.
    public static class StaffCloudAI
    {
        // true = gọi /chat/test (không tốn lượt AI, đoán lệnh bằng từ khóa) · false = gọi AI thật
        public static bool UseTestEndpoint = false;
        const string BaseUrl = "https://fastfoodshop-unityproject.onrender.com";
        static string Endpoint => BaseUrl + (UseTestEndpoint ? "/chat/test" : "/chat");
        const int MaxHistory = 6; // nhớ 6 câu gần nhất (3 lượt hỏi-đáp) cho mỗi nhân viên

        // ===== Dữ liệu gửi đi: tên field phải TRÙNG với class Python trong server.py =====
        [Serializable] public class StaffInfo { public string name, role, activity; public bool paused; }
        [Serializable] public class ChatTurn { public string speaker, text; }

        [Serializable]
        class StaffChatRequest
        {
            public string employee, role, personality, activity, message, inventory, game_reply;
            public bool paused, shop_open;
            public int kitchen_tickets, waiting_customers, dirty_spots;
            // Sổ sách: số đơn, doanh thu, lãi/lỗ hôm nay + báo cáo kết ca gần nhất
            public string clock, last_report;
            public int sales, missed, revenue, money;
            public float profit;
            public StaffInfo[] staff;
            public ChatTurn[] history;
        }

        // ===== Dữ liệu nhận về =====
        [Serializable] public class OrderLine { public string item; public int qty; } // món + số thùng (order_stock)
        [Serializable] public class StaffAction { public string type = "none", role = "None", job = "None"; public OrderLine[] items; }
        [Serializable] class StaffAnswer { public string reply; public StaffAction action; }

        // ===== Trí nhớ hội thoại: mỗi nhân viên một danh sách riêng =====
        static readonly Dictionary<string, List<ChatTurn>> histories = new Dictionary<string, List<ChatTurn>>();

        static List<ChatTurn> HistoryOf(StaffMember member)
        {
            string key = string.IsNullOrEmpty(member.id) ? member.displayName : member.id;
            if (!histories.TryGetValue(key, out var list)) histories[key] = list = new List<ChatTurn>();
            return list;
        }

        static void Remember(List<ChatTurn> history, string speaker, string text)
        {
            history.Add(new ChatTurn { speaker = speaker, text = text });
            while (history.Count > MaxHistory) history.RemoveAt(0);
        }

        // ===== Hiện lịch sử trong khung chat (dùng chung cho nhân viên và người đi đường) =====
        public static string ChatLine(string who, string text, bool mine) =>
            (mine ? "<color=#8cf>" : "<color=#fc8>") + who + ":</color> " + text;

        public static List<string> ChatLines(List<ChatTurn> turns, string otherName) =>
            turns.Select(t => t.speaker == "manager" || t.speaker == "player"
                ? ChatLine("Bạn", t.text, true) : ChatLine(otherName, t.text, false)).ToList();

        public static List<string> ChatLines(StaffMember member) => ChatLines(HistoryOf(member), member.displayName);

        // Ghép các câu thành đoạn chat. Dài quá khung thì bỏ bớt câu cũ nhất, câu mới nhất luôn hiện.
        public static string FitChat(TMP_Text box, List<string> lines)
        {
            var size = box.rectTransform.rect.size;
            int start = 0;
            string text = string.Join("\n", lines);
            while (start < lines.Count - 1 && box.GetPreferredValues(text, size.x, 0).y > size.y)
            {
                start++;
                text = string.Join("\n", lines.GetRange(start, lines.Count - start));
            }
            return text;
        }

        // ===== Tính cách: chọn theo tên để mỗi người luôn giữ một tính cách =====
        static readonly string[] Personalities =
        {
            "chăm chỉ, lễ phép nhưng hay lo lắng",
            "vui tính, hay pha trò nhẹ nhàng",
            "ít nói, làm nhanh, trả lời thẳng thắn",
            "nhiệt tình, hay khen đồng nghiệp",
        };

        static string PersonalityOf(StaffMember member)
        {
            int sum = 0;
            foreach (char c in member.displayName) sum += c;
            return Personalities[sum % Personalities.Length];
        }

        static string ActivityOf(StaffMember s) => s.worker.IsBusy ? s.worker.Status : s.activity;

        public static IEnumerator Ask(
            StaffMember member,
            RestaurantTasks tasks,
            string message,
            string fallbackReply,
            Action<string, StaffAction> done)
        {
            var history = HistoryOf(member);

            // 1) Gom trạng thái game
            var payload = new StaffChatRequest
            {
                employee = member.displayName,
                role = RestaurantTasks.RoleName(member.role),
                personality = PersonalityOf(member),
                activity = ActivityOf(member),
                paused = member.manuallyPaused,
                message = message,
                shop_open = tasks.day.shop.IsOpen,
                kitchen_tickets = tasks.KitchenWork,
                waiting_customers = tasks.UnrecordedCount,
                dirty_spots = tasks.DirtyCount,
                inventory = tasks.day.inventory.Summary,
                clock = tasks.day.Clock,
                sales = tasks.day.sales,
                missed = tasks.day.missed,
                revenue = tasks.day.revenue,
                profit = tasks.day.Profit,
                money = tasks.day.shop.Money,
                last_report = tasks.day.lastReport,
                staff = tasks.staff.Where(s => s != null).Select(s => new StaffInfo
                {
                    name = s.displayName,
                    role = RestaurantTasks.RoleName(s.role),
                    activity = ActivityOf(s),
                    paused = s.manuallyPaused
                }).ToArray(),
                history = history.ToArray(),
                game_reply = fallbackReply
            };

            byte[] body = Encoding.UTF8.GetBytes(JsonUtility.ToJson(payload));

            // 2) Gửi POST lên backend
            using (var request = new UnityWebRequest(Endpoint, "POST"))
            {
                request.uploadHandler = new UploadHandlerRaw(body);
                request.downloadHandler = new DownloadHandlerBuffer();
                request.SetRequestHeader("Content-Type", "application/json");
                request.timeout = 50;

                yield return request.SendWebRequest();

                // 3) Lỗi (backend tắt, mất mạng, hết lượt 429...) -> dùng câu trả lời có sẵn của game
                if (request.result != UnityWebRequest.Result.Success)
                {
                    Debug.LogWarning($"[Staff AI] HTTP {request.responseCode} {request.error}\n{request.downloadHandler.text}");
                    done(fallbackReply + "\n<size=75%><color=#f99>(AI chưa trả lời được, dùng câu có sẵn)</color></size>", null);
                    yield break;
                }

                // 4) Đọc JSON trả về
                StaffAnswer answer = null;
                try { answer = JsonUtility.FromJson<StaffAnswer>(request.downloadHandler.text); }
                catch (Exception e) { Debug.LogWarning("[Staff AI] JSON lỗi: " + e.Message); }

                string reply = string.IsNullOrWhiteSpace(answer?.reply) ? fallbackReply : answer.reply;

                Remember(history, "manager", message);
                Remember(history, "staff", reply);
                done(reply, answer?.action);
            }
        }
    }
}