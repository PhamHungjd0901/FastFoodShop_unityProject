using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FastFoodPrototype
{
    [DisallowMultipleComponent]
    public sealed class SaleMoneyFeedback : MonoBehaviour
    {
        sealed class Flight
        {
            public RectTransform rect;
            public CanvasGroup opacity;
            public Vector2 start;
            public float began;
            public int lane;
        }

        static readonly Color MoneyGreen = new Color(.36f, 1f, .57f);
        static readonly Vector2 Destination = new Vector2(-130, -54);
        const float Duration = 1.45f;
        readonly Queue<int> pending = new Queue<int>();
        readonly List<Flight> flights = new List<Flight>();
        ShopDay day;
        Stage4UI ui;
        RectTransform layer;
        Image glow;
        float nextLaunch, pulse;

        public int PresentedCount { get; private set; }
        public int LastAmount { get; private set; }
        public int LandedCount { get; private set; }
        public int ActiveCount => flights.Count;

        public static SaleMoneyFeedback Ensure(ShopDay owner)
        {
            var feedback = owner.GetComponent<SaleMoneyFeedback>();
            return feedback ? feedback : owner.gameObject.AddComponent<SaleMoneyFeedback>();
        }

        void OnEnable()
        {
            day = GetComponent<ShopDay>();
            if (day) day.SalePaid += OnPaid;
        }

        void OnPaid(int amount)
        {
            // Presentation only: RecordSale already credited the real balance exactly once.
            if (amount > 0) pending.Enqueue(amount);
        }

        bool EnsureUI()
        {
            if (layer) return true;
            if (!ui) ui = FindFirstObjectByType<Stage4UI>();
            if (!ui || !ui.dayText || !ui.dayText.transform.parent) return false;
            var panel = ui.dayText.transform.parent;
            glow = Rect("Payment highlight", panel, Destination, new Vector2(236, 32)).gameObject.AddComponent<Image>();
            glow.raycastTarget = false;
            glow.color = Color.clear;
            glow.transform.SetAsFirstSibling();
            layer = Rect("Sale money effects", panel, Vector2.zero, Vector2.zero);
            return true;
        }

        static RectTransform Rect(string name, Transform parent, Vector2 position, Vector2 size)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = Vector2.one;
            rect.pivot = new Vector2(.5f, .5f);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            return rect;
        }

        void Launch(int amount)
        {
            int lane = 0;
            while (flights.Exists(f => f.lane == lane)) lane++;
            var start = new Vector2(-130, -124 - lane * 40);
            var rect = Rect("Sale +$" + amount, layer, start, new Vector2(192, 38));
            var opacity = rect.gameObject.AddComponent<CanvasGroup>();
            opacity.blocksRaycasts = opacity.interactable = false;
            opacity.alpha = 0;
            var background = rect.gameObject.AddComponent<Image>();
            background.color = new Color(.025f, .07f, .045f, .94f);
            background.raycastTarget = false;
            var labelRect = Rect("Amount", rect, Vector2.zero, Vector2.zero);
            labelRect.anchorMin = Vector2.zero;
            labelRect.anchorMax = Vector2.one;
            labelRect.offsetMin = labelRect.offsetMax = Vector2.zero;
            var label = labelRect.gameObject.AddComponent<TextMeshProUGUI>();
            label.font = ui.dayText.font;
            label.fontSize = 28;
            label.fontStyle = FontStyles.Bold;
            label.color = MoneyGreen;
            label.alignment = TextAlignmentOptions.Center;
            label.raycastTarget = false;
            label.text = $"+${amount:N0}";
            flights.Add(new Flight { rect = rect, opacity = opacity, start = start, began = Time.unscaledTime, lane = lane });
            LastAmount = amount;
            PresentedCount++;
            pulse = Mathf.Max(pulse, .35f);
        }

        void Update()
        {
            if (!EnsureUI()) return;
            float now = Time.unscaledTime;
            if (pending.Count > 0 && now >= nextLaunch)
            {
                Launch(pending.Dequeue());
                nextLaunch = now + .22f;
            }
            for (int i = flights.Count - 1; i >= 0; i--)
            {
                var f = flights[i];
                float age = now - f.began;
                float travel = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.55f, Duration, age));
                var control = new Vector2(f.start.x - 52, f.start.y + 16);
                f.rect.anchoredPosition = (1 - travel) * (1 - travel) * f.start +
                    2 * (1 - travel) * travel * control + travel * travel * Destination;
                float appear = Mathf.SmoothStep(0, 1, age / .14f);
                f.rect.localScale = Vector3.one * Mathf.Lerp(Mathf.Lerp(.78f, 1, appear), .48f, travel);
                f.opacity.alpha = appear * (1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.80f, 1, travel)));
                if (age < Duration) continue;
                Destroy(f.rect.gameObject);
                flights.RemoveAt(i);
                LandedCount++;
                pulse = 1;
            }
            glow.color = new Color(MoneyGreen.r, MoneyGreen.g, MoneyGreen.b, pulse * .32f);
            pulse = Mathf.MoveTowards(pulse, 0, Time.unscaledDeltaTime * 2.6f);
        }

        void OnDisable()
        {
            if (day) day.SalePaid -= OnPaid;
            pending.Clear();
            flights.Clear();
            pulse = 0;
            if (layer) Destroy(layer.gameObject);
            if (glow) Destroy(glow.gameObject);
        }
    }
}
