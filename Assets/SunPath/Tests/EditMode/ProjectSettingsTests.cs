// Phase 2 gate. The project was configured with the Unity CLI (plan §7 and Phase 2): the
// packages of the reference project ~/Myproject1 with the Cardboard DPI-calibration fork,
// its XR, Gradle and player settings, plus the Sun Path additions (Gaze layer, tuned URP
// Mobile asset, one Android build profile). These tests only READ the project; if one
// fails, fix the setting with the CLI command named in the message, never in this file.
using System;
using System.IO;
using System.Linq;
using NUnit.Framework;
using SunPath.EditorTools;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.XR.Management;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.XR.Management;
using PackageInfo = UnityEditor.PackageManager.PackageInfo;

namespace SunPath.Tests
{
    public class ProjectSettingsTests
    {
        const string fork_package = "com.vrsystems.cardboard-calibration";
        const string cardboard_loader_type = "Google.XR.Cardboard.XRLoader";
        const string tmp_settings = "Assets/TextMesh Pro/Resources/TMP Settings.asset";
        const string main_gradle_template = "Assets/Plugins/Android/mainTemplate.gradle";
        const string gradle_properties_template = "Assets/Plugins/Android/gradleTemplate.properties";

        static readonly string[] cardboard_gradle_dependencies =
        {
            "implementation 'androidx.appcompat:appcompat:1.6.1'",
            "implementation 'com.google.android.gms:play-services-vision:20.1.3'",
            "implementation 'com.google.android.material:material:1.12.0'",
            "implementation 'com.google.protobuf:protobuf-javalite:3.19.4'",
        };

        [Test]
        public void calibration_fork_of_cardboard_is_installed()
        {
            Assert.NotNull(PackageInfo.FindForAssetPath("Packages/" + fork_package + "/package.json"),
                fork_package + " missing: unity command package add --name https://github.com/epyyny/Cardboard-Calibration-Tool.git#e2f0fb3e8b856bb3630f429424a0b5a30110b27e --confirm --wait");
            Assert.IsNull(PackageInfo.FindForAssetPath("Packages/com.google.xr.cardboard/package.json"),
                "the official com.google.xr.cardboard must NOT be installed: the fork replaces it (same assembly name)");
            Assert.NotNull(AssetDatabase.LoadAssetAtPath<SceneAsset>(SunPathPaths.ruler_x_scene), "ruler X scene");
            Assert.NotNull(AssetDatabase.LoadAssetAtPath<SceneAsset>(SunPathPaths.ruler_y_scene), "ruler Y scene");
            foreach (string type_name in new[] { "DPICalculator", "DisableVR", "SceneSwap", "Google.XR.Cardboard.XRLoader" })
                Assert.NotNull(Type.GetType(type_name + ", Google.XR.Cardboard"), type_name + " (the fork's runtime types that Sun Path relies on)");
        }

        [Test]
        public void reference_packages_and_the_cli_bridge_are_installed()
        {
            foreach (string name in new[] { "com.unity.inputsystem", "com.unity.render-pipelines.universal", "com.unity.ugui", "com.unity.test-framework", "com.unity.xr.management" })
                Assert.NotNull(PackageInfo.FindForAssetPath("Packages/" + name + "/package.json"), name);
            Assert.NotNull(PackageInfo.FindForAssetPath("Packages/com.unity.pipeline/package.json"),
                "com.unity.pipeline (lets the Unity CLI drive the Editor): unity pipeline install --project-path \"$P\"");
        }

        [Test]
        public void cardboard_loader_is_enabled_for_android()
        {
            EditorBuildSettings.TryGetConfigObject(XRGeneralSettings.k_SettingsKey, out XRGeneralSettingsPerBuildTarget per_target);
            Assert.NotNull(per_target, "XR settings not registered: copy Assets/XR from Myproject1 and register it (Phase 2, step 4)");
            XRGeneralSettings android = per_target.SettingsForBuildTarget(BuildTargetGroup.Android);
            Assert.NotNull(android, "no XR settings for Android");
            Assert.IsTrue(android.InitManagerOnStart, "Initialize XR on Startup (Android)");
            Assert.IsTrue(android.Manager != null && android.Manager.activeLoaders.Any(loader => loader != null && loader.GetType().FullName == cardboard_loader_type),
                "Project Settings > XR Plug-in Management > Android > Cardboard XR Plugin");
        }

