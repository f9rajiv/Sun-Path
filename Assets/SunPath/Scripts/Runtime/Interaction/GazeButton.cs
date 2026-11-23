// One menu button: an opaque rounded-look panel, a text label and a box collider on the
// "Gaze" layer. Pressed by the Cardboard button while gazed at, or by resting the gaze
// on it for 1.2 s (same as the web prototype). Built in code by HubMenu.
using TMPro;
using UnityEngine;

namespace SunPath
{
    public class GazeButton : GazeTarget
    {
        static readonly Color normal_color = new Color(0.10f, 0.12f, 0.18f);
        static readonly Color hover_color = new Color(0.22f, 0.27f, 0.40f);
        static readonly Color selected_color = new Color(0.95f, 0.62f, 0.20f);
        static readonly Color pressed_color = new Color(1.0f, 0.85f, 0.45f);

        System.Action click;
        System.Func<bool> is_selected;
        MeshRenderer background;
        TextMeshPro text;
        MaterialPropertyBlock block;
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

            var box = gameObject.AddComponent<BoxCollider>();
            box.size = new Vector3(size_m.x, size_m.y, 0.02f);
            box.isTrigger = true;

            text = WorldText.create(transform, "Label", size_m * new Vector2(0.9f, 0.8f), 0.5f, TextAlignmentOptions.Center);
            text.transform.localPosition = new Vector3(0f, 0f, -0.003f);   // just in front of the panel
            text.text = label;
            block = new MaterialPropertyBlock();
            apply_colors();
        }

        public void set_label(string label)
        {
            if (text != null) text.text = label;
        }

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
            block.SetColor("_Color", color);
            background.SetPropertyBlock(block);
            text.color = selected || pressed_flash > 0f ? new Color(0.08f, 0.06f, 0.04f) : Color.white;
        }
    }
}
