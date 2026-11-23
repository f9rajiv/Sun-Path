// Phase 6 gate. Runs the real Core scene in Play mode (no headset): the first place loads,
// the presets move the sun, places switch, the menu exists and its buttons work, and the
// screen calibration of the Cardboard fork works from the menu: Settings › Calibrate screen
// opens the two ruler scenes, their "Done" buttons lead back to Core at the same place and
// time, and the ruler scenes' persisted cameras are switched off.
// Unexpected Debug.LogError/exception messages fail these tests automatically.
using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace SunPath.Tests
{
    public class CorePlayTests
    {
        static IEnumerator wait_until_loaded(PlaceLoader loader, string key, float seconds = 60f)
        {
            float give_up = Time.realtimeSinceStartup + seconds;
            while ((loader.is_busy || loader.loaded_key != key) && Time.realtimeSinceStartup < give_up) yield return null;
            Assert.AreEqual(key, loader.loaded_key, "place did not load in time");
        }

        static IEnumerator open_core()
        {
            SceneManager.LoadScene("Core", LoadSceneMode.Single);
            yield return null;
            yield return null;
        }

        [UnityTest]
        public IEnumerator first_place_loads_and_presets_move_the_sun()
        {
            yield return open_core();
            var loader = Object.FindFirstObjectByType<PlaceLoader>();
            yield return wait_until_loaded(loader, PlaceCatalog.keys[0]);
            var sky = Object.FindFirstObjectByType<SkyController>();
            var time = Object.FindFirstObjectByType<TimeController>();
            AppState state = AppState.get();
            Assert.IsTrue(sky.has_place);

            state.day_of_year = 172;
            time.midday();
            yield return null;
            Assert.Greater(sky.current_sun.elevation_degrees, 40f, "Oulu midsummer noon sun is about 48° high");

            state.day_of_year = 80;
            time.sunrise();
            yield return null;
            Assert.AreEqual(sky.skyline_at_sun, sky.current_sun.elevation_degrees, 1.5f, "after Sunrise the sun sits on the skyline");

            time.sunset();
            yield return null;
            Assert.AreEqual(sky.skyline_at_sun, sky.current_sun.elevation_degrees, 1.5f, "after Sunset the sun sits on the skyline");

            var builder = Object.FindFirstObjectByType<SunPathBuilder>();
            Assert.NotNull(builder.ribbon_filter.sharedMesh, "sun path mesh");
            Assert.Greater(builder.ribbon_filter.sharedMesh.vertexCount, 100, "sun path ribbons");
            Assert.Greater(Object.FindFirstObjectByType<LandmarkLabels>().transform.childCount, 0, "landmark labels");
        }

        [UnityTest]
        public IEnumerator every_place_loads_and_unloads_the_previous_one()
        {
            yield return open_core();
            var loader = Object.FindFirstObjectByType<PlaceLoader>();
            yield return wait_until_loaded(loader, PlaceCatalog.keys[0]);
            string previous = PlaceCatalog.keys[0];
            foreach (string key in PlaceCatalog.keys.Skip(1))
            {
                loader.switch_to(key);
                yield return wait_until_loaded(loader, key);
                Assert.IsTrue(SceneManager.GetSceneByName(PlaceCatalog.scene_name(key)).isLoaded, key + " loaded");
                Assert.IsFalse(SceneManager.GetSceneByName(PlaceCatalog.scene_name(previous)).isLoaded, previous + " unloaded");
                Assert.AreEqual(key, AppState.get().place_key);
                previous = key;
            }
        }

        [UnityTest]
        public IEnumerator menu_has_all_buttons_and_they_work()
        {
            yield return open_core();
            var loader = Object.FindFirstObjectByType<PlaceLoader>();
            yield return wait_until_loaded(loader, PlaceCatalog.keys[0]);
            GazeButton[] buttons = Object.FindObjectsByType<GazeButton>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            Assert.AreEqual(5 + PlaceCatalog.keys.Length + 4 + 6, buttons.Length, "main page: time, places, toggles (no place sub-menus); settings page: 6");

            AppState.get().day_of_year = 80;   // equinox: the sun sets everywhere (no midnight sun)
            GazeButton sunset = buttons.First(button => button.name == "Button Sunset");
            sunset.on_press();
            yield return null;
            StringAssert.StartsWith("Sunset", Object.FindFirstObjectByType<Toast>().current_message);

            AppState state = AppState.get();
            bool labels_before = state.show_labels;
            buttons.First(button => button.name.StartsWith("Button Labels")).on_press();
            Assert.AreNotEqual(labels_before, state.show_labels, "Labels toggle");

            // Chennai is one place (the collage): one button, no sub-menu.
            buttons.First(button => button.name == "Button Chennai").on_press();
            yield return wait_until_loaded(loader, "chennai");
            buttons.First(button => button.name == "Button Oulu").on_press();
            yield return wait_until_loaded(loader, "oulu");
        }
        static GazeButton button(string name)
        {
            GazeButton[] buttons = Object.FindObjectsByType<GazeButton>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            GazeButton found = buttons.FirstOrDefault(candidate => candidate.name == "Button " + name);
            Assert.NotNull(found, "menu button '" + name + "'");
            return found;
        }

        [UnityTest]
        public IEnumerator settings_page_opens_and_goes_back()
        {
            yield return open_core();
            var loader = Object.FindFirstObjectByType<PlaceLoader>();
            yield return wait_until_loaded(loader, PlaceCatalog.keys[0]);
            var hub = Object.FindFirstObjectByType<HubMenu>();
            Assert.IsFalse(hub.is_settings_open);
            button("Settings ›").on_press();
            Assert.IsTrue(hub.is_settings_open, "Settings › opens the calibration page");
            Assert.AreEqual("Settings page", button("Calibrate screen").transform.parent.name, "Calibrate screen is on the settings page");
            Assert.IsTrue(button("Calibrate screen").transform.parent.gameObject.activeSelf, "settings page shown");
            Assert.IsFalse(button("Sunrise").transform.parent.gameObject.activeSelf, "main page hidden");
            Assert.NotNull(PlatformHooks.open_calibration, "CardboardSession fills the calibration hooks (also in the Editor)");
            button("‹ Back").on_press();
            Assert.IsFalse(hub.is_settings_open, "Back returns to the main page");
        }

        // The full round trip through the fork's ruler scenes, as a student does it with the
        // phone out of the viewer. The ruler scenes' buttons are pressed through SendMessage
        // (Ruler_Manager has ScaleRuler.IncreaseWidth and SceneSwap.SwapScenes).
        [UnityTest]
        public IEnumerator calibration_round_trip_returns_to_the_same_place_and_time()
        {
            string[] keys = { "SavedXDPI", "SavedYDPI", "RulerWidthX", "RulerWidthY" };
            var backup = keys.Where(PlayerPrefs.HasKey).ToDictionary(key => key, key => PlayerPrefs.GetFloat(key));
            try
            {
                yield return open_core();
                var loader = Object.FindFirstObjectByType<PlaceLoader>();
                yield return wait_until_loaded(loader, PlaceCatalog.keys[0]);
                loader.switch_to("everest");
                yield return wait_until_loaded(loader, "everest");
                AppState.get().set_time(80, 9 * 60f);

                button("Settings ›").on_press();
                button("Calibrate screen").on_press();            // first press asks to confirm
                yield return null;
                Assert.AreEqual(2, SceneManager.GetActiveScene().buildIndex, "one press must not leave VR (it only asks to confirm)");
                button("Calibrate screen").on_press();            // second press opens the rulers

                float give_up = Time.realtimeSinceStartup + 15f;
                while (SceneManager.GetActiveScene().buildIndex != 0 && Time.realtimeSinceStartup < give_up) yield return null;
                Assert.AreEqual(0, SceneManager.GetActiveScene().buildIndex, "Ruler_Scene_xdpi (build index 0) opened");
                yield return null;
                GameObject.Find("Ruler_Manager").SendMessage("IncreaseWidth");
                GameObject.Find("Ruler_Manager").SendMessage("SwapScenes");

                give_up = Time.realtimeSinceStartup + 15f;
                while (SceneManager.GetActiveScene().buildIndex != 1 && Time.realtimeSinceStartup < give_up) yield return null;
                Assert.AreEqual(1, SceneManager.GetActiveScene().buildIndex, "Ruler_Scene_ydpi (build index 1) opened");
                yield return null;
                GameObject.Find("Ruler_Manager").SendMessage("IncreaseWidth");
                GameObject.Find("Ruler_Manager").SendMessage("SwapScenes");

                give_up = Time.realtimeSinceStartup + 15f;
                while (SceneManager.GetActiveScene().buildIndex != 2 && Time.realtimeSinceStartup < give_up) yield return null;
                Assert.AreEqual(2, SceneManager.GetActiveScene().buildIndex, "back in Core (build index 2)");
                yield return null;
                loader = Object.FindFirstObjectByType<PlaceLoader>();
                yield return wait_until_loaded(loader, "everest");
                yield return null;   // PlaceLoader.Start shows the toast right after the place is loaded
                yield return null;
                Assert.AreEqual(80, AppState.get().day_of_year, "date kept");
                Assert.AreEqual(9 * 60f, AppState.get().local_minutes, 0.01f, "time kept");
                Assert.IsTrue(PlayerPrefs.HasKey("SavedXDPI") && PlayerPrefs.HasKey("SavedYDPI"), "the rulers saved both DPI values");
                StringAssert.StartsWith("Screen calibrated", Object.FindFirstObjectByType<Toast>().current_message);

                Camera[] enabled_cameras = Object.FindObjectsByType<Camera>(FindObjectsSortMode.None).Where(camera => camera.enabled).ToArray();
                Assert.AreEqual(1, enabled_cameras.Length, "only our camera renders (the rulers' persisted cameras are switched off)");
                Assert.NotNull(enabled_cameras[0].GetComponent<GazePointer>(), "the one camera is Core's Main Camera");
                Assert.AreSame(enabled_cameras[0], Camera.main, "Camera.main is Core's camera");
            }
            finally
            {
                foreach (string key in keys)
                {
                    if (backup.TryGetValue(key, out float value)) PlayerPrefs.SetFloat(key, value);
                    else PlayerPrefs.DeleteKey(key);
                }
                PlayerPrefs.Save();
            }
        }
    }
}
