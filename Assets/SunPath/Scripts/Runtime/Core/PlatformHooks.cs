// Bridges from the runtime to platform code (SunPath.Platform references the Cardboard
// calibration fork; SunPath.Runtime must not, so tests and the Editor work without it).
// SunPath.Platform.CardboardSession fills these in its Awake (in the Core scene); a hook
// that is null means "not available here" and the menu hides or ignores that button.
namespace SunPath
{
    public static class PlatformHooks
    {
        public static System.Action recenter;

        // Settings page of the menu = the screen calibration of the Cardboard calibration fork.
        public static System.Func<bool> get_dpi_scaling;          // true = calibrated DPI, false = the phone's own DPI
        public static System.Action<bool> set_dpi_scaling;
        public static System.Action open_calibration;             // leave VR, show the fork's ruler scenes, come back
        public static System.Action reset_calibration;            // forget the saved DPI (rulers show at the next start)
        public static System.Action scan_viewer;                  // Cardboard viewer QR code
        public static System.Func<string> calibration_summary;    // e.g. "X 411.2 dpi · Y 409.8 dpi (saved)"

        [UnityEngine.RuntimeInitializeOnLoadMethod(UnityEngine.RuntimeInitializeLoadType.SubsystemRegistration)]
        static void clear()
        {
            recenter = null;
            get_dpi_scaling = null;
            set_dpi_scaling = null;
            open_calibration = null;
            reset_calibration = null;
            scan_viewer = null;
            calibration_summary = null;
        }
    }
}
