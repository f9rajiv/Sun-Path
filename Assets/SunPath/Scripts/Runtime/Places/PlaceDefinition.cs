// Sits on the root object of every Place_<key> scene. PlaceLoader finds it after the scene
// loads and hands it to SkyController, LandmarkLabels and SunPathBuilder.
// All fields are filled by ProjectBuilder; never edit them by hand.
using UnityEngine;

namespace SunPath
{
    public class PlaceDefinition : MonoBehaviour
    {
        public string key;
        public TextAsset location_json;      // Data/Locations/<key>/location.json
        public TextAsset props_json;         // Data/Locations/<key>/props.json
        public Material sky_material;        // Materials/Generated/M_Sky_<key>.mat
        public Vector3 city_glow;            // azimuth, width, strength (PlaceCatalog.city_glow)

        LocationFile parsed;

        public LocationFile get_data()
        {
            if (parsed == null && location_json != null) parsed = LocationFile.from_text_asset(location_json);
            return parsed;
        }
    }
}
