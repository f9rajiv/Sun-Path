// Import rules, applied automatically whenever these files are imported or re-imported.
// They encode the import settings of the Unity port guide, so nobody has to click them:
//   strip textures: no resizing (Non-Power-of-2 = None), U repeat / V clamp, max 4096,
//     colour = sRGB + ASTC 6x6 on Android; surface/lights/horizon = linear data, uncompressed;
//     horizon maps without mipmaps;
//   hour atlas: sRGB, alpha is transparency, clamp;
//   models (library, near ground): metres, no cameras/lights/animation, no materials
//     (ProjectBuilder assigns M_VertexColorLit), vertex colours kept.
// Bump "version" when a rule changes so Unity re-imports the affected files.
using System.IO;
using UnityEditor;
using UnityEngine;

namespace SunPath.EditorTools
{
    public class SunPathAssetPostprocessor : AssetPostprocessor
    {
        const uint version = 2;   // 2: the Frugal VR @ Oulu logo rule (Phase 7b)

        public override uint GetVersion() => version;

        static bool is_strip_texture(string path) => path.StartsWith(SunPathPaths.data) && path.Contains("/Strip/") && path.EndsWith(".png");
        static bool is_model(string path) => (path.StartsWith(SunPathPaths.models) || path.StartsWith(SunPathPaths.data)) && path.EndsWith(".fbx");

        void OnPreprocessTexture()
        {
            var importer = (TextureImporter)assetImporter;
            if (is_strip_texture(assetPath)) configure_strip(importer, Path.GetFileNameWithoutExtension(assetPath));
            else if (assetPath == SunPathPaths.hour_atlas) configure_hour_atlas(importer);
            else if (assetPath == SunPathPaths.logo) configure_logo(importer);
        }

        static void configure_strip(TextureImporter importer, string file_name)
        {
            bool is_color = file_name.StartsWith("strip_color");
            bool is_horizon = file_name.StartsWith("strip_horizon");
            importer.textureType = TextureImporterType.Default;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.wrapModeU = TextureWrapMode.Repeat;
            importer.wrapModeV = TextureWrapMode.Clamp;
            importer.filterMode = FilterMode.Bilinear;
            importer.anisoLevel = 1;
            importer.maxTextureSize = 4096;
            importer.alphaSource = TextureImporterAlphaSource.FromInput;
            importer.alphaIsTransparency = false;
            importer.isReadable = false;
            importer.sRGBTexture = is_color;
            importer.mipmapEnabled = !is_horizon;
            importer.textureCompression = is_color ? TextureImporterCompression.Compressed : TextureImporterCompression.Uncompressed;
            TextureImporterPlatformSettings android = importer.GetPlatformTextureSettings("Android");
            android.overridden = true;
            android.maxTextureSize = 4096;
            android.format = is_color ? TextureImporterFormat.ASTC_6x6 : TextureImporterFormat.RGBA32;
            android.compressionQuality = 50;
            importer.SetPlatformTextureSettings(android);
        }

        static void configure_hour_atlas(TextureImporter importer)
        {
            importer.textureType = TextureImporterType.Default;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.filterMode = FilterMode.Bilinear;
            importer.sRGBTexture = true;
            importer.alphaSource = TextureImporterAlphaSource.FromInput;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = true;
            importer.maxTextureSize = 1024;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            TextureImporterPlatformSettings android = importer.GetPlatformTextureSettings("Android");
            android.overridden = true;
            android.maxTextureSize = 1024;
            android.format = TextureImporterFormat.RGBA32;
            importer.SetPlatformTextureSettings(android);
        }

        // The start card's logo (Phase 7b): drawn as it is, so no compression artefacts and no
        // resizing of a wordmark; RGBA32 on Android for the same reason.
        static void configure_logo(TextureImporter importer)
        {
            importer.textureType = TextureImporterType.Default;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.filterMode = FilterMode.Bilinear;
            importer.sRGBTexture = true;
            importer.alphaSource = TextureImporterAlphaSource.FromInput;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = true;
            importer.maxTextureSize = 1024;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            TextureImporterPlatformSettings android = importer.GetPlatformTextureSettings("Android");
            android.overridden = true;
            android.maxTextureSize = 1024;
            android.format = TextureImporterFormat.RGBA32;
            importer.SetPlatformTextureSettings(android);
        }

        void OnPreprocessModel()
        {
            if (!is_model(assetPath)) return;
            var importer = (ModelImporter)assetImporter;
            importer.globalScale = 1f;
            importer.useFileScale = true;
            importer.bakeAxisConversion = false;
            importer.importCameras = false;
            importer.importLights = false;
            importer.importVisibility = false;
            importer.importBlendShapes = false;
            importer.importAnimation = false;
            importer.animationType = ModelImporterAnimationType.None;
            importer.materialImportMode = ModelImporterMaterialImportMode.None;
            importer.importNormals = ModelImporterNormals.Import;
            importer.isReadable = false;
            importer.meshCompression = ModelImporterMeshCompression.Off;
            importer.optimizeMeshPolygons = true;
            importer.optimizeMeshVertices = true;
            importer.addCollider = false;
        }
    }
}
