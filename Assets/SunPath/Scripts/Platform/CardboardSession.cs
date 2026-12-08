// Cardboard housekeeping for the Core (VR) scene, based on the plugin sample's
// CardboardStartup, adapted to the DPI-calibration fork (com.vrsystems.cardboard-calibration):
//  - keeps the screen on; once Cardboard is running, scans the viewer's QR code if none is saved;
//  - handles the overlay's gear (re-scan) and X (quit) buttons and applies new viewer params;
//  - does NOT recenter on a held trigger (the sample does): holding the button carries the sun;
//  - fills PlatformHooks for the menu: Recenter and the Settings page (screen calibration):
//    DPI scaling on/off (remembered in PlayerPrefs), open the rulers, reset, scan the viewer.
//    The fork's own DpiScalingToggle flips scaling on EVERY screen tap (= every Cardboard
//    button press), so it is not used; the menu's DPI button replaces it.
// The fork's DisableVR starts XR a frame or two AFTER Core loads. Until then the plugin is
// not running: in this fork Api.UpdateScreenParams() no longer checks for that, and
// Api.HasDeviceParams() just answers false, so everything here waits for xr_running().
using System.Collections;
using Google.XR.Cardboard;
using UnityEngine;

namespace SunPath.Platform
{
    public class CardboardSession : MonoBehaviour
    {
        const string dpi_scaling_key = "SunPath.DpiScaling";

        public static bool dpi_scaling_enabled => PlayerPrefs.GetInt(dpi_scaling_key, 1) == 1;

        public static bool xr_running()
        {
            // Fully qualified: both Google.XR.Cardboard and UnityEngine.XR.Management have an XRLoader.
            UnityEngine.XR.Management.XRGeneralSettings settings = UnityEngine.XR.Management.XRGeneralSettings.Instance;
            return settings != null && settings.Manager != null && settings.Manager.isInitializationComplete && settings.Manager.activeLoader != null;
        }

        void Awake()
        {
            PlatformHooks.recenter = recenter;
            PlatformHooks.get_dpi_scaling = () => dpi_scaling_enabled;
            PlatformHooks.set_dpi_scaling = set_dpi_scaling;
            PlatformHooks.open_calibration = CalibrationFlow.open_rulers_from_menu;
            PlatformHooks.reset_calibration = CalibrationFlow.forget_saved_calibration;
            PlatformHooks.scan_viewer = scan_viewer;
            PlatformHooks.calibration_summary = CalibrationFlow.summary;
        }

        void OnDestroy()
        {
            PlatformHooks.recenter = null;
            PlatformHooks.get_dpi_scaling = null;
            PlatformHooks.set_dpi_scaling = null;
            PlatformHooks.open_calibration = null;
            PlatformHooks.reset_calibration = null;
            PlatformHooks.scan_viewer = null;
            PlatformHooks.calibration_summary = null;
        }

        IEnumerator Start()
        {
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
            Screen.brightness = 1.0f;
            if (Application.isEditor) yield break;
            float give_up = Time.realtimeSinceStartup + 10f;
            while (!xr_running() && Time.realtimeSinceStartup < give_up) yield return null;
            if (!xr_running())
            {
                Debug.LogWarning("SUNPATH_CARDBOARD XR did not start within 10 s");
                yield break;
            }
            apply_dpi_scaling(dpi_scaling_enabled);
            if (!Api.HasDeviceParams()) Api.ScanDeviceParams();
            Debug.Log("SUNPATH_CARDBOARD running, " + CalibrationFlow.summary() + ", scaling " + (dpi_scaling_enabled ? "calibrated" : "original"));
        }

        void Update()
        {
            if (Application.isEditor || !xr_running()) return;
            if (Api.IsGearButtonPressed) Api.ScanDeviceParams();
            if (Api.IsCloseButtonPressed) Application.Quit();
            if (Api.HasNewDeviceParams()) Api.ReloadDeviceParams();
            Api.UpdateScreenParams();
        }

        static void recenter()
        {
            if (!Application.isEditor && xr_running()) Api.Recenter();
        }

        static void scan_viewer()
        {
            if (!Application.isEditor && xr_running()) Api.ScanDeviceParams();
        }

        static void set_dpi_scaling(bool enabled)
        {
            PlayerPrefs.SetInt(dpi_scaling_key, enabled ? 1 : 0);
            PlayerPrefs.Save();
            apply_dpi_scaling(enabled);
            Debug.Log("SUNPATH_DPI scaling=" + (enabled ? "calibrated" : "original"));
        }

        // Also re-sends the screen parameters (with DPICalculator's current values) to the plugin.
        public static void apply_dpi_scaling(bool enabled)
        {
            DpiScalingToggle.DpiScalingEnabled = enabled;
            if (!Application.isEditor && xr_running()) XRLoader.SetDpiScalingEnabled(enabled);
        }
    }
}
