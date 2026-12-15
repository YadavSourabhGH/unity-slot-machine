using UnityEngine;
using UnityEngine.UI;

namespace LuckyReels
{
    internal static class SlotUi
    {
        public static readonly Color Ink = FromHex("#101427");
        public static readonly Color Cabinet = FromHex("#20243C");
        public static readonly Color Gold = FromHex("#F8C665");
        public static readonly Color Muted = FromHex("#AAAFC8");
        public static readonly Color Cream = FromHex("#FFF7DF");
        public static readonly Color Recess = FromHex("#101323");

        private static Font font;

        public static RectTransform Box(Transform parent, string name, Vector2 position,
            Vector2 size, Color color)
        {
            var item = new GameObject(name, typeof(RectTransform), typeof(Image));
            item.transform.SetParent(parent, false);
            var rect = item.GetComponent<RectTransform>();
            rect.sizeDelta = size;
            rect.anchoredPosition = position;
            item.GetComponent<Image>().color = color;
            return rect;
        }

        public static Text Label(Transform parent, string name, string value, Vector2 position,
            Vector2 size, int fontSize, Color color, FontStyle style = FontStyle.Normal)
        {
            var item = new GameObject(name, typeof(RectTransform), typeof(Text));
            item.transform.SetParent(parent, false);
            var rect = item.GetComponent<RectTransform>();
            rect.sizeDelta = size;
            rect.anchoredPosition = position;
            var label = item.GetComponent<Text>();
            if (font == null)
                font = Resources.GetBuiltinResource<Font>("Arial.ttf");
            label.font = font;
            label.text = value;
            label.fontSize = fontSize;
            label.fontStyle = style;
            label.color = color;
            label.alignment = TextAnchor.MiddleCenter;
            label.raycastTarget = false;
            return label;
        }

        public static Button Action(Transform parent, string name, string title, Vector2 position,
            Vector2 size, Color color)
        {
            var rect = Box(parent, name, position, size, color);
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = rect.GetComponent<Image>();
            var colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1f, 1f, 1f, .85f);
            colors.pressedColor = new Color(.74f, .74f, .74f, 1f);
            colors.disabledColor = new Color(.48f, .48f, .48f, 1f);
            button.colors = colors;
            Label(rect, "Caption", title, Vector2.zero, size, 23, Ink, FontStyle.Bold);
            return button;
        }

        public static Color FromHex(string hex)
        {
            ColorUtility.TryParseHtmlString(hex, out Color color);
            return color;
        }
    }
}
