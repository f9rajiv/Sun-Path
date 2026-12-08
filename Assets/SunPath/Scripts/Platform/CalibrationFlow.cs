// How Sun Path uses the ruler scenes of the Cardboard DPI-calibration fork
// (com.vrsystems.cardboard-calibration, Runtime/Ruler/):
//
//   build index 0  Ruler_Scene_xdpi   the student matches a ruler on screen → X DPI
//   build index 1  Ruler_Scene_ydpi   same for Y DPI
//   build index 2  Core               our VR scene
// Each ruler scene saves its value in PlayerPrefs (SavedXDPI / SavedYDPI, and the ruler
// size in RulerWidthX / RulerWidthY); its "Done" button (SceneSwap) loads build index + 1.
// The fork's XRLoader reads DPICalculator.CalculatedXDPI/YDPI whenever Cardboard starts.
//
// App start (index 0 opens first):
//   * DPI saved before and skip_rulers_when_saved → restore the saved values and go straight
//     to Core. The menu (Settings › Calibrate screen) reopens the rulers at any time.
//   * Nothing saved (first run, or after Settings › Reset calibration) → the rulers show.
// From the menu: open_rulers_from_menu() remembers place/date/time (AppState), loads index 0;
// the fork's two "Done" buttons lead back to Core, which continues where the student was.
//
// The fork's DisableVR component turns XR off in the ruler scenes and on again for any
// later scene. It sits on each ruler scene's Main Camera and calls DontDestroyOnLoad, so
// those cameras (enabled, tagged MainCamera, with an AudioListener) follow the student into
// Core. Left alone they would draw the whole scene again under ours, twice per frame in
// stereo, and could be returned by Camera.main. In VR scenes we switch their Camera and
// AudioListener off and untag them (DisableVR itself must keep running: it restarts XR),
// and before reopening the rulers we destroy them, so they never pile up.
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SunPath.Platform
{
    public static class CalibrationFlow
    {
        public const int ruler_x_index = 0;
        public const int ruler_y_index = 1;
        public const int core_index = 2;

        // Classroom default: calibrate once per phone, recalibrate from the menu when needed.
        public const bool skip_rulers_when_saved = true;

        // PlayerPrefs keys written by the fork's DPICalculator.
        public const string saved_x_key = "SavedXDPI";
        public const string saved_y_key = "SavedYDPI";
        public const string ruler_width_x_key = "RulerWidthX";
        public const string ruler_width_y_key = "RulerWidthY";

        static bool opened_from_menu;

        public static bool has_saved_calibration => PlayerPrefs.HasKey(saved_x_key) && PlayerPrefs.HasKey(saved_y_key);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void reset_statics()
        {
            opened_from_menu = false;
            SceneManager.sceneLoaded -= on_scene_loaded;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void install()
        {
            SceneManager.sceneLoaded += on_scene_loaded;
        }

        static void on_scene_loaded(Scene scene, LoadSceneMode mode)
        {
            if (mode != LoadSceneMode.Single) return;            // place scenes load additively
            remove_duplicate_ruler_cameras();                    // one ruler camera at most, in every scene
            if (scene.buildIndex >= core_index)
            {
                opened_from_menu = false;
                silence_ruler_cameras();
                return;
            }
            if (scene.buildIndex == ruler_x_index && !opened_from_menu && skip_rulers_when_saved && has_saved_calibration)
            {
                restore_saved_values();
                Debug.Log("SUNPATH_CALIBRATION saved DPI restored, rulers skipped (" + summary() + ")");
                SceneManager.LoadScene(core_index);
            }
        }

        public static void restore_saved_values()
        {
            DPICalculator.CalculatedXDPI = PlayerPrefs.GetFloat(saved_x_key, 0f);
            DPICalculator.CalculatedYDPI = PlayerPrefs.GetFloat(saved_y_key, 0f);
        }

        public static void open_rulers_from_menu()
        {
            AppState state = AppState.get();
            if (state != null) state.remember_for_return();
            opened_from_menu = true;
            foreach (DisableVR persisted in Object.FindObjectsByType<DisableVR>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                Object.Destroy(persisted.gameObject);   // the ruler scene brings a fresh one
            }
            Debug.Log("SUNPATH_CALIBRATION loading the ruler scenes");
            SceneManager.LoadScene(ruler_x_index);
        }

        public static void forget_saved_calibration()
        {
            foreach (string key in new[] { saved_x_key, saved_y_key, ruler_width_x_key, ruler_width_y_key }) PlayerPrefs.DeleteKey(key);
            PlayerPrefs.Save();
            DPICalculator.CalculatedXDPI = 0f;   // 0 = the fork falls back to Screen.dpi
            DPICalculator.CalculatedYDPI = 0f;
            CardboardSession.apply_dpi_scaling(CardboardSession.dpi_scaling_enabled);   // pushes the screen parameters again
            Debug.Log("SUNPATH_CALIBRATION reset: using Screen.dpi " + Screen.dpi.ToString("0"));
        }

        public static string summary()
        {
            if (!has_saved_calibration) return Localization.format("calibration.not_calibrated", Localization.number(Screen.dpi, "0"));
            return Localization.format("calibration.saved", Localization.number(PlayerPrefs.GetFloat(saved_x_key)), Localization.number(PlayerPrefs.GetFloat(saved_y_key)));
        }

        // The fork puts DisableVR (and DontDestroyOnLoad) on each ruler scene's Main Camera, so the
        // X ruler's camera follows the student into the Y ruler scene, where the Y scene adds its
        // own. Two identical full-screen cameras at the same depth then fight over the screen and
        // the ruler UI never reaches it: the Y ruler looks like an empty blue screen (seen in the
        // Editor, Phase 6). Any one of them does the job - they are the same camera with the same
        // DisableVR - so keep the first and drop the rest, in ruler scenes and VR scenes alike.
        static void remove_duplicate_ruler_cameras()
        {
            DisableVR[] persisted = Object.FindObjectsByType<DisableVR>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int index = 1; index < persisted.Length; index++)
            {
                Object.Destroy(persisted[index].gameObject);
            }
        }

        static void silence_ruler_cameras()
        {
            foreach (DisableVR persisted in Object.FindObjectsByType<DisableVR>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                var ruler_camera = persisted.GetComponent<Camera>();
                if (ruler_camera != null) ruler_camera.enabled = false;
                var listener = persisted.GetComponent<AudioListener>();
                if (listener != null) listener.enabled = false;
                if (persisted.CompareTag("MainCamera")) persisted.gameObject.tag = "Untagged";
            }
        }
    }
}
