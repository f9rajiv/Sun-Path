// The menu at the student's feet: look down (below -20°) and it appears 40° below the
// horizon, in the direction you were facing. It follows your heading while you look
// around, and stays put while you look down at it, so buttons can be aimed at.
//
// Main page                                                     Settings page (screen calibration)
//   [ place · latitude   date · time zone   sun ]               [ SCREEN CALIBRATION  X … dpi · Y … dpi ]
//   [ Sunrise ][ Midday ][ Sunset ][ Night ][ Season › ]        [ Calibrate screen ][ DPI: calibrated ][ Scan viewer QR ]
//   [ Oulu ][ Helsinki ][ Everest ][ Mexico City ][ Chennai ]   [ Reset calibration ][ Performance tour ][ ‹ Back ]
//   [ Labels: on ][ Sun path: on ][ Recenter ][ Settings › ]
//
// No sub-menus for places: Chennai is a single collage place (see PlaceCatalog).
// The Settings page is the in-app configuration of the Cardboard calibration fork:
//   Calibrate screen   opens the fork's two ruler scenes (X DPI, Y DPI) and comes back to the
//                      same place, date and time (two presses: the first one asks to confirm).
//   DPI                switches between the calibrated DPI and the phone's own DPI (remembered).
//   Scan viewer QR     the Cardboard viewer profile (lenses), as the gear icon does.
//   Reset calibration  forgets the saved DPI; the rulers open at the next start (two presses).
//   Performance tour   development builds only (TourRunner).
using System.Collections;
using TMPro;
using UnityEngine;

namespace SunPath
{
    public class HubMenu : MonoBehaviour
    {
        public Transform head;
        public TimeController time_controller;
        public PlaceLoader place_loader;
        public SkyController sky;
        public TourRunner tour_runner;
        public Material panel_material;          // M_UiPanel (SunPath/UnlitColor)

        public float distance_m = 1.4f;
        public float elevation_degrees = -40f;
        public float show_below_degrees = -20f;
        public float hide_above_degrees = -12f;
        public float button_width_m = 0.19f;
        public float button_height_m = 0.07f;
        public float column_spacing_m = 0.205f;
        public float row_spacing_m = 0.085f;
        public float confirm_seconds = 5f;
        public float leave_vr_delay_seconds = 2.5f;

        Transform content;
        Transform main_page;
        Transform settings_page;
        TextMeshPro status_text;
        GazeButton labels_button, sun_path_button, dpi_button, calibrate_button, reset_button, season_button;
        float hub_azimuth;
        bool visible;
        bool settings_open;
        float status_timer;
        float calibrate_armed_until;
        float reset_armed_until;
        bool leaving_for_rulers;

        public bool is_settings_open => settings_open;

        void Start()
        {
            build();
            if (head != null) SunPosition.to_azimuth_elevation(head.forward, out hub_azimuth, out _);
            set_visible(false);
        }

        void build()
        {
            content = new GameObject("Content").transform;
            content.SetParent(transform, false);
            main_page = new GameObject("Main page").transform;
            main_page.SetParent(content, false);
            settings_page = new GameObject("Settings page").transform;
            settings_page.SetParent(content, false);

            // Status panel above the buttons (shared by both pages).
            var status = new GameObject("Status");
            status.transform.SetParent(content, false);
            status.transform.localPosition = new Vector3(0f, row_spacing_m * 1.35f, 0f);
            Vector2 status_size = new Vector2(column_spacing_m * 5f, button_height_m * 1.7f);
            status.AddComponent<MeshFilter>().sharedMesh = MeshShapes.quad(status_size, "Status panel");
            var status_panel = status.AddComponent<MeshRenderer>();
            status_panel.sharedMaterial = panel_material;
            var block = new MaterialPropertyBlock();
            block.SetColor("_Color", new Color(0.05f, 0.06f, 0.10f, 0.92f));
            block.SetColor("_border_color", new Color(0.78f, 0.84f, 1.0f, 0.18f));
            block.SetVector("_size", new Vector4(status_size.x, status_size.y, 0f, 0f));
            status_panel.SetPropertyBlock(block);
            status_text = WorldText.create(status.transform, "Status text", status_size * new Vector2(0.94f, 0.8f), 0.5f, TextAlignmentOptions.MidlineLeft);
            status_text.transform.localPosition = new Vector3(0f, 0f, -0.003f);

            // ---- Main page
            GazeButton[] times = add_row(main_page, 0, new (string, System.Action, System.Func<bool>)[]
            {
                ("Sunrise", () => time_controller.sunrise(), null),
                ("Midday", () => time_controller.midday(), null),
                ("Sunset", () => time_controller.sunset(), null),
                ("Night", () => time_controller.night(), null),
                ("Season ›", () => time_controller.next_season(), null),
            });
            season_button = times[4];   // its label is kept up to date in update_status()
            add_place_row(main_page, 1);
            GazeButton[] toggles = add_row(main_page, 2, new (string, System.Action, System.Func<bool>)[]
            {
                ("Labels: on", () => toggle_labels(), null),
                ("Sun path: on", () => toggle_sun_path(), null),
                ("Recenter", () => StartCoroutine(recenter()), null),
                ("Settings ›", () => show_settings(true), null),
            });
            labels_button = toggles[0];
            sun_path_button = toggles[1];
            AppState state = AppState.get();
            if (state != null)
            {
                labels_button.set_label(state.show_labels ? "Labels: on" : "Labels: off");
                sun_path_button.set_label(state.show_sun_path ? "Sun path: on" : "Sun path: off");
            }

            // ---- Settings page (screen calibration of the Cardboard fork)
            GazeButton[] calibration = add_row(settings_page, 0, new (string, System.Action, System.Func<bool>)[]
            {
                ("Calibrate screen", () => press_calibrate(), null),
                ("DPI: calibrated", () => toggle_dpi(), null),
                ("Scan viewer QR", () => PlatformHooks.scan_viewer?.Invoke(), null),
            });
            calibrate_button = calibration[0];
            dpi_button = calibration[1];
            GazeButton[] more = add_row(settings_page, 1, new (string, System.Action, System.Func<bool>)[]
            {
                ("Reset calibration", () => press_reset(), null),
                ("Performance tour", () => start_tour(), null),
                ("‹ Back", () => show_settings(false), null),
            });
            reset_button = more[0];
            if (!TourRunner.available || tour_runner == null) more[1].gameObject.SetActive(false);
            if (PlatformHooks.get_dpi_scaling != null) dpi_button.set_label(PlatformHooks.get_dpi_scaling() ? "DPI: calibrated" : "DPI: original");
            if (PlatformHooks.open_calibration == null) calibrate_button.gameObject.SetActive(false);
            if (PlatformHooks.set_dpi_scaling == null) dpi_button.gameObject.SetActive(false);
            if (PlatformHooks.scan_viewer == null) calibration[2].gameObject.SetActive(false);
            if (PlatformHooks.reset_calibration == null) reset_button.gameObject.SetActive(false);

            show_settings(false);
        }

