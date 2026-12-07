// The one place that holds what the student has chosen: date, clock time, place and
// the two display toggles. Lives in the Core scene. Everything else reads it.
//
// Screen calibration (Settings › Calibrate screen) leaves the Core scene for the fork's
// ruler scenes; their "Done" button loads Core again from scratch. remember_for_return()
// keeps the student's choices in a static field so the new Core starts where they left.
using UnityEngine;

namespace SunPath
{
    [DefaultExecutionOrder(-100)]
    public class AppState : MonoBehaviour
    {
        struct Snapshot
        {
            public int day_of_year;
            public float local_minutes;
            public string place_key;
            public bool show_labels;
            public bool show_sun_path;
        }

        static AppState cached;
        static Snapshot? pending_return;

        [Range(1, 365)] public int day_of_year = 172;          // 21 June
        [Range(0f, 1439.9f)] public float local_minutes = 720f; // 12:00 local time
        public string place_key = "oulu";                        // the first place opened at start
        public bool show_labels = true;
        public bool show_sun_path = true;

        // True in the Core scene that was loaded by the ruler scenes after a recalibration.
        public static bool returned_from_calibration { get; private set; }

        // True while the information card is open (Phase 7b). The landmark labels and the sun
        // path are transparent and drawn in a later queue than the card, so they would otherwise
        // be painted straight across the text the student is reading.
        public static bool card_is_open;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void clear_statics()
        {
            cached = null;
            pending_return = null;
            returned_from_calibration = false;
            card_is_open = false;
        }

        // Works in Play mode and in edit mode (tests, the CLI), where Awake has not run.
        public static AppState get()
        {
            if (cached == null) cached = FindFirstObjectByType<AppState>();
            return cached;
        }

        void Awake()
        {
            cached = this;
            returned_from_calibration = pending_return.HasValue;
            if (pending_return.HasValue)
            {
                Snapshot saved = pending_return.Value;
                day_of_year = saved.day_of_year;
                local_minutes = saved.local_minutes;
                place_key = saved.place_key;
                show_labels = saved.show_labels;
                show_sun_path = saved.show_sun_path;
                pending_return = null;
            }
        }

        void OnDestroy()
        {
            if (cached == this) cached = null;
        }

        public void remember_for_return()
        {
            pending_return = new Snapshot
            {
                day_of_year = day_of_year,
                local_minutes = local_minutes,
                place_key = place_key,
                show_labels = show_labels,
                show_sun_path = show_sun_path,
            };
        }

        // Sets date and time; minutes outside 0..1440 move the date (e.g. solar midnight).
        public void set_time(int day, float minutes)
        {
            while (minutes < 0f) { minutes += 1440f; day -= 1; }
            while (minutes >= 1440f) { minutes -= 1440f; day += 1; }
            if (day < 1) day += 365;
            if (day > 365) day -= 365;
            day_of_year = day;
            local_minutes = minutes;
        }
    }
}
