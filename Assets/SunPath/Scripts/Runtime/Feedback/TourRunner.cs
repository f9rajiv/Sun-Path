// Performance tour for testing on a phone (development builds and the Editor).
// Started by a person from the menu: Settings › Performance tour. Visits every place,
// runs every time preset, measures the frame rate, and at the end shows one line per
// place on a toast for the person to read out (or photograph):
//     oulu  59.6 fps avg · 54.2 worst · 23 draws · 41.0k tris
// "worst" is the slowest one-second window. The same lines go to the log as SUNPATH_TOUR.
// Budget (Phase 8): avg ≥ 55 fps, worst ≥ 45 fps, ≤ 80 draw calls, ≤ 150k triangles.
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace SunPath
{
    public class TourRunner : MonoBehaviour
    {
        public PlaceLoader place_loader;
        public TimeController time_controller;
        public PerformanceHud performance;
        public Toast toast;
        public float seconds_per_view = 4f;
        public float settle_seconds = 1f;         // ignored after each change (loading, fading)

        public bool is_running { get; private set; }
        public string last_summary { get; private set; } = "";

        public static bool available => Debug.isDebugBuild || Application.isEditor;

        public void start_tour()
        {
            if (is_running || !available) return;
            StartCoroutine(tour());
        }

        IEnumerator tour()
        {
            is_running = true;
            Debug.Log("SUNPATH_TOUR start");
            var lines = new List<string>();
            foreach (string key in PlaceCatalog.keys)
            {
                place_loader.switch_to(key);
                yield return new WaitUntil(() => !place_loader.is_busy && place_loader.loaded_key == key);
                var measure = new Measurement();
                yield return view(measure, null);
                yield return view(measure, time_controller.sunrise);
                yield return view(measure, time_controller.midday);
                yield return view(measure, time_controller.sunset);
                yield return view(measure, time_controller.night);
                string line = key + "  " + measure.average_fps.ToString("0.0") + " fps avg · " + measure.worst_fps.ToString("0.0") + " worst";
                if (performance != null && performance.last_draw_calls >= 0)
                    line += " · " + performance.last_draw_calls + " draws · " + (performance.last_triangles / 1000f).ToString("0.0") + "k tris";
                Debug.Log("SUNPATH_TOUR " + line);
                lines.Add(line);
            }
            last_summary = string.Join("\n", lines);
            Debug.Log("SUNPATH_TOUR_DONE");
            if (toast != null) toast.show("Performance tour\n" + last_summary, 40f);
            is_running = false;
        }

        IEnumerator view(Measurement measure, System.Action preset)
        {
            preset?.Invoke();
            float settle_until = Time.realtimeSinceStartup + settle_seconds;
            while (Time.realtimeSinceStartup < settle_until) yield return null;
            float end = Time.realtimeSinceStartup + seconds_per_view;
            while (Time.realtimeSinceStartup < end)
            {
                yield return null;
                measure.add(Time.unscaledDeltaTime);
            }
        }

        class Measurement
        {
            float total_seconds;
            int total_frames;
            float window_seconds;
            int window_frames;
            float worst_window_fps = float.MaxValue;

            public float average_fps => total_seconds > 0f ? total_frames / total_seconds : 0f;
            public float worst_fps => worst_window_fps == float.MaxValue ? average_fps : worst_window_fps;

            public void add(float frame_seconds)
            {
                total_seconds += frame_seconds;
                total_frames++;
                window_seconds += frame_seconds;
                window_frames++;
                if (window_seconds >= 1f)
                {
                    worst_window_fps = Mathf.Min(worst_window_fps, window_frames / window_seconds);
                    window_seconds = 0f;
                    window_frames = 0;
                }
            }
        }
    }
}
