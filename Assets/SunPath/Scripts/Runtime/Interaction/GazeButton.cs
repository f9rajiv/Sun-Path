// One menu button: an opaque rounded-look panel, a text label and a box collider on the
// "Gaze" layer. Pressed by the Cardboard button while gazed at, or by resting the gaze
// on it for 1.2 s (same as the web prototype). Built in code by HubMenu.
using TMPro;
using UnityEngine;

namespace SunPath
{
    public class GazeButton : GazeTarget
    {
        // Dark glass: a translucent fill with a thin light border, brighter while gazed at,
        // warm and opaque for the place you are standing in (see SunPath/UnlitColor).
        static readonly Color normal_color = new Color(0.07f, 0.09f, 0.14f, 0.86f);
        static readonly Color hover_color = new Color(0.18f, 0.23f, 0.35f, 0.94f);
        static readonly Color selected_color = new Color(0.95f, 0.62f, 0.20f, 1f);
        static readonly Color pressed_color = new Color(1.0f, 0.85f, 0.45f, 1f);

        static readonly Color normal_border = new Color(0.78f, 0.84f, 1.0f, 0.22f);
        static readonly Color hover_border = new Color(1.0f, 0.88f, 0.60f, 0.85f);
        static readonly Color selected_border = new Color(1.0f, 0.80f, 0.45f, 0.95f);

        System.Action click;
        System.Func<bool> is_selected;
        MeshRenderer background;
        TextMeshPro text;
        MaterialPropertyBlock block;
        Vector2 panel_size;
        bool hovered;
        float pressed_flash;

        public override float dwell_click_seconds => 1.2f;

        public void build(string label, Vector2 size_m, Material panel_material, System.Action on_click, System.Func<bool> selected = null)
        {
            click = on_click;
            is_selected = selected;
            gameObject.layer = LayerMask.NameToLayer("Gaze");

            var panel = new GameObject("Panel");
            panel.transform.SetParent(transform, false);
            panel.AddComponent<MeshFilter>().sharedMesh = MeshShapes.quad(size_m, "Button panel");
            background = panel.AddComponent<MeshRenderer>();
            background.sharedMaterial = panel_material;
            background.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            panel_size = size_m;

            var box = gameObject.AddComponent<BoxCollider>();
            box.size = new Vector3(size_m.x, size_m.y, 0.02f);
            box.isTrigger = true;

            // One size for every button: auto-sizing fitted each label to its own box, so "Oulu"
            // came out twice the size of "Mexico City" and the row looked ragged. The range is
            // narrow, so only the longest labels shrink a little.
            text = WorldText.create(transform, "Label", size_m * new Vector2(0.9f, 0.82f), 0.26f, TextAlignmentOptions.Center);
            text.fontSizeMin = 0.15f;
            text.transform.localPosition = new Vector3(0f, 0f, -0.003f);   // just in front of the panel
            text.text = label;
            block = new MaterialPropertyBlock();
            apply_colors();
        }

        public void set_label(string label)
        {
            if (text != null) text.text = label;
        }

        // What the button says right now (used by the tests; the text component itself lives in
        // TextMeshPro, which the PlayMode test assembly does not reference).
        public string label_shown => text != null ? text.text : "";

        public override void on_gaze_enter() { hovered = true; }
        public override void on_gaze_exit() { hovered = false; }

        public override void on_press()
        {
            pressed_flash = 0.15f;
            click?.Invoke();
        }

        void Update()
        {
            if (pressed_flash > 0f) pressed_flash -= Time.unscaledDeltaTime;
            apply_colors();
        }

        void apply_colors()
        {
            if (background == null) return;
            bool selected = is_selected != null && is_selected();
            Color color = pressed_flash > 0f ? pressed_color : selected ? selected_color : hovered ? hover_color : normal_color;
            Color border = pressed_flash > 0f || selected ? selected_border : hovered ? hover_border : normal_border;
            block.SetColor("_Color", color);
            block.SetColor("_border_color", border);
            block.SetVector("_size", new Vector4(panel_size.x, panel_size.y, 0f, 0f));
            background.SetPropertyBlock(block);
            text.color = selected || pressed_flash > 0f ? new Color(0.08f, 0.06f, 0.04f) : Color.white;
        }
    }
}
