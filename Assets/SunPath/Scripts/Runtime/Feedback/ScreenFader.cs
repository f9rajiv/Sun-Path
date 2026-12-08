// A black quad just in front of the eyes, used to fade out and in while places switch
// (prevents a jarring jump and hides the frame where the new scene appears).
using System.Collections;
using UnityEngine;

namespace SunPath
{
    public class ScreenFader : MonoBehaviour
    {
        public Material overlay_material;    // M_Fader (SunPath/OverlayUnlit, ZTest Always, queue 4100)

        MeshRenderer quad;
        MaterialPropertyBlock block;
        float alpha;

        public float current_alpha => alpha;

        void Awake()
        {
            var holder = new GameObject("Fade quad");
            holder.transform.SetParent(transform, false);
            holder.transform.localPosition = new Vector3(0f, 0f, 0.15f);
            holder.AddComponent<MeshFilter>().sharedMesh = MeshShapes.quad(new Vector2(1f, 1f), "Fade quad");
            quad = holder.AddComponent<MeshRenderer>();
            quad.sharedMaterial = overlay_material;
            block = new MaterialPropertyBlock();
            set_alpha(0f);
        }

        public IEnumerator fade_to(float target, float seconds)
        {
            float start = alpha;
            float elapsed = 0f;
            while (elapsed < seconds)
            {
                elapsed += Time.unscaledDeltaTime;
                set_alpha(Mathf.Lerp(start, target, Mathf.Clamp01(elapsed / seconds)));
                yield return null;
            }
            set_alpha(target);
        }

        void set_alpha(float value)
        {
            alpha = value;
            block.SetColor("_Color", new Color(0f, 0f, 0f, value));
            quad.SetPropertyBlock(block);
            quad.enabled = value > 0.001f;
        }
    }
}
