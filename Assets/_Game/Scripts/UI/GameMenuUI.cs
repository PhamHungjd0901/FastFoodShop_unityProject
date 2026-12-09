using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace FastFoodPrototype
{
    public sealed partial class GameMenuUI : MonoBehaviour
    {
        RectTransform overlay;
        RectTransform panel;
        RectTransform content;
        TMP_FontAsset font;
        Button launcher;

        void BuildUI(PrototypeHUD hud)
        {
            font = hud && hud.modeText ? hud.modeText.font : TMP_Settings.defaultFontAsset;
            overlay = Rect("Menu Quận 1", transform);
            var canvas = overlay.gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 31999;
            var scaler = overlay.gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280, 800);
            scaler.matchWidthOrHeight = .7f;
            overlay.gameObject.AddComponent<GraphicRaycaster>();

            panel = Rect("Nền", overlay);
            panel.anchorMin = Vector2.zero;
            panel.anchorMax = Vector2.one;
            panel.offsetMin = panel.offsetMax = Vector2.zero;
            panel.gameObject.AddComponent<Image>().color = new Color(.05f,.10f,.12f,.97f);
            content = Rect("Nội dung", panel);
            content.sizeDelta = new Vector2(580, 620);
            var layout = content.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.spacing = 10;
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlHeight = false;
            layout.childForceExpandHeight = false;
            panel.gameObject.SetActive(false);
        }

        static RectTransform Rect(string label, Transform parent)
        {
            var rect = new GameObject(label, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            return rect;
        }

        TMP_Text Label(Transform parent, string value, float size, float height)
        {
            var rect = Rect("Chữ", parent);
            rect.sizeDelta = new Vector2(560, height);
            var text = rect.gameObject.AddComponent<TextMeshProUGUI>();
            text.font = font;
            text.fontSize = size;
            text.alignment = TextAlignmentOptions.Center;
            text.text = value;
            text.raycastTarget = false;
            return text;
        }

        Button Choice(Transform parent, string title, UnityAction action)
        {
            var rect = Rect(title, parent);
            rect.sizeDelta = new Vector2(340, 46);
            var background = rect.gameObject.AddComponent<Image>();
            background.color = new Color(.16f,.32f,.33f);
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = background;
            button.onClick.AddListener(action);
            var label = Label(rect, title, 19, 46).rectTransform;
            label.anchorMin = Vector2.zero;
            label.anchorMax = Vector2.one;
            label.offsetMin = label.offsetMax = Vector2.zero;
            return button;
        }

        void ClearPage()
        {
            foreach (Transform child in content)
            {
                child.gameObject.SetActive(false);
                Destroy(child.gameObject);
            }
        }
    }
}
