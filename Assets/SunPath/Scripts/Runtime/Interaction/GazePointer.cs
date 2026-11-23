// Gaze + one button. Every frame: a ray from the centre of the view against the "Gaze"
// layer; the hit GazeTarget gets enter/stay/exit, the Cardboard button gives press/hold/
// release, and resting the gaze on a button for its dwell time also presses it.
// Draws a small ring (reticle) in the middle of the view that grows over targets.
// Lives on the Main Camera.
using UnityEngine;

namespace SunPath
{
    public class GazePointer : MonoBehaviour
    {
        public Material reticle_material;           // M_Overlay (SunPath/OverlayUnlit, ZTest Always)
        public float max_distance_m = 1200f;
        public float reticle_distance_m = 1.2f;

        GazeTarget current;
        GazeTarget pressed;
        float dwell_seconds;
        bool dwell_fired;
        int gaze_mask;
        Transform reticle;
        MaterialPropertyBlock reticle_block;

        public GazeTarget current_target => current;

        void Start()
        {
            gaze_mask = LayerMask.GetMask("Gaze");
            if (gaze_mask == 0) Debug.LogError("SUNPATH: layer 'Gaze' is missing (Phase 2: unity command settings.tags_layers set).");
            build_reticle();
        }

        void build_reticle()
        {
            var holder = new GameObject("Reticle");
            holder.transform.SetParent(transform, false);
            holder.transform.localPosition = new Vector3(0f, 0f, reticle_distance_m);
            holder.AddComponent<MeshFilter>().sharedMesh = MeshShapes.ring(0.006f, 0.0095f, 32, "Reticle");
            var renderer = holder.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = reticle_material;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            reticle = holder.transform;
            reticle_block = new MaterialPropertyBlock();
        }

        void Update()
        {
            // Menu buttons and the sun target move every frame; make their colliders current.
            Physics.SyncTransforms();
            var ray = new Ray(transform.position, transform.forward);
            GazeTarget hit_target = null;
            if (Physics.Raycast(ray, out RaycastHit hit, max_distance_m, gaze_mask, QueryTriggerInteraction.Collide))
            {
                hit_target = hit.collider.GetComponentInParent<GazeTarget>();
            }

            if (hit_target != current)
            {
                if (current != null) current.on_gaze_exit();
                current = hit_target;
                dwell_seconds = 0f;
                dwell_fired = false;
                if (current != null) current.on_gaze_enter();
            }

            if (current != null)
            {
                dwell_seconds += Time.unscaledDeltaTime;
                current.on_gaze_stay(dwell_seconds);
                bool can_dwell = current.dwell_click_seconds > 0f && pressed == null;
                if (can_dwell && !dwell_fired && dwell_seconds >= current.dwell_click_seconds)
                {
                    dwell_fired = true;
                    current.on_press();
                    current.on_release();
                }
            }

            if (CardboardInput.pressed_this_frame)
            {
                pressed = current;
                dwell_fired = true;   // a real press replaces the dwell click
                if (pressed != null) pressed.on_press();
            }
            if (pressed != null && CardboardInput.held) pressed.on_hold(ray.direction);
            if (CardboardInput.released_this_frame)
            {
                if (pressed != null) pressed.on_release();
                pressed = null;
            }

            update_reticle();
        }

        void update_reticle()
        {
            if (reticle == null) return;
            float dwell_progress = current != null && current.dwell_click_seconds > 0f && !dwell_fired
                ? Mathf.Clamp01(dwell_seconds / current.dwell_click_seconds) : 0f;
            float scale = current != null ? 1.6f + dwell_progress * 1.2f : 1f;
            reticle.localScale = Vector3.one * scale;
            Color color = current != null ? Color.Lerp(new Color(1f, 0.85f, 0.45f, 0.95f), new Color(1f, 0.55f, 0.15f, 1f), dwell_progress) : new Color(1f, 1f, 1f, 0.8f);
            reticle_block.SetColor("_Color", color);
            reticle.GetComponent<MeshRenderer>().SetPropertyBlock(reticle_block);
        }
    }
}
