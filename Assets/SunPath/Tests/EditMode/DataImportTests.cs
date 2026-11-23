// Phase 3 gate. The Sun Path data is in the project, complete, and imported with the right
// settings (see SunPathAssetPostprocessor), and the models face the right way.
using System.IO;
using System.Linq;
using NUnit.Framework;
using SunPath.EditorTools;
using UnityEditor;
using UnityEngine;

namespace SunPath.Tests
{
    public class DataImportTests
    {
        static readonly string[] strip_files =
        {
            "strip_color_north_half.png", "strip_color_south_half.png", "strip_surface_north_half.png", "strip_surface_south_half.png",
            "strip_lights.png", "strip_horizon_a.png", "strip_horizon_b.png",
        };

        static LocationFile location(string key)
        {
            var json = AssetDatabase.LoadAssetAtPath<TextAsset>(SunPathPaths.location_json(key));
            Assert.NotNull(json, "missing " + SunPathPaths.location_json(key));
            return LocationFile.from_text_asset(json);
        }

        [Test]
        public void every_place_has_its_files()
        {
            foreach (string key in PlaceCatalog.keys)
            {
                Assert.NotNull(AssetDatabase.LoadAssetAtPath<TextAsset>(SunPathPaths.props_json(key)), key + " props.json");
                Assert.NotNull(AssetDatabase.LoadAssetAtPath<GameObject>(SunPathPaths.near_ground(key)), key + " near_ground.fbx");
                foreach (string file in strip_files)
                    Assert.NotNull(AssetDatabase.LoadAssetAtPath<Texture2D>(SunPathPaths.strip_texture(key, file)), key + " " + file);
            }
            Assert.NotNull(AssetDatabase.LoadAssetAtPath<Texture2D>(SunPathPaths.hour_atlas), "hour_atlas.png");
        }

        [Test]
        public void location_files_parse()
        {
            foreach (string key in PlaceCatalog.keys)
            {
                LocationFile data = location(key);
                Assert.AreEqual(key, data.location.key, key);
                Assert.AreEqual(1440, data.skyline_degrees.Length, key + " skyline samples");
                Assert.AreEqual(6144, data.strip.width_px, key + " strip width");
                Assert.Greater(data.location.air.haze_distance_m, 0f, key + " haze");
                Assert.IsNotEmpty(data.location.facts, key + " facts");
                Assert.IsTrue(data.location.time_zone.summer_rule == "eu" || data.location.time_zone.summer_rule == "none", key + " summer rule");
                Assert.IsNotEmpty(data.landmarks, key + " landmarks");
            }
        }

        [Test]
        public void every_prop_model_exists()
        {
            foreach (string key in PlaceCatalog.keys)
            {
                var text = AssetDatabase.LoadAssetAtPath<TextAsset>(SunPathPaths.props_json(key));
                PropFile props = PropFile.from_json(text.text);
                foreach (PlacedModel prop in props.props ?? new PlacedModel[0])
                    Assert.NotNull(AssetDatabase.LoadAssetAtPath<GameObject>(SunPathPaths.model(prop.model)), key + ": model " + prop.model);
            }
        }

        [Test]
        public void strip_textures_are_imported_as_data()
        {
            foreach (string key in PlaceCatalog.keys)
            {
                foreach (string file in strip_files)
                {
                    string path = SunPathPaths.strip_texture(key, file);
                    var importer = (TextureImporter)AssetImporter.GetAtPath(path);
                    bool is_color = file.StartsWith("strip_color");
                    bool is_horizon = file.StartsWith("strip_horizon");
                    Assert.AreEqual(TextureImporterNPOTScale.None, importer.npotScale, path);
                    Assert.AreEqual(is_color, importer.sRGBTexture, path + " sRGB");
                    Assert.AreEqual(!is_horizon, importer.mipmapEnabled, path + " mipmaps");
                    Assert.AreEqual(TextureWrapMode.Repeat, importer.wrapModeU, path + " wrap U");
                    Assert.AreEqual(TextureWrapMode.Clamp, importer.wrapModeV, path + " wrap V");
                    TextureImporterPlatformSettings android = importer.GetPlatformTextureSettings("Android");
                    Assert.IsTrue(android.overridden, path + " Android override");
                    Assert.AreEqual(is_color ? TextureImporterFormat.ASTC_6x6 : TextureImporterFormat.RGBA32, android.format, path + " Android format");
                    // Unity must not resize them (the shader maps pixels to exact angles).
                    var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
                    Vector2Int source = png_size(path);
                    Assert.AreEqual(source.x, texture.width, path + " width changed on import");
                    Assert.AreEqual(source.y, texture.height, path + " height changed on import");
                    Assert.LessOrEqual(texture.width, 4096, path + " wider than old phones allow");
                }
            }
        }

