// Short messages ("Sunrise 06:37, in the ESE (111°)") floating 1.8 m in front of the
// student, a little below the centre of the view, gently following the head, fading out.
using TMPro;
using UnityEngine;

namespace SunPath
{
    public class Toast : MonoBehaviour
    {
        public Transform head;
        public Material background_material;    // M_ToastPanel (SunPath/OverlayUnlit, ZTest LEqual, queue 3000)
        public float distance_m = 1.8f;
        public float below_centre_degrees = 12f;
        public Vector2 box_size_m = new Vector2(1.1f, 0.24f);

        TextMeshPro text;
        MeshRenderer background;
        MaterialPropertyBlock block;
        float remaining_seconds;
        float total_seconds = 1f;

        public string current_message => text != null ? text.text : "";
        public bool is_showing => remaining_seconds > 0f;

        void Awake()
        {
            var panel = new GameObject("Background");
            panel.transform.SetParent(transform, false);
            panel.transform.localPosition = new Vector3(0f, 0f, 0.004f);
            panel.AddComponent<MeshFilter>().sharedMesh = MeshShapes.quad(box_size_m + new Vector2(0.06f, 0.05f), "Toast panel");
            background = panel.AddComponent<MeshRenderer>();
            background.sharedMaterial = background_material;
            block = new MaterialPropertyBlock();
            text = WorldText.create(transform, "Text", box_size_m, 0.45f, TextAlignmentOptions.Center);
            set_alpha(0f);
        }

        public void show(string message, float seconds = 4f)
        {
            text.text = message;
            total_seconds = Mathf.Max(seconds, 0.5f);
            remaining_seconds = total_seconds;
            Debug.Log("SUNPATH_TOAST " + message.Replace("\n", " | "));
            if (head != null) place(1f);
        }

        void LateUpdate()
        {
            if (remaining_seconds <= 0f) return;
            remaining_seconds -= Time.unscaledDeltaTime;
            float fade_in = Mathf.Clamp01((total_seconds - remaining_seconds) / 0.2f);
            float fade_out = Mathf.Clamp01(remaining_seconds / 0.6f);
            set_alpha(Mathf.Min(fade_in, fade_out));
            if (head != null) place(1f - Mathf.Exp(-4f * Time.unscaledDeltaTime));
        }

        void place(float follow)
        {
            Quaternion look = head.rotation * Quaternion.Euler(below_centre_degrees, 0f, 0f);
            Vector3 target = head.position + look * Vector3.forward * distance_m;
            transform.position = Vector3.Lerp(transform.position, target, follow);
            transform.rotation = Quaternion.LookRotation(transform.position - head.position, head.up);
        }

        void set_alpha(float alpha)
        {
            if (text != null) text.alpha = alpha;
            if (background != null)
            {
                block.SetColor("_Color", new Color(0.05f, 0.06f, 0.10f, 0.82f * alpha));
                background.SetPropertyBlock(block);
                background.enabled = alpha > 0.001f;
            }
        }
    }
}
