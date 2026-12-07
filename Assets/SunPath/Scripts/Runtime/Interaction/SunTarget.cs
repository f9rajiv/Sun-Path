// "Carry the sun": gaze at the sun, hold the Cardboard button and move your head along
// the sun's path; the clock follows. A sphere collider (on the Gaze layer) is kept at the
// sun's position in the sky every frame.
using UnityEngine;

namespace SunPath
{
    [RequireComponent(typeof(SphereCollider))]
    public class SunTarget : GazeTarget
    {
        public SkyController sky;
        public Toast toast;
        public float distance_m = 850f;
        public float grab_radius_degrees = 3f;
        public float search_window_minutes = 240f;

        bool carrying;
        SphereCollider sphere;

        void Awake()
        {
            sphere = GetComponent<SphereCollider>();
            sphere.isTrigger = true;
            gameObject.layer = LayerMask.NameToLayer("Gaze");
        }

        void LateUpdate()
        {
            if (sky == null || !sky.has_place) return;
            transform.position = sky.sun_direction * distance_m;
            sphere.radius = distance_m * Mathf.Tan(grab_radius_degrees * Mathf.Deg2Rad);
            // Only grabbable while visible in the sky (or while already being carried).
            sphere.enabled = carrying || sky.current_sun.elevation_degrees > -3f;
        }

        public override void on_press()
        {
            carrying = sky != null && sky.has_place;
        }

        public override void on_hold(Vector3 gaze_direction)
        {
            if (!carrying) return;
            AppState state = AppState.get();
            if (state == null) return;
            SunPosition.Place place = sky.location.place();
            int day = state.day_of_year;
            float best_minutes = state.local_minutes;
            float best_alignment = -2f;
            // Coarse search along today's path near the current time, then refine.
            for (float offset = -search_window_minutes; offset <= search_window_minutes; offset += 2f)
            {
                float minutes = Mathf.Clamp(state.local_minutes + offset, 0f, 1439.5f);
                float alignment = alignment_at(place, day, minutes, gaze_direction);
                if (alignment > best_alignment) { best_alignment = alignment; best_minutes = minutes; }
            }
            float coarse = best_minutes;
            for (float offset = -2f; offset <= 2f; offset += 0.25f)
            {
                float minutes = Mathf.Clamp(coarse + offset, 0f, 1439.5f);
                float alignment = alignment_at(place, day, minutes, gaze_direction);
                if (alignment > best_alignment) { best_alignment = alignment; best_minutes = minutes; }
            }
            state.set_time(day, best_minutes);
        }

        static float alignment_at(SunPosition.Place place, int day, float minutes, Vector3 gaze_direction)
        {
            SunPosition.SunSky sun = SunPosition.solar_position(place, day, minutes);
            return Vector3.Dot(SunPosition.direction(sun.azimuth_degrees, sun.elevation_degrees), gaze_direction);
        }

        public override void on_release()
        {
            if (!carrying) return;
            carrying = false;
            AppState state = AppState.get();
            if (toast != null && state != null)
            {
                SunPosition.SunSky sun = sky.current_sun;
                toast.show(Localization.format("toast.carry", SunTimes.clock(state.local_minutes), Localization.number(sun.elevation_degrees), Localization.compass_phrase(sun.azimuth_degrees)));
            }
        }
    }
}