        [Test]
        public void models_are_imported_in_metres_without_materials()
        {
            string[] model_paths = Directory.GetFiles(SunPathPaths.models, "*.fbx").Select(path => path.Replace('\\', '/')).ToArray();
            // 26, not the 27 of the plan: unity_export/Assets/Models and its models.json both hold
            // 26 models, and every model any props.json names is among them (checked Phase 3).
            Assert.GreaterOrEqual(model_paths.Length, 26, "library models");
            foreach (string path in model_paths)
            {
                var importer = (ModelImporter)AssetImporter.GetAtPath(path);
                Assert.AreEqual(ModelImporterMaterialImportMode.None, importer.materialImportMode, path);
                Assert.IsTrue(importer.useFileScale, path);
                Assert.AreEqual(1f, importer.globalScale, 1e-6f, path);
            }
        }

        // Where a point of a prefab ends up once ProjectBuilder places it. The builder replaces the
        // instance root's rotation with placed_rotation(), which is our yaw applied on top of the
        // FBX's own imported rotation, so a point measured in prefab space is simply turned by
        // import_yaw_fix_degrees. Asserting here on the placed orientation (rather than on the raw
        // prefab, which nothing in the project uses) still catches a mirrored FBX: mirroring flips
        // one axis only, and no single yaw can bring both arrows back.
        static Vector3 as_placed(Vector3 prefab_space_point)
        {
            return Quaternion.Euler(0f, ProjectBuilder.import_yaw_fix_degrees, 0f) * prefab_space_point;
        }

        // Every library model and near ground must END UP with north = +Z and east = +X.
        [Test]
        public void near_ground_points_north_along_plus_z()
        {
            foreach (string key in PlaceCatalog.keys)
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(SunPathPaths.near_ground(key));
                Transform north = prefab.GetComponentsInChildren<Transform>(true).FirstOrDefault(item => item.name.StartsWith("Compass_North"));
                Transform east = prefab.GetComponentsInChildren<Transform>(true).FirstOrDefault(item => item.name.StartsWith("Compass_East"));
                Assert.NotNull(north, key + " Compass_North");
                Assert.NotNull(east, key + " Compass_East");
                Vector3 north_center = as_placed(world_bounds(north).center);
                Vector3 east_center = as_placed(world_bounds(east).center);
                Assert.Greater(north_center.z, Mathf.Abs(north_center.x), key + ": the north arrow must point to +Z (if north is -Z AND east is -X, set ProjectBuilder.import_yaw_fix_degrees = 180)");
                Assert.Greater(east_center.x, Mathf.Abs(east_center.z), key + ": the east arrow must point to +X (if only this fails, the FBX is mirrored: re-export, do not rotate)");
            }
        }

        [Test]
        public void cow_model_faces_plus_z()
        {
            var cow = AssetDatabase.LoadAssetAtPath<GameObject>(SunPathPaths.model("cow_white"));
            Bounds bounds = world_bounds(cow.transform);
            Vector3 center = as_placed(bounds.center);
            Assert.Greater(center.z, 0.1f, "the cow's head (its front) must be toward +Z");
            Assert.Less(Mathf.Abs(center.x), 0.05f, "the cow must be centred on X");
            Assert.Greater(bounds.size.y, 1.0f, "the cow must stand upright, about 1.4 m high");
        }

        // Width and height from the PNG header (bytes 16..23, big-endian).
        static Vector2Int png_size(string path)
        {
            byte[] header = new byte[24];
            using (FileStream stream = File.OpenRead(path)) stream.Read(header, 0, 24);
            int width = (header[16] << 24) | (header[17] << 16) | (header[18] << 8) | header[19];
            int height = (header[20] << 24) | (header[21] << 16) | (header[22] << 8) | header[23];
            return new Vector2Int(width, height);
        }

        static Bounds world_bounds(Transform root)
        {
            MeshFilter[] filters = root.GetComponentsInChildren<MeshFilter>(true);
            Assert.IsNotEmpty(filters, root.name + " has no mesh");
            Bounds bounds = transform_bounds(filters[0]);
            foreach (MeshFilter filter in filters.Skip(1)) bounds.Encapsulate(transform_bounds(filter));
            return bounds;
        }

        static Bounds transform_bounds(MeshFilter filter)
        {
            Bounds local = filter.sharedMesh.bounds;
            Matrix4x4 matrix = filter.transform.localToWorldMatrix;
            var bounds = new Bounds(matrix.MultiplyPoint3x4(local.center), Vector3.zero);
            for (int corner = 0; corner < 8; corner++)
            {
                Vector3 offset = new Vector3((corner & 1) == 0 ? -1 : 1, (corner & 2) == 0 ? -1 : 1, (corner & 4) == 0 ? -1 : 1);
                bounds.Encapsulate(matrix.MultiplyPoint3x4(local.center + Vector3.Scale(local.extents, offset)));
            }
            return bounds;
        }
    }
}
