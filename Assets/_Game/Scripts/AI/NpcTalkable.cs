using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace FastFoodPrototype
{
    // Gắn lên người đi đường và khách: có thân va chạm, có tên + tính cách, biết nói 1 câu trên đầu.
    public sealed class NpcTalkable : MonoBehaviour
    {
        public static readonly List<NpcTalkable> All = new List<NpcTalkable>(); // NpcChatUI dò trong danh sách này
        public static Transform Player; // NpcChatUI gán khi vào scene

        public string displayName, kind, personality;
        public Func<string> situation;   // "đang làm gì" -> gửi cho AI (khách: món đã gọi, thời gian chờ...)
        public bool canChat=true;
        public bool turnToPlayer = true; // khách đi bằng NavMeshAgent thì không tự xoay (để agent điều khiển)
        public bool InConversation;      // đang nói chuyện với người chơi -> đứng yên
        public int interest = -1;        // AI chấm: muốn vào quán bao nhiêu % sau cuộc nói chuyện (-1 = chưa mời)
        public bool acceptedInvite;      // đã đồng ý vào quán
        public int inviteTries;          // số lần đã mời
        public readonly List<StaffCloudAI.ChatTurn> history = new List<StaffCloudAI.ChatTurn>();

        TextMeshPro bubble;
        float bubbleUntil, nextBumpLine, blockedFor, bubbleHeight = 2.15f;

        static readonly string[] FirstNames = { "Chú Ba", "Cô Tư", "Anh Minh", "Chị Hoa", "Bác Sáu", "Em Vy", "Anh Tuấn", "Chị Ngọc", "Ông Năm", "Bé Na", "Anh Khoa", "Chị Thảo" };
        static readonly string[] Personalities =
        {
            "vui vẻ, hay hỏi han, nói giọng Sài Gòn",
            "vội vàng, trả lời cụt lủn vì đang trễ giờ",
            "hiền lành, lễ phép, hơi nhút nhát",
            "thích kể chuyện phố phường, hay than kẹt xe",
            "sành ăn, hay chê khen đồ ăn thẳng thắn",
            "học sinh sinh viên, nói chuyện kiểu giới trẻ",
        };
        static readonly string[] BumpLines = { "Ối! Đi đứng cẩn thận chút nha!", "Á, xin lỗi, tui không thấy!", "Trời đất, đụng trúng tui rồi nè!", "Ê ê, từ từ thôi bạn ơi!", "Ui da… không sao, không sao." };

        // Gắn component + thân va chạm. Gọi ở chỗ game tạo nhân vật (TownPedestrians, CustomerDirector).
        public static NpcTalkable Attach(GameObject go, string kind, float bubbleHeight, bool turnToPlayer)
        {
            var npc = go.AddComponent<NpcTalkable>();
            npc.kind = kind;
            npc.bubbleHeight = bubbleHeight;
            npc.turnToPlayer = turnToPlayer;
            npc.displayName = FirstNames[UnityEngine.Random.Range(0, FirstNames.Length)];
            npc.personality = Personalities[UnityEngine.Random.Range(0, Personalities.Length)];
            AddBody(go, .28f);
            return npc;
        }

        // Thân va chạm là 1 object con ở layer 2 (Ignore Raycast):
        //  - người chơi (CharacterController) vẫn bị chặn lại
        //  - tia ngắm của PlayerInteraction / StaffTaskUI và việc dựng NavMesh bỏ qua nó -> không phá logic cũ
        public static void AddBody(GameObject owner, float radius)
        {
            if (owner.transform.Find("Thân va chạm")) return;
            var body = new GameObject("Thân va chạm") { layer = 2 };
            body.transform.SetParent(owner.transform, false);
            var capsule = body.AddComponent<CapsuleCollider>();
            capsule.center = new Vector3(0, .9f, 0);
            capsule.height = 1.75f;
            capsule.radius = radius;
            // Collider di chuyển theo nhân vật -> cần Rigidbody kinematic để vật lý cập nhật đúng chỗ
            var rb = body.AddComponent<Rigidbody>();
            rb.isKinematic = true;
            rb.useGravity = false;
        }

        void OnEnable() => All.Add(this);
        void OnDisable() { All.Remove(this); if (bubble) bubble.gameObject.SetActive(false); }

        // Khi người đi đường vào quán thành khách: giữ nguyên tên, tính cách và những gì đã nói
        public void CopyFrom(NpcTalkable other)
        {
            if (!other) return;
            displayName = other.displayName;
            personality = other.personality;
            interest = other.interest; acceptedInvite = other.acceptedInvite;
            history.AddRange(other.history);
        }

        public string Situation => situation != null ? situation() : "đang đi bộ trên vỉa hè Quận 1";

        // Người đi đường hỏi: có nên đứng lại không? (đang nói chuyện, hoặc người chơi chắn ngay trước mặt)
        public bool ShouldWait(Vector3 heading)
        {
            if (InConversation) return true;
            bool blocked = false;
            if (Player)
            {
                var toPlayer = Player.position - transform.position; toPlayer.y = 0;
                blocked = toPlayer.sqrMagnitude < 1.1f * 1.1f && Vector3.Dot(heading, toPlayer.normalized) > .5f;
            }
            if (!blocked) { blockedFor = 0; return false; }
            if (blockedFor == 0) Say("Cho tui đi nhờ chút nha!", 2);
            blockedFor += Time.deltaTime;
            return blockedFor < 3; // chờ tối đa 3 giây rồi đi tiếp, tránh kẹt mãi khi người chơi đứng lì
        }

        public void Bumped()
        {
            if (InConversation || Time.time < nextBumpLine) return;
            nextBumpLine = Time.time + 5; // không than liên tục mỗi frame
            Say(BumpLines[UnityEngine.Random.Range(0, BumpLines.Length)], 2.5f);
        }

        // Hiện 1 câu nói trên đầu trong vài giây
        public void Say(string text, float seconds = 5)
        {
            if (!bubble)
            {
                var go = new GameObject("Lời nói");
                go.transform.SetParent(transform, false);
                go.transform.localPosition = new Vector3(0, bubbleHeight, 0);
                bubble = go.AddComponent<TextMeshPro>();
                if (RestaurantTasks.Current && RestaurantTasks.Current.font) bubble.font = RestaurantTasks.Current.font;
                bubble.fontSize = 2.2f;
                bubble.alignment = TextAlignmentOptions.Center;
                bubble.rectTransform.sizeDelta = new Vector2(3.2f, 1.2f);
                bubble.textWrappingMode = TextWrappingModes.Normal;
                bubble.outlineWidth = .25f;
                bubble.outlineColor = new Color32(0, 0, 0, 255);
            }
            bubble.text = text;
            bubble.gameObject.SetActive(true);
            bubbleUntil = Time.time + seconds;
        }

        void LateUpdate()
        {
            // Quay mặt về phía người chơi khi đang nói chuyện
            if (InConversation && turnToPlayer && Player)
            {
                var face = Player.position - transform.position; face.y = 0;
                if (face.sqrMagnitude > .01f)
                    transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(face), 360 * Time.deltaTime);
            }
            if (!bubble || !bubble.gameObject.activeSelf) return;
            if (Time.time > bubbleUntil && !InConversation) { bubble.gameObject.SetActive(false); return; }
            // Chữ luôn quay về phía camera
            var cam = Camera.main;
            if (cam) bubble.transform.rotation = Quaternion.LookRotation(bubble.transform.position - cam.transform.position);
        }
    }
}
