using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FastFoodPrototype
{
    // World-space speech, a real countdown clock, and a drawn angry face. Icons
    // don't depend on emoji glyphs being present in the Vietnamese TMP font.
    public sealed class CustomerSpeechBubble : MonoBehaviour
    {
        public enum Mood { Order, Waiting, Angry, Happy }
        public Mood CurrentMood { get; private set; }
        CustomerActor owner;
        RectTransform panel;
        Image background, icon, timerFill, tailImage;
        TMP_Text message, timer;
        static Sprite rounded, circle, angryFace, clockFace;
        static readonly Color Ink = new Color(.10f, .15f, .20f);
        Transform head;

        public void Initialize(CustomerActor actor, TMP_FontAsset font)
        {
            owner = actor;
            var canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.sortingOrder = 20;
            var root = (RectTransform)transform;
            root.sizeDelta = new Vector2(440, 185);
            root.localScale = Vector3.one * .0032f;
            panel = Rect("Speech panel", root, Vector2.zero, new Vector2(440, 185));
            background = panel.gameObject.AddComponent<Image>();
            background.sprite = Shape(0);
            background.type = Image.Type.Sliced;
            var tail = Rect("Speech tail", root, new Vector2(0, -85), new Vector2(25, 25));
            tail.localRotation = Quaternion.Euler(0, 0, 45);
            tailImage = tail.gameObject.AddComponent<Image>();
            tailImage.color = Color.white;
            icon = Rect("Mood icon", panel, new Vector2(-166, 26), new Vector2(62, 62)).gameObject.AddComponent<Image>();
            icon.sprite = Shape(3);
            icon.color = Ink;
            message = Text("Order words", panel, font, new Vector2(33, 24), new Vector2(325, 105), 25);
            timer = Text("Countdown text", panel, font, new Vector2(32, -58), new Vector2(320, 34), 26);
            var ring = Rect("Patience clock", panel, new Vector2(-166, -54), new Vector2(45, 45));
            var disc = ring.gameObject.AddComponent<Image>(); disc.sprite = Shape(1); disc.color = new Color(.86f, .90f, .92f);
            timerFill = Rect("Remaining time", ring, Vector2.zero, new Vector2(45, 45)).gameObject.AddComponent<Image>();
            timerFill.sprite = Shape(1); timerFill.type = Image.Type.Filled;
            timerFill.fillMethod = Image.FillMethod.Radial360; timerFill.fillOrigin = 2; timerFill.fillClockwise = false;
            timerFill.color = new Color(.10f, .65f, .45f);
            if (actor.animationDriver && actor.animationDriver.animator)
                foreach (var t in actor.animationDriver.animator.GetComponentsInChildren<Transform>())
                    if (t.name == "head") { head = t; break; }
            Set(Mood.Order, "Tới quầy gọi món", 0, 1, false);
        }

        public void Set(Mood mood, string words, float remaining, float total, bool countdown)
        {
            CurrentMood = mood;
            message.text = words;
            message.color = Ink;
            background.color = mood == Mood.Angry ? new Color(1, .86f, .83f) : Color.white;
            tailImage.color = background.color;
            icon.sprite = mood == Mood.Angry ? Shape(2) : Shape(3);
            icon.color = mood == Mood.Angry ? new Color(.78f, .15f, .10f) : Ink;
            timerFill.transform.parent.gameObject.SetActive(countdown);
            timer.gameObject.SetActive(countdown);
            if (!countdown) return;
            int seconds = Mathf.Max(0, Mathf.CeilToInt(remaining));
            timer.text = $"{seconds / 60:00}:{seconds % 60:00} · Hài lòng {Mathf.RoundToInt(owner.ServiceRating*100)}%";
            timerFill.fillAmount = Mathf.Clamp01(remaining / Mathf.Max(1, total));
            timerFill.color = remaining <= 15 ? new Color(.88f, .21f, .13f) : new Color(.10f, .65f, .45f);
            timer.color = remaining <= 15 ? timerFill.color : Ink;
        }

        void LateUpdate()
        {
            if (!owner) return;
            transform.position = head ? head.position + Vector3.up * .48f : owner.transform.position + Vector3.up * 2.05f;
            var camera = Camera.main;
            if (camera) transform.rotation = Quaternion.LookRotation(transform.position - camera.transform.position);
        }

        static RectTransform Rect(string name, Transform parent, Vector2 position, Vector2 size)
        {
            var r = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            r.SetParent(parent, false); r.anchoredPosition = position; r.sizeDelta = size;
            return r;
        }
        static TMP_Text Text(string name, Transform parent, TMP_FontAsset font, Vector2 position, Vector2 size, int fontSize)
        {
            var t = Rect(name, parent, position, size).gameObject.AddComponent<TextMeshProUGUI>();
            t.font = font; t.fontSize = fontSize; t.alignment = TextAlignmentOptions.Center;
            t.textWrappingMode = TextWrappingModes.Normal; t.raycastTarget = false;
            return t;
        }

        static Sprite Shape(int kind)
        {
            Sprite cached = kind == 0 ? rounded : kind == 1 ? circle : kind == 2 ? angryFace : clockFace;
            if (cached) return cached;
            const int n = 64;
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false);
            tex.name = "Customer bubble icon " + kind;
            tex.wrapMode = TextureWrapMode.Clamp;
            for (int y = 0; y < n; y++) for (int x = 0; x < n; x++)
            {
                float u = (x - 31.5f) / 30f, v = (y - 31.5f) / 30f;
                float radius = Mathf.Sqrt(u * u + v * v);
                bool opaque = kind == 0 ? Mathf.Pow(Mathf.Max(0, Mathf.Abs(u) - .65f), 2) + Mathf.Pow(Mathf.Max(0, Mathf.Abs(v) - .65f), 2) < .35f * .35f : radius < .96f;
                if (kind >= 2)
                {
                    opaque = radius > .82f && radius < .95f;
                    if (kind == 2)
                    {
                        opaque |= Mathf.Abs(v - (.20f + .45f * Mathf.Abs(u))) < .055f && Mathf.Abs(u) > .14f && Mathf.Abs(u) < .6f;
                        opaque |= Mathf.Abs(Mathf.Abs(u) - .34f) < .07f && Mathf.Abs(v - .10f) < .10f;
                        opaque |= Mathf.Abs(v - (-.27f - .35f * u * u)) < .055f && Mathf.Abs(u) < .46f;
                    }
                    else opaque |= Mathf.Abs(u) < .055f && v > -.04f && v < .59f || Mathf.Abs(v + .04f) < .055f && u > -.04f && u < .43f;
                }
                tex.SetPixel(x, y, opaque ? Color.white : Color.clear);
            }
            tex.Apply();
            var sprite = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(.5f, .5f), 64, 0, SpriteMeshType.FullRect, new Vector4(20, 20, 20, 20));
            if (kind == 0) rounded = sprite; else if (kind == 1) circle = sprite; else if (kind == 2) angryFace = sprite; else clockFace = sprite;
            return sprite;
        }
    }
}
