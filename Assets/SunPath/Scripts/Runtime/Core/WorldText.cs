// Helper for world-space TextMeshPro text (menu labels, toasts, landmark names).
// Text boxes are sized in metres; auto-sizing fits the text into the box, so no
// guessing of TMP point sizes is needed.
using TMPro;
using UnityEngine;

namespace SunPath
{
    public static class WorldText
    {
        public static TextMeshPro create(Transform parent, string name, Vector2 box_size_m, float max_font_size, TextAlignmentOptions alignment, bool wrap = true)
        {
            var holder = new GameObject(name, typeof(RectTransform));
            holder.transform.SetParent(parent, false);
            var text = holder.AddComponent<TextMeshPro>();
            text.rectTransform.sizeDelta = box_size_m;
            text.enableAutoSizing = true;
            text.fontSizeMin = 0.05f;
            text.fontSizeMax = max_font_size;
            text.alignment = alignment;
            text.textWrappingMode = wrap ? TextWrappingModes.Normal : TextWrappingModes.NoWrap;
            text.overflowMode = TextOverflowModes.Overflow;
            text.richText = true;
            text.color = Color.white;
            text.margin = Vector4.zero;
            return text;
        }
    }
}
