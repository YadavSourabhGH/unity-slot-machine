using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace PocketArcade
{
    public static class UIFactory
    {
        public static readonly Color Ink = Hex("#10152B");
        public static readonly Color Panel = Hex("#202744");
        public static readonly Color Muted = Hex("#AFB9D4");
        public static readonly Color Paper = Hex("#F0F1E8");
        public static readonly Color Gold = Hex("#FFD16A");
        private static Font font;

        public static Color Hex(string value)
        {
            ColorUtility.TryParseHtmlString(value, out var color);
            return color;
        }

        public static RectTransform Rect(string name, Transform parent, float x, float y, float w, float h)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = new Vector2(x, -y);
            rect.sizeDelta = new Vector2(w, h);
            return rect;
        }

        public static Image Image(string name, Transform parent, float x, float y, float w, float h, Color color, Sprite sprite = null)
        {
            var image = Rect(name, parent, x, y, w, h).gameObject.AddComponent<Image>();
            image.color = color;
            image.sprite = sprite;
            image.raycastTarget = false;
            return image;
        }

        public static Text Label(string name, Transform parent, string value, float x, float y, float w, float h,
            int size = 22, Color? color = null, TextAnchor alignment = TextAnchor.MiddleLeft, bool bold = false)
        {
            if (font == null) font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var text = Rect(name, parent, x, y, w, h).gameObject.AddComponent<Text>();
            text.font = font;
            text.text = value;
            text.fontSize = size;
            text.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
            text.color = color ?? Paper;
            text.alignment = alignment;
            text.raycastTarget = false;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Truncate;
            return text;
        }

        public static Button Button(string name, Transform parent, string text, float x, float y, float w, float h,
            UnityAction clicked, bool primary = false)
        {
            var image = Image(name, parent, x, y, w, h, primary ? Gold : Panel);
            image.raycastTarget = true;
            var button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            var colors = button.colors;
            colors.highlightedColor = Hex("#DDE6FF");
            colors.selectedColor = Hex("#CBD6FF");
            colors.pressedColor = Hex("#A1AECF");
            colors.disabledColor = Hex("#60677C");
            button.colors = colors;
            button.onClick.AddListener(clicked);
            Label("Label", image.transform, text, 6, 0, w - 12, h, primary ? 27 : 20,
                primary ? Ink : Paper, TextAnchor.MiddleCenter, true);
            return button;
        }
    }
}
