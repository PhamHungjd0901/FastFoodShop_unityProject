using System;
using System.Collections;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;

namespace FastFoodPrototype
{
    public static class StaffCloudAI
    {
        private const string Endpoint = "http://127.0.0.1:8011/chat/test";

        [Serializable]
        private class StaffQuestion
        {
            public string employee;
            public string role;
            public string question;
            public int kitchen_tickets;
            public int waiting_customers;
            public string game_reply;
        }

        [Serializable]
        private class StaffAnswer
        {
            public string reply;
        }

        public static IEnumerator Ask(
            StaffMember employee,
            RestaurantTasks tasks,
            string question,
            string originalReply,
            Action<string> showReply)
        {
            var payload = new StaffQuestion
            {
                employee = employee.displayName,
                role = RestaurantTasks.RoleName(employee.role),
                question = question,
                kitchen_tickets = tasks.KitchenWork,
                waiting_customers = tasks.UnrecordedCount,
                game_reply = originalReply
            };

            byte[] body = Encoding.UTF8.GetBytes(JsonUtility.ToJson(payload));

            using (var request = new UnityWebRequest(Endpoint, "POST"))
            {
                request.uploadHandler = new UploadHandlerRaw(body);
                request.downloadHandler = new DownloadHandlerBuffer();
                request.SetRequestHeader("Content-Type", "application/json");
                request.timeout = 10;

                yield return request.SendWebRequest();

                if (request.result != UnityWebRequest.Result.Success)
                {
                    Debug.LogWarning($"[Staff AI] {request.error}");
                    showReply("Chưa lấy được câu trả lời từ backend.");
                    yield break;
                }

                var answer = JsonUtility.FromJson<StaffAnswer>(
                    request.downloadHandler.text
                );

                showReply(string.IsNullOrWhiteSpace(answer?.reply)
                    ? "Backend trả về câu trả lời trống."
                    : answer.reply);
            }
        }
    }
}