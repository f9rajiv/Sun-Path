// NOAA solar position: the same equations as the web prototype (site/sun_path_vr.html).
// Axes used everywhere in Sun Path: x = east, y = up, z = north (metres), origin = the viewer's eyes.
// Azimuth: 0 = north, 90 = east (clockwise seen from above) = Unity's yaw angle.
using UnityEngine;

namespace SunPath
{
    public static class SunPosition
    {
        // Day numbers 1..365 refer to this (non-leap) year. Summer-time dates depend on it.
        public const int calendar_year = 2026;

        public struct Place
        {
            public float latitude;
            public float longitude;
            public float standard_offset_hours;   // 2 for Finland, -6 for Mexico City, 5.5 for India, 5.75 for Nepal
            public string summer_rule;             // "eu" (last Sunday of March .. last Sunday of October) or "none"
        }

        public struct SunSky
        {
            public float elevation_degrees;        // apparent (includes refraction)
            public float azimuth_degrees;          // 0 = north, 90 = east
            public float equation_of_time_minutes;
        }

        public static int day_of_year(int month, int day)
        {
            return new System.DateTime(calendar_year, month, day).DayOfYear;
        }

        static int last_sunday_day_of_year(int month)
        {
            var last_day = new System.DateTime(calendar_year, month, System.DateTime.DaysInMonth(calendar_year, month));
            return last_day.AddDays(-(int)last_day.DayOfWeek).DayOfYear;
        }

        public static bool is_summer_time(Place place, int day)
        {
            return place.summer_rule == "eu" && day >= last_sunday_day_of_year(3) && day < last_sunday_day_of_year(10);
        }

        public static float utc_offset_hours(Place place, int day)
        {
            return place.standard_offset_hours + (is_summer_time(place, day) ? 1f : 0f);
        }

        public static SunSky solar_position(Place place, int day, float local_minutes)
        {
            float utc_minutes = local_minutes - utc_offset_hours(place, day) * 60f;
            float gamma = 2f * Mathf.PI / 365f * (day - 1 + (utc_minutes / 60f - 12f) / 24f);
            float equation_of_time = 229.18f * (0.000075f + 0.001868f * Mathf.Cos(gamma) - 0.032077f * Mathf.Sin(gamma)
                - 0.014615f * Mathf.Cos(2 * gamma) - 0.040849f * Mathf.Sin(2 * gamma));
            float declination = 0.006918f - 0.399912f * Mathf.Cos(gamma) + 0.070257f * Mathf.Sin(gamma) - 0.006758f * Mathf.Cos(2 * gamma)
                + 0.000907f * Mathf.Sin(2 * gamma) - 0.002697f * Mathf.Cos(3 * gamma) + 0.00148f * Mathf.Sin(3 * gamma);
            float hour_angle = ((utc_minutes + equation_of_time + 4f * place.longitude) / 4f - 180f) * Mathf.Deg2Rad;
            float latitude = place.latitude * Mathf.Deg2Rad;
            float cos_zenith = Mathf.Sin(latitude) * Mathf.Sin(declination) + Mathf.Cos(latitude) * Mathf.Cos(declination) * Mathf.Cos(hour_angle);
            float elevation = Mathf.Asin(Mathf.Clamp(cos_zenith, -1f, 1f)) * Mathf.Rad2Deg;
            float azimuth_from_south = Mathf.Atan2(Mathf.Sin(hour_angle), Mathf.Cos(hour_angle) * Mathf.Sin(latitude) - Mathf.Tan(declination) * Mathf.Cos(latitude));
            return new SunSky
            {
                elevation_degrees = apparent_elevation(elevation),
                azimuth_degrees = Mathf.Repeat(azimuth_from_south * Mathf.Rad2Deg + 180f, 360f),
                equation_of_time_minutes = equation_of_time,
            };
        }

        // Atmospheric refraction (Saemundsson) added to the geometric elevation.
        public static float apparent_elevation(float geometric)
        {
            if (geometric < -1.9f) return geometric;
            return geometric + 1.02f / Mathf.Tan((geometric + 10.3f / (geometric + 5.11f)) * Mathf.Deg2Rad) / 60f;
        }

        public static float solar_noon_minutes(Place place, int day)
        {
            float estimate = 720f - 4f * place.longitude + utc_offset_hours(place, day) * 60f;
            return estimate - solar_position(place, day, estimate).equation_of_time_minutes;
        }

        // Unit vector toward a sky direction: x = east, y = up, z = north.
        public static Vector3 direction(float azimuth_degrees, float elevation_degrees)
        {
            float azimuth = azimuth_degrees * Mathf.Deg2Rad;
            float elevation = elevation_degrees * Mathf.Deg2Rad;
            return new Vector3(Mathf.Cos(elevation) * Mathf.Sin(azimuth), Mathf.Sin(elevation), Mathf.Cos(elevation) * Mathf.Cos(azimuth));
        }

        // Inverse of direction(): azimuth 0..360 and elevation -90..90 of a vector.
        public static void to_azimuth_elevation(Vector3 vector, out float azimuth_degrees, out float elevation_degrees)
        {
            Vector3 unit = vector.normalized;
            azimuth_degrees = Mathf.Repeat(Mathf.Atan2(unit.x, unit.z) * Mathf.Rad2Deg, 360f);
            elevation_degrees = Mathf.Asin(Mathf.Clamp(unit.y, -1f, 1f)) * Mathf.Rad2Deg;
        }
    }
}