        static string current_place() => AppState.get() != null ? AppState.get().place_key : "";

        void add_place_row(Transform page, int row)
        {
            var items = new (string, System.Action, System.Func<bool>)[PlaceCatalog.keys.Length];
            for (int index = 0; index < PlaceCatalog.keys.Length; index++)
            {
                string key = PlaceCatalog.keys[index];
                items[index] = (PlaceCatalog.title(key), () => place_loader.switch_to(key), () => current_place() == key);
            }
            add_row(page, row, items);
        }

        GazeButton[] add_row(Transform page, int row, (string label, System.Action action, System.Func<bool> selected)[] items)
        {
            var buttons = new GazeButton[items.Length];
            float start = -(items.Length - 1) * 0.5f * column_spacing_m;
            for (int index = 0; index < items.Length; index++)
            {
                var holder = new GameObject("Button " + items[index].label);
                holder.transform.SetParent(page, false);
                holder.transform.localPosition = new Vector3(start + index * column_spacing_m, -row * row_spacing_m, 0f);
                GazeButton button = holder.AddComponent<GazeButton>();
                button.build(items[index].label, new Vector2(button_width_m, button_height_m), panel_material, items[index].action, items[index].selected);
                buttons[index] = button;
            }
            return buttons;
        }

        public void show_settings(bool open)
        {
            settings_open = open;
            main_page.gameObject.SetActive(!open);
            settings_page.gameObject.SetActive(open);
            disarm_confirmations();
            status_timer = 0f;
        }

        void toggle_labels()
        {
            AppState state = AppState.get();
            if (state == null) return;
            state.show_labels = !state.show_labels;
            labels_button.set_label(state.show_labels ? "Labels: on" : "Labels: off");
        }

        void toggle_sun_path()
        {
            AppState state = AppState.get();
            if (state == null) return;
            state.show_sun_path = !state.show_sun_path;
            sun_path_button.set_label(state.show_sun_path ? "Sun path: on" : "Sun path: off");
        }

        void toggle_dpi()
        {
            if (PlatformHooks.get_dpi_scaling == null || PlatformHooks.set_dpi_scaling == null) return;
            bool enabled = !PlatformHooks.get_dpi_scaling();
            PlatformHooks.set_dpi_scaling(enabled);
            dpi_button.set_label(enabled ? "DPI: calibrated" : "DPI: original");
            status_timer = 0f;
        }

        // First press arms the button (it asks to press again), the second one acts.
        void press_calibrate()
        {
            if (PlatformHooks.open_calibration == null || leaving_for_rulers) return;
            if (Time.unscaledTime > calibrate_armed_until)
            {
                calibrate_armed_until = Time.unscaledTime + confirm_seconds;
                calibrate_button.set_label("Press again: rulers");
                say("Screen calibration\nPress again to open the rulers.\nYou will take the phone out of the viewer.", confirm_seconds);
                return;
            }
            StartCoroutine(leave_for_rulers());
        }

