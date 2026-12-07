// Loads one place at a time: the Core scene stays loaded (camera, menu, sky logic) and
// the Place_<key> scene (sky sphere + strip material, near ground, props) is loaded
// additively next to it. Switching fades to black, unloads the old place, loads the new
// one, hands its PlaceDefinition to the sky, labels and sun paths, frees the old textures,
// turns the camera rig so the student faces the place's best view, and fades back in.
// Date and clock time are kept when switching, like the web prototype.
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SunPath
{
    public class PlaceLoader : MonoBehaviour
    {
        public SkyController sky;
        public SunPathBuilder sun_paths;
        public LandmarkLabels labels;
        public Toast toast;
        public ScreenFader fader;
        public TargetHint hint;
        public Transform camera_rig;      // parent of the Main Camera; we rotate this, never the camera
        public Transform head;            // the Main Camera
        public InfoCard info_card;        // the place explanation shown on arrival (Phase 7b)

        public string loaded_key { get; private set; } = "";
        public bool is_busy { get; private set; }
        public PlaceDefinition current_place { get; private set; }

        IEnumerator Start()
        {
            AppState state = AppState.get();
            string first = state != null && !string.IsNullOrEmpty(state.place_key) ? state.place_key : PlaceCatalog.keys[0];
            bool back_from_rulers = AppState.returned_from_calibration;
            yield return switch_routine(first, announce: !back_from_rulers);
            if (back_from_rulers && toast != null)
            {
                string summary = PlatformHooks.calibration_summary != null ? PlatformHooks.calibration_summary() : "";
                toast.show(Localization.text("toast.calibrated") + "\n" + summary, 6f);
            }
        }

        public void switch_to(string key)
        {
            if (is_busy || key == loaded_key) return;
            StartCoroutine(switch_routine(key, announce: true));
        }

        IEnumerator switch_routine(string key, bool announce)
        {
            is_busy = true;
            if (fader != null) yield return fader.fade_to(1f, 0.25f);

            if (!string.IsNullOrEmpty(loaded_key))
            {
                Scene old_scene = SceneManager.GetSceneByName(PlaceCatalog.scene_name(loaded_key));
                if (old_scene.isLoaded) yield return SceneManager.UnloadSceneAsync(old_scene);
                current_place = null;
            }

            string scene_name = PlaceCatalog.scene_name(key);
            AsyncOperation loading = SceneManager.LoadSceneAsync(scene_name, LoadSceneMode.Additive);
            if (loading == null)
            {
                Debug.LogError("SUNPATH: scene " + scene_name + " is not in the Build Settings scene list.");
                if (fader != null) yield return fader.fade_to(0f, 0.2f);
                is_busy = false;
                yield break;
            }
            yield return loading;

            Scene scene = SceneManager.GetSceneByName(scene_name);
            current_place = find_definition(scene);
            if (current_place == null)
            {
                Debug.LogError("SUNPATH: " + scene_name + " has no PlaceDefinition on a root object.");
                is_busy = false;
                yield break;
            }

            AppState state = AppState.get();
            if (state != null) state.place_key = key;
            loaded_key = key;
            sky.apply_place(current_place);
            if (labels != null) labels.build(current_place.get_data());
            if (sun_paths != null) sun_paths.rebuild_now();
            if (hint != null) hint.clear();
            recenter_to_view();

            yield return Resources.UnloadUnusedAssets();   // frees the previous place's strip textures
            if (fader != null) yield return fader.fade_to(0f, 0.35f);

            // The arrival message is the place card now (Phase 7b): latitude, the noon height and
            // daylight on 21 June and 21 December, and one comparison line. It waits if the start
            // card or an info page is still open.
            if (announce)
            {
                if (info_card != null) info_card.request_place_card(key);
                else if (toast != null)
                {
                    LocationFile fallback = current_place.get_data();
                    if (fallback.location.facts != null && fallback.location.facts.Length > 0)
                        toast.show(PlaceCatalog.title(key) + "\n" + fallback.location.facts[0], 6f);
                }
            }
            Debug.Log("SUNPATH_PLACE loaded=" + key);
            is_busy = false;
        }

        static PlaceDefinition find_definition(Scene scene)
        {
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                PlaceDefinition definition = root.GetComponentInChildren<PlaceDefinition>(true);
                if (definition != null) return definition;
            }
            return null;
        }

        // Turn the rig so that where the student is looking now becomes the place's best view.
        public void recenter_to_view()
        {
            if (camera_rig == null || head == null || current_place == null) return;
            float view_azimuth = current_place.get_data().location.view_azimuth_degrees;
            float head_yaw_in_rig = head.localEulerAngles.y;
            camera_rig.rotation = Quaternion.Euler(0f, view_azimuth - head_yaw_in_rig, 0f);
        }
    }
}
