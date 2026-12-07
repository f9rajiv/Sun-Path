// Fixed facts about the five places that are not in location.json.
// One place = one viewpoint = one baked strip = one Place_<key> scene = one menu button.
// Chennai is ONE place: a collage around the Mylapore temple tank that shows the temple,
// Chennai Central, the Marina shore and lighthouse and the Shore Temple together.
using UnityEngine;

namespace SunPath
{
    public static class PlaceCatalog
    {
        // Order = order of the place buttons and of the Place_<key> scenes in Build Settings (index 3..7).
        public static readonly string[] keys = { "oulu", "helsinki", "everest", "mexico_city", "chennai" };

        public static string scene_name(string key) => "Place_" + key;

        // The place names come from the strings file (Phase 7b); in English they are unchanged.
        public static string title(string key)
        {
            string text_key = "place.title." + key;
            return Localization.has_text(text_key) ? Localization.text(text_key) : key;
        }

        // Night sky glow from the city: azimuth of the glow centre, width (degrees), strength.
        // Same table as the web prototype (city_glow in site/sun_path_vr.html).
        public static Vector3 city_glow(string key) => key switch
        {
            "oulu" => new Vector3(115f, 40f, 0.5f),
            "helsinki" => new Vector3(10f, 70f, 0.9f),
            "everest" => new Vector3(0f, 30f, 0f),
            "mexico_city" => new Vector3(90f, 50f, 1f),
            "chennai" => new Vector3(290f, 160f, 1f),     // city all around except the sea in the east
            _ => new Vector3(0f, 60f, 0.5f),
        };

        // Short time-zone name shown on the menu, e.g. "EEST" in Finnish summer.
        public static string zone_name(string key, LocationFile location, int day)
        {
            SunPosition.Place place = location.place();
            if (place.summer_rule == "eu") return SunPosition.is_summer_time(place, day) ? "EEST" : "EET";
            return key switch
            {
                "mexico_city" => "CST",
                "chennai" => "IST",
                "everest" => "NPT",
                _ => location.location.time_zone.label,
            };
        }
    }
}