        [Test]
        public void android_build_profile_exists()
        {
            Assert.NotNull(AssetDatabase.LoadMainAssetAtPath(SunPathPaths.build_profile),
                SunPathPaths.build_profile + " missing: unity command build create_profile --name SunPath_Android --platform Android --activate true");
            Assert.AreEqual(BuildTarget.Android, EditorUserBuildSettings.activeBuildTarget, "active build target: unity command build.target switch --target Android --confirm");
        }

        [Test]
        public void player_settings_match_the_reference()
        {
            Assert.AreEqual("Sun around the Globe", PlayerSettings.productName, "product name (team decision, 7 Dec 2026)");
            Assert.AreEqual("University of Oulu", PlayerSettings.companyName, "company name");
            Assert.AreEqual("fi.oulu.sunpath", PlayerSettings.GetApplicationIdentifier(NamedBuildTarget.Android), "package name");
            Assert.AreEqual(ColorSpace.Linear, PlayerSettings.colorSpace, "colour space");
            Assert.AreEqual(ScriptingImplementation.IL2CPP, PlayerSettings.GetScriptingBackend(NamedBuildTarget.Android), "scripting backend");
            Assert.IsTrue((PlayerSettings.Android.targetArchitectures & AndroidArchitecture.ARM64) != 0, "ARM64");
            Assert.GreaterOrEqual((int)PlayerSettings.Android.minSdkVersion, 27, "minimum API level (Myproject1: 27)");
            Assert.AreEqual(UIOrientation.LandscapeRight, PlayerSettings.defaultInterfaceOrientation, "orientation (calibration fork README)");
            Assert.IsFalse(PlayerSettings.GetUseDefaultGraphicsAPIs(BuildTarget.Android), "graphics APIs set by hand");
            CollectionAssert.AreEqual(new[] { GraphicsDeviceType.OpenGLES3 }, PlayerSettings.GetGraphicsAPIs(BuildTarget.Android), "OpenGLES3 only (calibration fork README)");
            Assert.IsTrue(PlayerSettings.Android.forceInternetPermission, "Internet access required (viewer QR codes)");
            Assert.IsFalse(EditorUserBuildSettings.buildAppBundle, "build an APK, not an AAB");
        }

        [Test]
        public void new_input_system_is_active()
        {
#if ENABLE_INPUT_SYSTEM
            Assert.Pass();
#else
            Assert.Fail("Active Input Handling must be 'Input System Package (New)'");
#endif
        }

        [Test]
        public void gaze_layer_exists()
        {
            Assert.AreEqual(8, LayerMask.NameToLayer(ProjectBuilder.gaze_layer_name),
                "unity command settings.tags_layers set --settings '{\"set-layers\":[{\"index\":8,\"name\":\"Gaze\"}]}' --confirm");
        }

        [Test]
        public void textmesh_pro_and_gradle_templates_are_present()
        {
            Assert.IsTrue(File.Exists(tmp_settings), tmp_settings + " (TMP Essential Resources)");
            string main = File.ReadAllText(main_gradle_template);
            foreach (string line in cardboard_gradle_dependencies) StringAssert.Contains(line, main);
            string properties = File.ReadAllText(gradle_properties_template);
            StringAssert.Contains("android.useAndroidX=true", properties);
            StringAssert.Contains("android.enableJetifier=true", properties);
        }

        [Test]
        public void mobile_render_pipeline_is_tuned_for_cardboard()
        {
            RenderPipelineAsset pipeline = GraphicsSettings.defaultRenderPipeline;
            Assert.NotNull(pipeline, "a URP asset must be active");
            Assert.AreEqual(SunPathPaths.mobile_render_pipeline, AssetDatabase.GetAssetPath(pipeline), "default render pipeline = Mobile_RPAsset");
            var serialized = new SerializedObject(pipeline);
            Assert.IsFalse(serialized.FindProperty("m_SupportsHDR").boolValue, "HDR off");
            Assert.AreEqual(2, serialized.FindProperty("m_MSAA").intValue, "MSAA 2x");
            Assert.IsFalse(serialized.FindProperty("m_MainLightShadowsSupported").boolValue, "no shadows");
            Assert.IsFalse(serialized.FindProperty("m_RequireDepthTexture").boolValue, "no depth texture");
            Assert.IsFalse(serialized.FindProperty("m_RequireOpaqueTexture").boolValue, "no opaque texture");
        }
    }
}