        IEnumerator leave_for_rulers()
        {
            leaving_for_rulers = true;
            disarm_confirmations();
            say("Take the phone out of the viewer.\nThe rulers open in a moment.", leave_vr_delay_seconds + 1f);
            yield return new WaitForSecondsRealtime(leave_vr_delay_seconds);
            if (place_loader != null && place_loader.fader != null) yield return place_loader.fader.fade_to(1f, 0.3f);
            Debug.Log("SUNPATH_CALIBRATION opening the rulers from the menu");
            PlatformHooks.open_calibration?.Invoke();
        }

        void press_reset()
        {
            if (PlatformHooks.reset_calibration == null) return;
            if (Time.unscaledTime > reset_armed_until)
            {
                reset_armed_until = Time.unscaledTime + confirm_seconds;
                reset_button.set_label("Press again: reset");
                return;
            }
            PlatformHooks.reset_calibration();
            disarm_confirmations();
            say("Calibration reset\nThe phone's own DPI is used now.\nThe rulers open at the next start.", 5f);
            status_timer = 0f;
        }

        // UnityEngine.Object references are compared with == (not ?.), because Unity's
        // destroyed-object check only works through its == operator.
        void say(string message, float seconds)
        {
            if (place_loader != null && place_loader.toast != null) place_loader.toast.show(message, seconds);
        }

        void disarm_confirmations()
        {
            calibrate_armed_until = 0f;
            reset_armed_until = 0f;
            if (calibrate_button != null) calibrate_button.set_label("Calibrate screen");
            if (reset_button != null) reset_button.set_label("Reset calibration");
        }

        void start_tour()
        {
            if (tour_runner == null) return;
            show_settings(false);
            tour_runner.start_tour();
        }

        IEnumerator recenter()
        {
            PlatformHooks.recenter?.Invoke();
            yield return null;   // the headset pose resets on the next frame
            yield return null;
            if (place_loader != null) place_loader.recenter_to_view();
        }

        void set_visible(bool value)
        {
            visible = value;
            content.gameObject.SetActive(value);
            if (!value && settings_open) show_settings(false);   // always reopens on the main page
        }

        void LateUpdate()
        {
            if (head == null || content == null) return;
            SunPosition.to_azimuth_elevation(head.forward, out float gaze_azimuth, out float gaze_elevation);
            if (!visible && gaze_elevation < show_below_degrees) set_visible(true);
            else if (visible && gaze_elevation > hide_above_degrees && !leaving_for_rulers) set_visible(false);
            if (gaze_elevation > show_below_degrees)
            {
                float follow = 1f - Mathf.Exp(-3f * Time.unscaledDeltaTime);
                hub_azimuth = Mathf.Repeat(Mathf.LerpAngle(hub_azimuth, gaze_azimuth, follow), 360f);
            }
            Vector3 position = head.position + SunPosition.direction(hub_azimuth, elevation_degrees) * distance_m;
            transform.SetPositionAndRotation(position, Quaternion.LookRotation(position - head.position, Vector3.up));

            bool armed_expired = (calibrate_armed_until > 0f && Time.unscaledTime > calibrate_armed_until)
                                 || (reset_armed_until > 0f && Time.unscaledTime > reset_armed_until);
            if (armed_expired && !leaving_for_rulers) disarm_confirmations();

            if (!visible) return;
            status_timer -= Time.unscaledDeltaTime;
            if (status_timer <= 0f)
            {
                status_timer = 0.25f;
                if (settings_open) update_settings_status();
                else update_status();
            }
        }

        void update_settings_status()
        {
            string summary = PlatformHooks.calibration_summary != null ? PlatformHooks.calibration_summary() : "not available in the Editor";
            string scaling = PlatformHooks.get_dpi_scaling == null ? "" : PlatformHooks.get_dpi_scaling() ? "  ·  using calibrated DPI" : "  ·  using the phone's own DPI";
            status_text.text = "<b>SCREEN CALIBRATION</b>\n" + summary + scaling;
        }

        void update_status()
        {
            AppState state = AppState.get();
            if (state == null || sky == null || !sky.has_place) return;
            LocationFile location = sky.location;
            float latitude = location.viewpoint.latitude;
            string hemisphere = latitude >= 0f ? "N" : "S";
            SunPosition.SunSky sun = sky.current_sun;
            status_text.text =
                "<b>" + PlaceCatalog.title(state.place_key).ToUpperInvariant() + "</b> · " + Mathf.Abs(latitude).ToString("0.0") + "°" + hemisphere +
                "    <size=80%>since " + SunTimes.current_season(state.day_of_year).name + "</size>\n" +
                SunTimes.date_label(state.day_of_year) + " · " + SunTimes.clock(state.local_minutes) + " " + PlaceCatalog.zone_name(state.place_key, location, state.day_of_year) +
                "    sun " + sun.elevation_degrees.ToString("0.0") + "°  " + Mathf.RoundToInt(sun.azimuth_degrees) + "° " + SunTimes.compass(sun.azimuth_degrees);
            if (season_button != null)
                season_button.set_label("Season ›\n<size=80%>" + SunTimes.season_step_label(state.day_of_year) + "</size>");
        }
    }
}
