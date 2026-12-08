// Phase 4 gate (shaders) and Phase 5 gate (generated materials and scenes).
using System.Linq;
using NUnit.Framework;
using SunPath.EditorTools;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SunPath.Tests
{
    public class ShaderTests
    {
        [Test]
        public void sun_path_shaders_compile()
        {
            foreach (string name in new[] { "SunPath/SkyAndHorizonStrip", "SunPath/SunPathUnlit", "SunPath/VertexColorLit", "SunPath/UnlitColor", "SunPath/OverlayUnlit" })
            {
                Shader shader = Shader.Find(name);
                Assert.NotNull(shader, name + " not found");
                Assert.IsFalse(ShaderUtil.ShaderHasError(shader), name + " has compile errors (see the Console / Editor log)");
                Assert.IsTrue(shader.isSupported, name + " is not supported on this graphics API");
            }
        }
    }

    public class SceneTests
    {
        [Test]
        public void materials_are_complete()
        {
            foreach (string key in PlaceCatalog.keys)
            {
                var material = AssetDatabase.LoadAssetAtPath<Material>(SunPathPaths.sky_material(key));
                Assert.NotNull(material, key + " sky material");
                foreach (var (slot, _) in ProjectBuilder.sky_textures)
                    Assert.NotNull(material.GetTexture(slot), key + " sky material slot " + slot);
            }
            Assert.IsTrue(AssetDatabase.LoadAssetAtPath<Material>(ProjectBuilder.vertex_color_lit).enableInstancing, "GPU instancing on M_VertexColorLit");
            Assert.NotNull(AssetDatabase.LoadAssetAtPath<Material>(ProjectBuilder.sun_path).GetTexture("_MainTex"), "hour atlas on M_SunPath");
        }

        [Test]
        public void build_settings_list_rulers_core_then_places()
        {
            string[] paths = EditorBuildSettings.scenes.Where(scene => scene.enabled).Select(scene => scene.path).ToArray();
            Assert.AreEqual(3 + PlaceCatalog.keys.Length, paths.Length);
            Assert.AreEqual(SunPathPaths.ruler_x_scene, paths[0]);
            Assert.AreEqual(SunPathPaths.ruler_y_scene, paths[1]);
            Assert.AreEqual(SunPathPaths.core_scene, paths[2], "Core must be build index 2: the ruler scenes load index+1 and the fork starts XR for index > 1");
            for (int index = 0; index < PlaceCatalog.keys.Length; index++)
                Assert.AreEqual(SunPathPaths.place_scene(PlaceCatalog.keys[index]), paths[3 + index]);
        }

        [Test]
        public void core_scene_is_wired()
        {
            EditorSceneManager.OpenScene(SunPathPaths.core_scene, OpenSceneMode.Single);
            Assert.NotNull(Object.FindFirstObjectByType<AppState>(), "AppState");
            Camera camera = GameObject.FindWithTag("MainCamera").GetComponent<Camera>();
            Assert.NotNull(camera, "Main Camera");
            Assert.NotNull(camera.transform.parent, "the camera must sit under CameraRig");
            Assert.GreaterOrEqual(camera.farClipPlane, 1500f, "far clip must contain the 1000 m sky sphere");
            Assert.NotNull(camera.GetComponent<UnityEngine.InputSystem.XR.TrackedPoseDriver>(), "TrackedPoseDriver");
            Assert.NotNull(camera.GetComponent<GazePointer>().reticle_material, "GazePointer.reticle_material");
            Assert.NotNull(camera.GetComponent<ScreenFader>().overlay_material, "ScreenFader.overlay_material");

            var loader = Object.FindFirstObjectByType<PlaceLoader>();
            Assert.NotNull(loader, "PlaceLoader");
            Assert.NotNull(loader.sky, "PlaceLoader.sky");
            Assert.NotNull(loader.sun_paths, "PlaceLoader.sun_paths");
            Assert.NotNull(loader.labels, "PlaceLoader.labels");
            Assert.NotNull(loader.camera_rig, "PlaceLoader.camera_rig");
            var builder = Object.FindFirstObjectByType<SunPathBuilder>();
            Assert.NotNull(builder.ribbon_filter, "SunPathBuilder.ribbon_filter");
            Assert.NotNull(builder.marks_filter, "SunPathBuilder.marks_filter");
            var hub = Object.FindFirstObjectByType<HubMenu>();
            Assert.NotNull(hub.panel_material, "HubMenu.panel_material");
            Assert.NotNull(hub.time_controller, "HubMenu.time_controller");
            Assert.NotNull(hub.tour_runner, "HubMenu.tour_runner (Settings › Performance tour)");
            var tour = Object.FindFirstObjectByType<TourRunner>();
            Assert.NotNull(tour.performance, "TourRunner.performance");
            Assert.NotNull(tour.toast, "TourRunner.toast");
            Assert.NotNull(Object.FindFirstObjectByType<TimeController>().sky, "TimeController.sky");
            Assert.NotNull(Object.FindFirstObjectByType<SunTarget>(), "SunTarget");
            Assert.NotNull(Object.FindFirstObjectByType<Toast>().background_material, "Toast.background_material");
            Assert.NotNull(GameObject.Find("CardboardSession"), "CardboardSession");
            Assert.IsNull(Object.FindFirstObjectByType<Light>(), "no Unity lights: Sun Path shaders light themselves");
        }

        [Test]
        public void place_scenes_are_complete()
        {
            foreach (string key in PlaceCatalog.keys)
            {
                Scene scene = EditorSceneManager.OpenScene(SunPathPaths.place_scene(key), OpenSceneMode.Single);
                PlaceDefinition definition = scene.GetRootGameObjects().Select(root => root.GetComponentInChildren<PlaceDefinition>(true)).FirstOrDefault(found => found != null);
                Assert.NotNull(definition, key + " PlaceDefinition");
                Assert.AreEqual(key, definition.key);
                Assert.NotNull(definition.location_json, key + " location_json");
                Assert.NotNull(definition.props_json, key + " props_json");
                Assert.NotNull(definition.sky_material, key + " sky_material");
                Assert.NotNull(definition.get_data(), key + " location.json parses");

                Transform root = definition.transform;
                Assert.NotNull(root.Find("SkySphere"), key + " SkySphere");
                Assert.AreEqual(2000f, root.Find("SkySphere").localScale.x, 0.01f, key + " sky sphere radius 1000 m");
                Assert.NotNull(root.Find("NearGround"), key + " NearGround");
                int expected_props = PropFile.from_json(definition.props_json.text).props.Length;
                Assert.AreEqual(expected_props, root.Find("Props").childCount, key + " props placed");
                foreach (MeshRenderer renderer in root.Find("NearGround").GetComponentsInChildren<MeshRenderer>(false))
                    Assert.AreEqual("SunPath/VertexColorLit", renderer.sharedMaterial.shader.name, key + " " + renderer.name);
                Assert.IsNull(Object.FindFirstObjectByType<Camera>(), key + ": place scenes must not contain a camera");
            }
        }
    }
}
