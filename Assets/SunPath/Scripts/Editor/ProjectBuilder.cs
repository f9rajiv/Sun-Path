// The one editor tool of Sun Path. Everything else in the project is configured with the
// Unity CLI (see the plan, §7). This file generates, from the imported data:
//   Assets/SunPath/Materials/*.mat              6 shared materials + one sky material per place
//   Assets/SunPath/Scenes/Core.unity            camera rig, gaze, menu, sky logic (build index 2)
//   Assets/SunPath/Scenes/Places/Place_<key>    sky sphere, near ground, props (index 3..7)
//   the Build Settings scene list               0/1 = the calibration fork's ruler scenes
// and prepares views for the reference captures (the Unity CLI renders them).
// Generated scenes and materials are never edited by hand: change this file and run it again.
//
// Unity CLI (with the Editor open on the project):
//   unity command script eval 'return SunPath.EditorTools.ProjectBuilder.build_all();' --timeout 900
//   unity command script eval 'return SunPath.EditorTools.ProjectBuilder.prepare_view("oulu", "sunrise");'
//   unity command capture game_view --source camera --camera "Main Camera" --output-path Builds/Captures/oulu_sunrise.png
// Classic command line (fallback, Editor closed):
//   Unity -batchmode -quit -projectPath "$P" -executeMethod SunPath.EditorTools.ProjectBuilder.build_all_from_command_line
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace SunPath.EditorTools
{
    // Every project path used by the builder and the tests, in one place.
    public static class SunPathPaths
    {
        public const string root = "Assets/SunPath";
        public const string data = root + "/Data/Locations";
        public const string models = root + "/Models";
        public const string shaders = root + "/Shaders";
        public const string textures = root + "/Textures";
        public const string hour_atlas = textures + "/hour_atlas.png";
        public const string logo = textures + "/frugal_vr_oulu_logo.png";   // start card (Phase 7b)
        public const string materials = root + "/Materials";
        public const string generated_materials = materials + "/Generated";
        public const string scenes = root + "/Scenes";
        public const string core_scene = scenes + "/Core.unity";
        public const string place_scenes = scenes + "/Places";

        // From the Cardboard DPI-calibration fork (must stay build index 0 and 1).
        public const string ruler_x_scene = "Packages/com.vrsystems.cardboard-calibration/Runtime/Ruler/Ruler_Scene_xdpi.unity";
        public const string ruler_y_scene = "Packages/com.vrsystems.cardboard-calibration/Runtime/Ruler/Ruler_Scene_ydpi.unity";

        public const string mobile_render_pipeline = "Assets/Settings/Mobile_RPAsset.asset";
        public const string build_profile = "Assets/Settings/Build Profiles/SunPath_Android.asset";   // created by the Unity CLI (Phase 2)
        public const string captures_folder = "Builds/Captures";   // relative to the project root (git-ignored)

        public static string place_scene(string key) => place_scenes + "/Place_" + key + ".unity";
        public static string location_folder(string key) => data + "/" + key;
        public static string location_json(string key) => location_folder(key) + "/location.json";
        public static string props_json(string key) => location_folder(key) + "/props.json";
        public static string strip_texture(string key, string file_name) => location_folder(key) + "/Strip/" + file_name;
        public static string near_ground(string key) => location_folder(key) + "/NearGround/near_ground.fbx";
        public static string model(string name) => models + "/" + name + ".fbx";
        public static string sky_material(string key) => generated_materials + "/M_Sky_" + key + ".mat";
    }

    public static class ProjectBuilder
    {
        public const string gaze_layer_name = "Gaze";   // added by the Unity CLI in Phase 2

        public const string vertex_color_lit = SunPathPaths.materials + "/M_VertexColorLit.mat";
        public const string sun_path = SunPathPaths.materials + "/M_SunPath.mat";
        public const string ui_panel = SunPathPaths.materials + "/M_UiPanel.mat";
        public const string overlay = SunPathPaths.materials + "/M_Overlay.mat";
        public const string toast_panel = SunPathPaths.materials + "/M_ToastPanel.mat";
        public const string fader = SunPathPaths.materials + "/M_Fader.mat";
        public const string logo = SunPathPaths.materials + "/M_Logo.mat";

        // Texture slot of SunPath/SkyAndHorizonStrip -> file in Data/Locations/<key>/Strip/
        public static readonly (string slot, string file)[] sky_textures =
        {
            ("_color_north", "strip_color_north_half.png"),
            ("_color_south", "strip_color_south_half.png"),
            ("_surface_north", "strip_surface_north_half.png"),
            ("_surface_south", "strip_surface_south_half.png"),
            ("_lights_map", "strip_lights.png"),
            ("_horizon_a_map", "strip_horizon_a.png"),
            ("_horizon_b_map", "strip_horizon_b.png"),
        };

        public static int build_materials()
        {
            Directory.CreateDirectory(SunPathPaths.generated_materials);
            AssetDatabase.Refresh();
            create_or_update(vertex_color_lit, "SunPath/VertexColorLit", material => material.enableInstancing = true);
            create_or_update(sun_path, "SunPath/SunPathUnlit", material =>
            {
                Texture2D atlas = AssetDatabase.LoadAssetAtPath<Texture2D>(SunPathPaths.hour_atlas);
                if (atlas == null) throw new Exception("missing " + SunPathPaths.hour_atlas);
                material.SetTexture("_MainTex", atlas);
            });
            create_or_update(ui_panel, "SunPath/UnlitColor", material => material.enableInstancing = true);
            create_or_update(overlay, "SunPath/OverlayUnlit", material =>
            {
                material.SetFloat("_ZTest", (float)CompareFunction.Always);
                material.renderQueue = 4000;
            });
            create_or_update(toast_panel, "SunPath/OverlayUnlit", material =>
            {
                material.SetFloat("_ZTest", (float)CompareFunction.LessEqual);
                material.renderQueue = 3000;
            });
            create_or_update(fader, "SunPath/OverlayUnlit", material =>
            {
                material.SetFloat("_ZTest", (float)CompareFunction.Always);
                material.renderQueue = 4100;
            });
            create_or_update(logo, "SunPath/UnlitTexture", material =>
            {
                Texture2D image = AssetDatabase.LoadAssetAtPath<Texture2D>(SunPathPaths.logo);
                if (image == null) throw new Exception("missing " + SunPathPaths.logo + " (Phase 7b: copy the Frugal VR @ Oulu logo there)");
                material.SetTexture("_MainTex", image);
                material.SetColor("_Color", Color.white);        // drawn as it is
            });
            foreach (string key in PlaceCatalog.keys) build_sky_material(key);
            AssetDatabase.SaveAssets();
            Debug.Log("SUNPATH_MATERIALS done");
            return 7 + PlaceCatalog.keys.Length;
        }

        public static Material build_sky_material(string key)
        {
            return create_or_update(SunPathPaths.sky_material(key), "SunPath/SkyAndHorizonStrip", material =>
            {
                foreach (var (slot, file) in sky_textures)
                {
                    string path = SunPathPaths.strip_texture(key, file);
                    Texture2D texture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
                    if (texture == null) throw new Exception("missing strip texture " + path);
                    material.SetTexture(slot, texture);
                }
                var json = AssetDatabase.LoadAssetAtPath<TextAsset>(SunPathPaths.location_json(key));
                if (json == null) throw new Exception("missing " + SunPathPaths.location_json(key));
                SkyController.configure_sky_material(material, LocationFile.from_text_asset(json), PlaceCatalog.city_glow(key));
            });
        }

        static Material create_or_update(string path, string shader_name, Action<Material> configure)
        {
            Shader shader = Shader.Find(shader_name);
            if (shader == null) throw new Exception("shader not found: " + shader_name + " (did Assets/SunPath/Shaders import without errors?)");
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(shader) { name = Path.GetFileNameWithoutExtension(path) };
                AssetDatabase.CreateAsset(material, path);
            }
            else
            {
                material.shader = shader;
            }
            configure(material);
            EditorUtility.SetDirty(material);
            return material;
        }

        // 0 when DataImportTests show north = +Z and east = +X. Set to 180 when BOTH arrows point
        // the wrong way (north -Z, east -X): every imported mesh is then turned around.
        // Positions from props.json are in our own frame and never change.
        //
        // 180 here (Phase 3, 23 Nov 2026): the baked data is uniformly 180 degrees off, but it
        // arrives that way through two different routes, so the fix must COMPOSE with each FBX's
        // own root rotation (see placed_rotation below), never replace it:
        //   near_ground.fbx (5 files): root rotation 0, mesh data turned around;
        //   library models (26 files): root rotation (0,180,0), mesh data already facing +Z.
        // Composing gives props heading + 180 + 180 = heading, and near grounds 180 + 0 = 180,
        // so both end up correct. Replacing (the original code) could only ever fix one of them.
        public const float import_yaw_fix_degrees = 180f;

        // The rotation a placed prefab instance gets: our yaw (the prop's heading plus the import
        // fix) applied ON TOP OF the rotation the FBX itself was imported with.
        public static Quaternion placed_rotation(GameObject prefab, float heading_degrees)
        {
            Quaternion imported = prefab != null ? prefab.transform.localRotation : Quaternion.identity;
            return Quaternion.Euler(0f, heading_degrees + import_yaw_fix_degrees, 0f) * imported;
        }

        // Unity CLI (Phase 5):
        //   unity command script eval 'return SunPath.EditorTools.ProjectBuilder.build_all();' --timeout 900
        public static string build_all()
        {
            int material_count = build_materials();
            System.IO.Directory.CreateDirectory(SunPathPaths.place_scenes);
            AssetDatabase.Refresh();
            build_core_scene();
            var prop_counts = new List<string>();
            foreach (string key in PlaceCatalog.keys) prop_counts.Add(key + " " + build_place_scene(key) + " props");
            string build_list = update_build_settings();
            AssetDatabase.SaveAssets();
            EditorSceneManager.OpenScene(SunPathPaths.core_scene, OpenSceneMode.Single);   // the Editor shows Core; Play starts here
            Debug.Log("SUNPATH_SCENES done");
            return "materials " + material_count + "; scenes Core + " + PlaceCatalog.keys.Length + " places (" + string.Join(", ", prop_counts) + "); build list: " + build_list;
        }

        static T load<T>(string path) where T : UnityEngine.Object
        {
            T asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset == null) throw new Exception("missing asset " + path);
            return asset;
        }

        static GameObject create(string name, Transform parent = null)
        {
            var created = new GameObject(name);
            if (parent != null) created.transform.SetParent(parent, false);
            return created;
        }

        // ------------------------------------------------------------------ Core scene
        public static void build_core_scene()
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            RenderSettings.skybox = null;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = Color.black;
            RenderSettings.fog = false;

            Material overlay_material = load<Material>(overlay);
            Material toast_panel_material = load<Material>(toast_panel);
            Material fader_material = load<Material>(fader);
            Material ui_panel_material = load<Material>(ui_panel);
            Material sun_path_material = load<Material>(sun_path);
            Material logo_material = load<Material>(logo);
            int gaze_layer = LayerMask.NameToLayer(gaze_layer_name);
            if (gaze_layer < 0) throw new Exception("layer 'Gaze' missing: add it with the Unity CLI (Phase 2: settings.tags_layers set)");

            var state = create("AppState").AddComponent<AppState>();
            state.place_key = PlaceCatalog.keys[0];

            // Camera rig: we turn the rig (recentering per place), the headset turns the camera.
            GameObject rig = create("CameraRig");
            GameObject camera_object = create("Main Camera", rig.transform);
            camera_object.tag = "MainCamera";
            var camera = camera_object.AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Color.black;
            camera.nearClipPlane = 0.1f;
            camera.farClipPlane = 2000f;
            camera.fieldOfView = 75f;
            camera.allowHDR = false;
            camera.allowMSAA = true;
            camera_object.AddComponent<AudioListener>();
            UniversalAdditionalCameraData camera_data = camera.GetUniversalAdditionalCameraData();
            camera_data.renderPostProcessing = false;
            camera_data.antialiasing = AntialiasingMode.None;
            camera_data.renderShadows = false;
            camera_data.requiresDepthTexture = false;
            camera_data.requiresColorTexture = false;

            var pose = camera_object.AddComponent<UnityEngine.InputSystem.XR.TrackedPoseDriver>();
            pose.trackingType = UnityEngine.InputSystem.XR.TrackedPoseDriver.TrackingType.RotationOnly;   // eyes stay at the origin
            pose.updateType = UnityEngine.InputSystem.XR.TrackedPoseDriver.UpdateType.UpdateAndBeforeRender;
            pose.rotationInput = new InputActionProperty(new InputAction("Head rotation", InputActionType.Value, "<XRHMD>/centerEyeRotation", expectedControlType: "Quaternion"));
            pose.positionInput = new InputActionProperty(new InputAction("Head position", InputActionType.Value, "<XRHMD>/centerEyePosition", expectedControlType: "Vector3"));
            pose.ignoreTrackingState = true;

            camera_object.AddComponent<EditorMouseLook>();
            var gaze = camera_object.AddComponent<GazePointer>();
            gaze.reticle_material = overlay_material;
            var screen_fader = camera_object.AddComponent<ScreenFader>();
            screen_fader.overlay_material = fader_material;

            // Sky logic and sun paths.
            var sky = create("Sky").AddComponent<SkyController>();
            GameObject sun_paths_object = create("SunPaths");
            var sun_paths = sun_paths_object.AddComponent<SunPathBuilder>();
            sun_paths.sky = sky;
            sun_paths.ribbon_filter = create_mesh_child("Ribbon", sun_paths_object.transform, sun_path_material);
            sun_paths.marks_filter = create_mesh_child("Marks", sun_paths_object.transform, sun_path_material);

            GameObject sun_target_object = create("SunTarget");
            sun_target_object.layer = gaze_layer;
            sun_target_object.AddComponent<SphereCollider>().isTrigger = true;
            var sun_target = sun_target_object.AddComponent<SunTarget>();
            sun_target.sky = sky;

            var labels = create("Labels").AddComponent<LandmarkLabels>();

            // Feedback.
            var toast = create("Toast").AddComponent<Toast>();
            toast.head = camera_object.transform;
            toast.background_material = toast_panel_material;
            sun_target.toast = toast;

            var hint = create("TargetHint").AddComponent<TargetHint>();
            hint.head = camera_object.transform;
            hint.overlay_material = overlay_material;

            // Behaviour.
            var time_controller = create("TimeController").AddComponent<TimeController>();
            time_controller.sky = sky;
            time_controller.toast = toast;
            time_controller.hint = hint;

            var loader = create("PlaceLoader").AddComponent<PlaceLoader>();
            loader.sky = sky;
            loader.sun_paths = sun_paths;
            loader.labels = labels;
            loader.toast = toast;
            loader.fader = screen_fader;
            loader.hint = hint;
            loader.camera_rig = rig.transform;
            loader.head = camera_object.transform;

            var hub = create("Hub").AddComponent<HubMenu>();
            hub.head = camera_object.transform;
            hub.time_controller = time_controller;
            hub.place_loader = loader;
            hub.sky = sky;
            hub.panel_material = ui_panel_material;

            // Start card, information pages and the per-place explanation (Phase 7b).
            var info_card = create("InfoCard").AddComponent<InfoCard>();
            info_card.head = camera_object.transform;
            info_card.sky = sky;
            info_card.panel_material = ui_panel_material;
            info_card.logo_material = logo_material;
            hub.info_card = info_card;
            loader.info_card = info_card;

            var performance = create("PerformanceHud").AddComponent<PerformanceHud>();
            performance.head = camera_object.transform;

            var tour = create("TourRunner").AddComponent<TourRunner>();
            tour.place_loader = loader;
            tour.time_controller = time_controller;
            tour.performance = performance;
            tour.toast = toast;
            hub.tour_runner = tour;

            // Cardboard housekeeping lives in SunPath.Platform (it references the Cardboard plugin).
            Type session_type = Type.GetType("SunPath.Platform.CardboardSession, SunPath.Platform");
            if (session_type == null) throw new Exception("SunPath.Platform.CardboardSession not found (does SunPath.Platform compile?)");
            create("CardboardSession").AddComponent(session_type);

            if (!EditorSceneManager.SaveScene(scene, SunPathPaths.core_scene)) throw new Exception("could not save " + SunPathPaths.core_scene);
            Debug.Log("SUNPATH_SCENES saved " + SunPathPaths.core_scene);
        }

        static MeshFilter create_mesh_child(string name, Transform parent, Material material)
        {
            GameObject child = create(name, parent);
            var filter = child.AddComponent<MeshFilter>();
            var renderer = child.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.lightProbeUsage = LightProbeUsage.Off;
            renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
            return filter;
        }

        // ------------------------------------------------------------------ Place scenes
        public static int build_place_scene(string key)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            Material sky_material = load<Material>(SunPathPaths.sky_material(key));
            Material model_material = load<Material>(vertex_color_lit);
            var props_text = load<TextAsset>(SunPathPaths.props_json(key));

            GameObject root = create("PlaceRoot");
            var definition = root.AddComponent<PlaceDefinition>();
            definition.key = key;
            definition.location_json = load<TextAsset>(SunPathPaths.location_json(key));
            definition.props_json = props_text;
            definition.sky_material = sky_material;
            definition.city_glow = PlaceCatalog.city_glow(key);

            // Sky sphere: a standard Unity sphere, radius 1000 m, centred on the eyes.
            GameObject sphere = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            sphere.name = "SkySphere";
            UnityEngine.Object.DestroyImmediate(sphere.GetComponent<Collider>());
            sphere.transform.SetParent(root.transform, false);
            sphere.transform.localScale = Vector3.one * 2000f;
            configure_renderer(sphere.GetComponent<MeshRenderer>(), sky_material);

            // Near ground: the real 3D ground, trees, rocks, boats and the classmate figure.
            var near_ground_prefab = load<GameObject>(SunPathPaths.near_ground(key));
            var near_ground = (GameObject)PrefabUtility.InstantiatePrefab(near_ground_prefab, scene);
            near_ground.name = "NearGround";
            near_ground.transform.SetParent(root.transform, false);
            near_ground.transform.localPosition = Vector3.zero;
            near_ground.transform.localRotation = placed_rotation(near_ground_prefab, 0f);
            foreach (Transform child in near_ground.GetComponentsInChildren<Transform>(true))
            {
                if (child.name.StartsWith("Compass")) child.gameObject.SetActive(false);   // orientation check arrows
            }
            prepare_static(near_ground, model_material);

            // Library props (stalls, cows, shrines, palms) at the positions in props.json.
            GameObject props_root = create("Props", root.transform);
            PropFile props = PropFile.from_json(props_text.text);
            int placed = 0;
            foreach (PlacedModel prop in props.props ?? new PlacedModel[0])
            {
                var prefab = load<GameObject>(SunPathPaths.model(prop.model));
                var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
                instance.name = prop.model + "_" + placed;
                instance.transform.SetParent(props_root.transform, false);
                instance.transform.localPosition = prop.unity_position;
                instance.transform.localRotation = placed_rotation(prefab, prop.heading);
                instance.transform.localScale = prop.unity_scale;
                prepare_static(instance, model_material);
                placed++;
            }

            string path = SunPathPaths.place_scene(key);
            if (!EditorSceneManager.SaveScene(scene, path)) throw new Exception("could not save " + path);
            Debug.Log("SUNPATH_SCENES saved " + path + " props=" + placed);
            return placed;
        }

        static void configure_renderer(MeshRenderer renderer, Material material)
        {
            var materials = new Material[Mathf.Max(renderer.sharedMaterials.Length, 1)];
            for (int index = 0; index < materials.Length; index++) materials[index] = material;
            renderer.sharedMaterials = materials;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.lightProbeUsage = LightProbeUsage.Off;
            renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
        }

        // Never moves at run time: one shared material + static batching = few draw calls.
        static void prepare_static(GameObject target, Material material)
        {
            foreach (MeshRenderer renderer in target.GetComponentsInChildren<MeshRenderer>(true)) configure_renderer(renderer, material);
            foreach (Transform child in target.GetComponentsInChildren<Transform>(true))
            {
                GameObjectUtility.SetStaticEditorFlags(child.gameObject, StaticEditorFlags.BatchingStatic);
            }
        }

        // ------------------------------------------------------------------ Build settings
        public static string update_build_settings()
        {
            var scenes = new List<EditorBuildSettingsScene>();
            foreach (string path in new[] { SunPathPaths.ruler_x_scene, SunPathPaths.ruler_y_scene })
            {
                if (AssetDatabase.LoadAssetAtPath<SceneAsset>(path) == null)
                    throw new Exception("calibration scene missing: " + path + " (is com.vrsystems.cardboard-calibration installed?)");
                scenes.Add(new EditorBuildSettingsScene(path, true));
            }
            scenes.Add(new EditorBuildSettingsScene(SunPathPaths.core_scene, true));
            scenes.AddRange(PlaceCatalog.keys.Select(key => new EditorBuildSettingsScene(SunPathPaths.place_scene(key), true)));
            EditorBuildSettings.scenes = scenes.ToArray();
            string list = string.Join(", ", scenes.Select((item, index) => index + " " + System.IO.Path.GetFileNameWithoutExtension(item.path)));
            Debug.Log("SUNPATH_SCENES build list: " + list);
            return list;
        }

        // ------------------------------------------------------------------ Reference captures
        // Opens Core + Place_<key> in edit mode, sets 21 June and points the camera:
        //   view     10:00, the place's best view       sunrise  3 min after sunrise, at the sun
        //   midday   solar noon, at the sun (≤ 45° up)  sunset   3 min before sunset, at the sun
        // The Unity CLI then renders the camera:  capture game_view --source camera --camera "Main Camera"
        public const int capture_day = 172;

        public static string prepare_view(string key, string shot)
        {
            EditorSceneManager.OpenScene(SunPathPaths.core_scene, OpenSceneMode.Single);
            Scene place_scene = EditorSceneManager.OpenScene(SunPathPaths.place_scene(key), OpenSceneMode.Additive);
            AppState state = UnityEngine.Object.FindFirstObjectByType<AppState>();
            SkyController sky = UnityEngine.Object.FindFirstObjectByType<SkyController>();
            SunPathBuilder sun_paths = UnityEngine.Object.FindFirstObjectByType<SunPathBuilder>();
            LandmarkLabels labels = UnityEngine.Object.FindFirstObjectByType<LandmarkLabels>();
            Camera camera = GameObject.FindWithTag("MainCamera").GetComponent<Camera>();
            PlaceDefinition definition = place_scene.GetRootGameObjects().Select(root => root.GetComponentInChildren<PlaceDefinition>(true)).FirstOrDefault(found => found != null);
            if (state == null || sky == null || camera == null || definition == null) throw new Exception("prepare_view: scene objects missing for " + key);

            LocationFile data = definition.get_data();
            SunPosition.Place place = data.place();
            Func<float, float> skyline = azimuth => data.skyline_at(azimuth);
            float minutes;
            switch (shot)
            {
                case "view": minutes = 600f; break;
                case "sunrise": if (!SunTimes.find_rise(place, skyline, capture_day, out minutes)) throw new Exception(key + ": no sunrise on day " + capture_day); minutes += 3f; break;
                case "midday": minutes = SunTimes.solar_noon(place, capture_day); break;
                case "sunset": if (!SunTimes.find_set(place, skyline, capture_day, out minutes)) throw new Exception(key + ": no sunset on day " + capture_day); minutes -= 3f; break;
                default: throw new ArgumentException("shot must be view, sunrise, midday or sunset");
            }
            state.place_key = key;
            state.set_time(capture_day, minutes);
            sky.apply_place(definition);
            sky.refresh();
            sun_paths.rebuild_now();
            labels.build(data);
            float azimuth_degrees = shot == "view" ? data.location.view_azimuth_degrees : sky.current_sun.azimuth_degrees;
            float elevation_degrees = shot == "view" ? 2f : Mathf.Clamp(sky.current_sun.elevation_degrees, 0f, 45f);
            camera.transform.parent.rotation = Quaternion.identity;
            camera.transform.localRotation = Quaternion.Euler(-elevation_degrees, azimuth_degrees, 0f);
            return key + " " + shot + " " + SunTimes.clock(minutes) + " sun " + sky.current_sun.elevation_degrees.ToString("0.0") + "° at " + sky.current_sun.azimuth_degrees.ToString("0") + "°";
        }

        // For the Editor menu and the classic command line (-executeMethod needs a void method;
        // an exception fails the run).
        [MenuItem("Sun Path/Build materials and scenes")]
        public static void build_all_from_command_line()
        {
            Debug.Log("SUNPATH_BUILD " + build_all());
        }
    }
}
