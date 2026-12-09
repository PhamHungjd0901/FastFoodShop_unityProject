using TMPro;
using UnityEngine;

namespace FastFoodPrototype
{
    // Run after shop and task presenters, which still update their hidden labels.
    [DefaultExecutionOrder(1000)]
    public sealed class MinimalGameHUD : MonoBehaviour
    {
        public ShopDay day;
        public PrototypeHUD hud;
        public Stage4UI businessUI;
        GameOutcome outcome;
        ReputationHUD reputationUI;
        void Start() { if (day) outcome = day.GetComponent<GameOutcome>(); Apply(); }
        void LateUpdate() => Apply();
        public void Apply()
        {
            if (!day || !hud || !businessUI) return;
            if(!reputationUI)reputationUI=day.GetComponent<ReputationHUD>()??day.gameObject.AddComponent<ReputationHUD>();
            reputationUI.Refresh(day.GetComponent<CustomerReputation>(),hud.modeText?hud.modeText.font:null);
            var canvas = hud.GetComponentInParent<Canvas>();
            if (canvas)
                foreach (Transform child in canvas.transform)
                    if (child.gameObject != hud.crosshair && child.gameObject.activeSelf) child.gameObject.SetActive(false);
            Hide(hud.managementText ? hud.managementText.transform.parent.gameObject : null);
            Hide(businessUI.inventoryText ? businessUI.inventoryText.transform.parent.gameObject : null);
            Hide(businessUI.voiceText ? businessUI.voiceText.transform.parent.gameObject : null);
            if (businessUI.dayText)
            {
                businessUI.dayText.text = $"NGÀY {day.day}\nTIỀN ${day.shop.Money:N0}";
                var panel = businessUI.dayText.transform.parent.GetComponent<RectTransform>();
                panel.anchorMin = panel.anchorMax = panel.pivot = Vector2.one;
                panel.anchoredPosition = new Vector2(-18, -18); panel.sizeDelta = new Vector2(260, 78);
                var text = businessUI.dayText.rectTransform;
                text.anchorMin = Vector2.zero; text.anchorMax = Vector2.one;
                text.offsetMin = new Vector2(14, 8); text.offsetMax = new Vector2(-14, -8);
                if (outcome && !outcome.Endless)
                {
                    string color = outcome.DebtStrikes + outcome.ReputationStrikes > 0 ? "#ffac54" : "#cbe2db";
                    businessUI.dayText.text += $"\n<size=15><color={color}>{outcome.Goal}</color></size>";
                    panel.sizeDelta = new Vector2(280, 124);
                }
                businessUI.dayText.fontSize = 22;
                businessUI.dayText.alignment = TextAlignmentOptions.MidlineLeft;
            }
        }
        static void Hide(GameObject panel) { if (panel && panel.activeSelf) panel.SetActive(false); }
    }
}
