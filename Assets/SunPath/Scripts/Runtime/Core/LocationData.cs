// The parts of Data/Locations/<key>/location.json and props.json that Unity needs.
// Field names match the JSON keys exactly, so JsonUtility fills them directly.
// Unknown JSON keys (near_field arrays, counts...) are ignored by JsonUtility.
using System;
using UnityEngine;

namespace SunPath
{
    [Serializable]
    public class LocationFile
    {
        public LocationInfo location;
        public Viewpoint viewpoint;
        public StripInfo strip;
        public float[] skyline_degrees;   // highest land angle per 0.25° of azimuth (1440 values, index 0 = north)
        public Landmark[] landmarks;

        public static LocationFile from_json(string json)
        {
            return JsonUtility.FromJson<LocationFile>(json);
        }

        public static LocationFile from_text_asset(TextAsset json_file)
        {
            return from_json(json_file.text);
        }

        public float skyline_at(float azimuth_degrees)
        {
            if (skyline_degrees == null || skyline_degrees.Length == 0) return 0f;
            int count = skyline_degrees.Length;
            int index = Mathf.FloorToInt(Mathf.Repeat(azimuth_degrees, 360f) / 360f * count) % count;
            return skyline_degrees[index];
        }

        public SunPosition.Place place()
        {
            return new SunPosition.Place
            {
                latitude = viewpoint.latitude,
                longitude = viewpoint.longitude,
                standard_offset_hours = location.time_zone.standard_offset_hours,
                summer_rule = location.time_zone.summer_rule,
            };
        }
    }

    [Serializable]
    public class LocationInfo
    {
        public string key, name, place, country;
        public TimeZoneInfo time_zone;
        public float view_azimuth_degrees;
        public AirInfo air;
        public string[] facts;
    }

    [Serializable]
    public class TimeZoneInfo
    {
        public string label;
        public float standard_offset_hours;
        public string summer_rule;   // "eu" = EU summer time, "none" = no summer time
    }

    [Serializable]
    public class AirInfo
    {
        public float haze_distance_m;
        public float valley_air;
        public float thin_air;       // 1 at Everest: darker, bluer sky
    }

    [Serializable]
    public class Viewpoint
    {
        public float latitude, longitude, ground_elevation_m, eye_elevation_m;
    }

    [Serializable]
    public class StripInfo
    {
        public int width_px, height_px;
        public float bottom_degrees, top_degrees, left_azimuth_degrees;
        public float distance_near_m, distance_far_m, horizon_low_degrees, horizon_high_degrees;
    }

    [Serializable]
    public class Landmark
    {
        public string name, kind;          // kind: "peak", "tower", "place"
        public float azimuth, elevation, distance_km;
    }

    // props.json: library models around the viewer ("props", placed as real 3D by ProjectBuilder)
    // and library models already baked into the strip ("baked_models", reference only).
    [Serializable]
    public class PlacedModel
    {
        public string model;              // file name in Assets/SunPath/Models without ".fbx"
        public float x, y, z;             // metres from the eyes: x = east, y = north, z = up
        public float heading;             // degrees clockwise from north that the model's front faces
        public float scale = 1f;

        public Vector3 unity_position => new Vector3(x, z, y);
        public Quaternion unity_rotation => Quaternion.Euler(0f, heading, 0f);
        public Vector3 unity_scale => Vector3.one * (scale > 0f ? scale : 1f);
    }

    [Serializable]
    public class PropFile
    {
        public PlacedModel[] props = new PlacedModel[0];
        public PlacedModel[] baked_models = new PlacedModel[0];

        public static PropFile from_json(string json)
        {
            return JsonUtility.FromJson<PropFile>(json);
        }
    }
}
