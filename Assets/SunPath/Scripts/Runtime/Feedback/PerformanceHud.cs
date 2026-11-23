// Frame rate, draw calls and triangles, for the optimisation work (course Part 4).
// Development builds and the Editor only (the profiler counters exist only there).
// Shows a small line of text low in the view (the person testing the phone reads it out)
// and writes a SUNPATH_PERF line to the log every few seconds. TourRunner reads the
// counters below for its end-of-tour summary.
using TMPro;
using Unity.Profiling;
using UnityEngine;

namespace SunPath
{
    public class PerformanceHud : MonoBehaviour
    {
        public Transform head;
        public bool show_text = true;
        public float log_every_seconds = 2f;

        ProfilerRecorder draw_calls;
        ProfilerRecorder triangles;
        ProfilerRecorder set_pass_calls;
        TextMeshPro text;
        float frame_seconds_sum;
        int frame_count;
        float log_timer;

        public float last_fps { get; private set; }
        public float last_frame_ms { get; private set; }
        public long last_draw_calls => draw_calls.Valid ? draw_calls.LastValue : -1;
        public long last_triangles => triangles.Valid ? triangles.LastValue : -1;

        void OnEnable()
        {
            if (!Debug.isDebugBuild) { enabled = false; return; }
            draw_calls = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Draw Calls Count");
            triangles = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Triangles Count");
            set_pass_calls = ProfilerRecorder.StartNew(ProfilerCategory.Render, "SetPass Calls Count");
        }

        void OnDisable()
        {
            if (draw_calls.Valid) draw_calls.Dispose();
            if (triangles.Valid) triangles.Dispose();
            if (set_pass_calls.Valid) set_pass_calls.Dispose();
        }

        void Start()
        {
            if (!show_text || head == null) return;
            text = WorldText.create(transform, "Perf text", new Vector2(0.8f, 0.05f), 0.3f, TextAlignmentOptions.Center, wrap: false);
            text.color = new Color(0.7f, 1f, 0.7f, 0.9f);
        }

        void Update()
        {
            frame_seconds_sum += Time.unscaledDeltaTime;
            frame_count++;
            log_timer += Time.unscaledDeltaTime;
            if (log_timer < log_every_seconds) return;

            last_frame_ms = frame_seconds_sum / Mathf.Max(frame_count, 1) * 1000f;
            last_fps = 1000f / Mathf.Max(last_frame_ms, 0.01f);
            string counters = draw_calls.Valid
                ? " draw_calls=" + draw_calls.LastValue + " set_pass=" + set_pass_calls.LastValue + " triangles=" + triangles.LastValue
                : "";
            AppState state = AppState.get();
            Debug.Log("SUNPATH_PERF place=" + (state != null ? state.place_key : "?") + " fps=" + last_fps.ToString("0.0") + " frame_ms=" + last_frame_ms.ToString("0.00") + counters);
            if (text != null) text.text = last_fps.ToString("0") + " fps  " + last_frame_ms.ToString("0.0") + " ms" + (draw_calls.Valid ? "  " + draw_calls.LastValue + " draws  " + (triangles.LastValue / 1000f).ToString("0.0") + "k tris" : "");
            frame_seconds_sum = 0f;
            frame_count = 0;
            log_timer = 0f;
        }

        void LateUpdate()
        {
            if (text == null || head == null) return;
            Quaternion look = head.rotation * Quaternion.Euler(25f, 0f, 0f);
            text.transform.position = head.position + look * Vector3.forward * 1.6f;
            text.transform.rotation = Quaternion.LookRotation(text.transform.position - head.position, head.up);
        }
    }
}
