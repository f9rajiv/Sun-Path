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
        public InfoCard info_card;                                                   // Info and Credits (Phase 7b)
        readonly System.Collections.Generic.List<(GazeButton button, string key)> localized_buttons
            = new System.Collections.Generic.List<(GazeButton, string)>();
        float hub_azimuth;
        bool visible;
        bool settings_open;
        float status_timer;
        float calibrate_armed_until;
        float reset_armed_until;
        bool leaving_for_rulers;

        public bool is_settings_open => settings_open;

        void OnEnable() { Localization.language_changed += refresh_labels; }
        void OnDisable() { Localization.language_changed -= refresh_labels; }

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
                ("menu.sunrise", () => time_controller.sunrise(), null),
                ("menu.midday", () => time_controller.midday(), null),
                ("menu.sunset", () => time_controller.sunset(), null),
                ("menu.night", () => time_controller.night(), null),
                ("menu.season", () => time_controller.next_season(), null),
            });
            season_button = times[4];   // its label is kept up to date in update_status()
            add_place_row(main_page, 1);
            GazeButton[] toggles = add_row(main_page, 2, new (string, System.Action, System.Func<bool>)[]
            {
                ("menu.labels_on", () => toggle_labels(), null),
                ("menu.sun_path_on", () => toggle_sun_path(), null),
                ("menu.recenter", () => StartCoroutine(recenter()), null),
                ("menu.info", () => open_info(), null),
                ("menu.settings", () => show_settings(true), null),
            });
            labels_button = toggles[0];
            sun_path_button = toggles[1];

            // ---- Settings page (screen calibration of the Cardboard fork)
            GazeButton[] calibration = add_row(settings_page, 0, new (string, System.Action, System.Func<bool>)[]
            {
                ("menu.calibrate", () => press_calibrate(), null),
                ("menu.dpi_calibrated", () => toggle_dpi(), null),
                ("menu.scan_qr", () => PlatformHooks.scan_viewer?.Invoke(), null),
            });
            calibrate_button = calibration[0];
            dpi_button = calibration[1];
            GazeButton[] more = add_row(settings_page, 1, new (string, System.Action, System.Func<bool>)[]
            {
                ("menu.reset", () => press_reset(), null),
                ("menu.tour", () => start_tour(), null),
                ("menu.back", () => show_settings(false), null),
            });
            reset_button = more[0];
            add_row(settings_page, 2, new (string, System.Action, System.Func<bool>)[]
            {
                ("menu.language", () => Localization.toggle_language(), null),
                ("menu.credits", () => open_credits(), null),
            });
            if (!TourRunner.available || tour_runner == null) more[1].gameObject.SetActive(false);
            if (PlatformHooks.open_calibration == null) calibrate_button.gameObject.SetActive(false);
            if (PlatformHooks.set_dpi_scaling == null) dpi_button.gameObject.SetActive(false);
            if (PlatformHooks.scan_viewer == null) calibration[2].gameObject.SetActive(false);
            if (PlatformHooks.reset_calibration == null) reset_button.gameObject.SetActive(false);

            refresh_state_labels();
            show_settings(false);
        }

        static string current_place() => AppState.get() != null ? AppState.get().place_key : "";

        void add_place_row(Transform page, int row)
        {
            var items = new (string, System.Action, System.Func<bool>)[PlaceCatalog.keys.Length];
            for (int index = 0; index < PlaceCatalog.keys.Length; index++)
            {
                string key = PlaceCatalog.keys[index];
                items[index] = ("place.title." + key, () => place_loader.switch_to(key), () => current_place() == key);
            }
            add_row(page, row, items);
        }

        // Items carry a strings-file KEY, not a text (Phase 7b). The GameObject is named with the
        // English text, so object names - and the tests that look buttons up by name - never
        // depend on the chosen language.
        GazeButton[] add_row(Transform page, int row, (string key, System.Action action, System.Func<bool> selected)[] items)
        {
            var buttons = new GazeButton[items.Length];
            float start = -(items.Length - 1) * 0.5f * column_spacing_m;
            for (int index = 0; index < items.Length; index++)
            {
                string key = items[index].key;
                string english = Localization.text_in(key, Localization.english) ?? key;
                var holder = new GameObject("Button " + english.Replace("\n", " "));
                holder.transform.SetParent(page, false);
                holder.transform.localPosition = new Vector3(start + index * column_spacing_m, -row * row_spacing_m, 0f);
                GazeButton button = holder.AddComponent<GazeButton>();
                button.build(Localization.text(key), new Vector2(button_width_m, button_height_m), panel_material, items[index].action, items[index].selected);
                buttons[index] = button;
                localized_buttons.Add((button, key));
            }
            return buttons;
        }

        // Every label again in the current language; the buttons whose text depends on state
        // (toggles, DPI, the armed confirmations, the season step) set their own text afterwards.
        void refresh_labels()
        {
            foreach ((GazeButton button, string key) in localized_buttons)
            {
                if (button != null) button.set_label(Localization.text(key));
            }
            refresh_state_labels();
            status_timer = 0f;
        }

        void refresh_state_labels()
        {
            AppState state = AppState.get();
            if (state != null)
            {
                if (labels_button != null) labels_button.set_label(Localization.text(state.show_labels ? "menu.labels_on" : "menu.labels_off"));
                if (sun_path_button != null) sun_path_button.set_label(Localization.text(state.show_sun_path ? "menu.sun_path_on" : "menu.sun_path_off"));
            }
            if (dpi_button != null && PlatformHooks.get_dpi_scaling != null)
                dpi_button.set_label(Localization.text(PlatformHooks.get_dpi_scaling() ? "menu.dpi_calibrated" : "menu.dpi_original"));
            disarm_confirmations();
        }

        void open_info()
        {
            if (info_card != null) info_card.open_page(InfoCard.first_info_page);
        }

        void open_credits()
        {
            if (info_card == null) return;
            show_settings(false);
            info_card.open_page(InfoCard.welcome_page);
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
            labels_button.set_label(Localization.text(state.show_labels ? "menu.labels_on" : "menu.labels_off"));
        }

        void toggle_sun_path()
        {
            AppState state = AppState.get();
            if (state == null) return;
            state.show_sun_path = !state.show_sun_path;
            sun_path_button.set_label(Localization.text(state.show_sun_path ? "menu.sun_path_on" : "menu.sun_path_off"));
        }

        void toggle_dpi()
        {
            if (PlatformHooks.get_dpi_scaling == null || PlatformHooks.set_dpi_scaling == null) return;
            bool enabled = !PlatformHooks.get_dpi_scaling();
            PlatformHooks.set_dpi_scaling(enabled);
            dpi_button.set_label(Localization.text(enabled ? "menu.dpi_calibrated" : "menu.dpi_original"));
            status_timer = 0f;
        }

        // First press arms the button (it asks to press again), the second one acts.
        void press_calibrate()
        {
            if (PlatformHooks.open_calibration == null || leaving_for_rulers) return;
            if (Time.unscaledTime > calibrate_armed_until)
            {
                calibrate_armed_until = Time.unscaledTime + confirm_seconds;
                calibrate_button.set_label(Localization.text("menu.calibrate_confirm"));
                say(Localization.text("toast.calibrate_confirm"), confirm_seconds);
                return;
            }
            StartCoroutine(leave_for_rulers());
        }

        IEnumerator leave_for_rulers()
        {
            leaving_for_rulers = true;
            disarm_confirmations();
            say(Localization.text("toast.leave_vr"), leave_vr_delay_seconds + 1f);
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
                reset_button.set_label(Localization.text("menu.reset_confirm"));
                return;
            }
            PlatformHooks.reset_calibration();
            disarm_confirmations();
            say(Localization.text("toast.reset_done"), 5f);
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
            if (calibrate_button != null) calibrate_button.set_label(Localization.text("menu.calibrate"));
            if (reset_button != null) reset_button.set_label(Localization.text("menu.reset"));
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
            string summary = PlatformHooks.calibration_summary != null ? PlatformHooks.calibration_summary() : Localization.text("settings.not_available");
            string scaling = PlatformHooks.get_dpi_scaling == null ? ""
                : "  ·  " + Localization.text(PlatformHooks.get_dpi_scaling() ? "settings.using_calibrated" : "settings.using_original");
            status_text.text = "<b>" + Localization.text("settings.title") + "</b>\n" + summary + scaling;
        }

        void update_status()
        {
            AppState state = AppState.get();
            if (state == null || sky == null || !sky.has_place) return;
            LocationFile location = sky.location;
            float latitude = location.viewpoint.latitude;
            string hemisphere = Localization.text(latitude >= 0f ? "status.north" : "status.south");
            SunPosition.SunSky sun = sky.current_sun;
            status_text.text =
                "<b>" + PlaceCatalog.title(state.place_key).ToUpperInvariant() + "</b> · " + Localization.number(Mathf.Abs(latitude)) + "° " + hemisphere +
                "    <size=80%>" + Localization.format("status.since", SunTimes.current_season(state.day_of_year).name) + "</size>\n" +
                SunTimes.date_label(state.day_of_year) + " · " + SunTimes.clock(state.local_minutes) + " " + PlaceCatalog.zone_name(state.place_key, location, state.day_of_year) +
                "    " + Localization.text("status.sun") + " " + Localization.number(sun.elevation_degrees) + "°  " +
                Localization.number(Mathf.RoundToInt(sun.azimuth_degrees), "0") + "° " + SunTimes.compass(sun.azimuth_degrees);
            if (season_button != null)
                season_button.set_label(Localization.text("menu.season") + "\n<size=80%>" + SunTimes.season_step_label(state.day_of_year) + "</size>");
        }
    }
}
