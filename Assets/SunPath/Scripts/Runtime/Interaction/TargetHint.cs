// An orange arrow just below the centre of the view that points toward a sky direction
// (the sun after a preset) until the student looks there. Replaces the web prototype's
// camera turn: in a headset the app must never rotate the student's view.
using UnityEngine;

namespace SunPath
{
    public class TargetHint : MonoBehaviour
    {
        public Transform head;
        public Material overlay_material;        // M_Overlay
        public float distance_m = 1.3f;
        public float drop_m = 0.22f;              // below the centre of the view
        public float found_angle_degrees = 18f;   // hide once the target is this close to the gaze
        public float timeout_seconds = 10f;

        Transform arrow;
        MaterialPropertyBlock block;
        Vector3 target_direction;
        float remaining_seconds;

        void Start()
        {
            var holder = new GameObject("Arrow");
            holder.transform.SetParent(transform, false);
            holder.AddComponent<MeshFilter>().sharedMesh = MeshShapes.arrow();
            var renderer = holder.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = overlay_material;
            block = new MaterialPropertyBlock();
            block.SetColor("_Color", new Color(1f, 0.62f, 0.2f, 0.95f));
            renderer.SetPropertyBlock(block);
            arrow = holder.transform;
            arrow.localScale = Vector3.one * 0.09f;
            holder.SetActive(false);
        }

        public void point_to(float azimuth_degrees, float elevation_degrees)
        {
            target_direction = SunPosition.direction(azimuth_degrees, elevation_degrees);
            remaining_seconds = timeout_seconds;
        }

        public void clear()
        {
            remaining_seconds = 0f;
        }

        void LateUpdate()
        {
            if (arrow == null || head == null) return;
            remaining_seconds -= Time.unscaledDeltaTime;
            bool found = Vector3.Angle(head.forward, target_direction) < found_angle_degrees;
            if (remaining_seconds <= 0f || found)
            {
                remaining_seconds = 0f;
                if (arrow.gameObject.activeSelf) arrow.gameObject.SetActive(false);
                return;
            }
            if (!arrow.gameObject.activeSelf) arrow.gameObject.SetActive(true);
            Vector3 local = head.InverseTransformDirection(target_direction);
            float angle = Mathf.Atan2(local.y, local.x) * Mathf.Rad2Deg;
            arrow.position = head.position + head.forward * distance_m - head.up * drop_m;
            arrow.rotation = head.rotation * Quaternion.Euler(0f, 0f, angle);
        }
    }
}
