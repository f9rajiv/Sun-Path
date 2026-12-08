// Sunrise, sunset, noon and seasons for one place and day, measured against a horizon
// line: the real skyline of the place (mountains, buildings) or a flat horizon for tests.
// Port of find_skyline_crossing(), daylight_minutes() and the season list of the web prototype.
using System;
using System.Globalization;
using UnityEngine;

namespace SunPath
{
    public static class SunTimes
    {
        // Apparent elevation of the sun's centre when its top edge touches a flat sea horizon.
        public const float sea_horizon_degrees = -0.22f;

        public struct Season
        {
            public int day;
            public int index;                                              // into season_name / season_short
            public string name => from_list("season_name", index);         // "21 June (solstice)"
            public string short_name => from_list("season_short", index);  // "21 Jun", for the menu button
        }

        // The names come from the localized lists season_name / season_short, by the same index
        // (Phase 7b); in English they read exactly as before.
        public static readonly Season[] seasons =
        {
            new Season { day = SunPosition.day_of_year(3, 20), index = 0 },
            new Season { day = SunPosition.day_of_year(6, 21), index = 1 },
            new Season { day = SunPosition.day_of_year(9, 23), index = 2 },
            new Season { day = SunPosition.day_of_year(12, 21), index = 3 },
        };

        static string from_list(string list_key, int index)
        {
            string[] names = Localization.list(list_key);
            return index >= 0 && index < names.Length ? names[index] : "";
        }

        // Degrees the sun stands above the horizon line at that moment (negative = hidden).
        public static float clearance(SunPosition.Place place, Func<float, float> horizon_at, int day, float minutes)
        {
            SunPosition.SunSky sun = SunPosition.solar_position(place, day, minutes);
            return sun.elevation_degrees - horizon_at(sun.azimuth_degrees);
        }

        // First moment of the local day when the sun climbs over the horizon line.
        public static bool find_rise(SunPosition.Place place, Func<float, float> horizon_at, int day, out float minutes)
        {
            const float step = 2f;
            float previous = clearance(place, horizon_at, day, 0f);
            for (float time = step; time <= 1440f; time += step)
            {
                float current = clearance(place, horizon_at, day, time);
                if (previous < 0f && current >= 0f)
                {
                    minutes = refine(place, horizon_at, day, time - step, time);
                    return true;
                }
                previous = current;
            }
            minutes = 0f;
            return false;
        }

        // Last moment of the local day when the sun drops below the horizon line.
        public static bool find_set(SunPosition.Place place, Func<float, float> horizon_at, int day, out float minutes)
        {
            const float step = 2f;
            bool found = false;
            minutes = 0f;
            float previous = clearance(place, horizon_at, day, 0f);
            for (float time = step; time <= 1440f; time += step)
            {
                float current = clearance(place, horizon_at, day, time);
                if (previous >= 0f && current < 0f)
                {
                    minutes = refine(place, horizon_at, day, time - step, time);
                    found = true;
                }
                previous = current;
            }
            return found;
        }

        // Bisection between two times on opposite sides of the horizon line (to ~0.1 s).
        static float refine(SunPosition.Place place, Func<float, float> horizon_at, int day, float low, float high)
        {
            bool low_above = clearance(place, horizon_at, day, low) >= 0f;
            for (int iteration = 0; iteration < 20; iteration++)
            {
                float middle = (low + high) * 0.5f;
                bool middle_above = clearance(place, horizon_at, day, middle) >= 0f;
                if (middle_above == low_above) low = middle;
                else high = middle;
            }
            return (low + high) * 0.5f;
        }

        public static float solar_noon(SunPosition.Place place, int day)
        {
            return Mathf.Repeat(SunPosition.solar_noon_minutes(place, day), 1440f);
        }

        // Minutes of the day when the sun is above the horizon line.
        public static float daylight_minutes(SunPosition.Place place, Func<float, float> horizon_at, int day)
        {
            const float step = 2f;
            float total = 0f;
            for (float time = step * 0.5f; time < 1440f; time += step)
            {
                if (clearance(place, horizon_at, day, time) >= 0f) total += step;
            }
            return total;
        }

        public static Season next_season(int day)
        {
            foreach (Season season in seasons)
            {
                if (season.day > day) return season;
            }
            return seasons[0];
        }

        // The season the student is in now: the last one on or before today (before 20 March that
        // is still December's solstice, from the turn of the year).
        public static Season current_season(int day)
        {
            Season found = seasons[seasons.Length - 1];
            foreach (Season season in seasons)
            {
                if (season.day <= day) found = season;
            }
            return found;
        }

        // "21 Jun -> 23 Sep": where we are and where the Season button goes next.
        public static string season_step_label(int day)
        {
            return current_season(day).short_name + " \u2192 " + next_season(day).short_name;
        }

        // "06:37"
        public static string clock(float minutes)
        {
            int total = Mathf.FloorToInt(Mathf.Repeat(minutes, 1440f) + 0.5f) % 1440;
            return (total / 60).ToString("00") + ":" + (total % 60).ToString("00");
        }

        // "18 h 52 min"
        public static string duration(float minutes)
        {
            return Localization.duration(minutes);
        }

        public static string compass(float azimuth_degrees)
        {
            return Localization.compass_short(azimuth_degrees);
        }

        // "18 Nov" in English, "18.11." in Finnish
        public static string date_label(int day)
        {
            return Localization.date(day);
        }

        // Same wording as the web labels: "400 m away", "5.6 km away", "17 km away".
        public static string distance_label(float distance_km)
        {
            if (distance_km < 1f) return Localization.format("format.distance_m", Localization.number(Mathf.Max(50f, Mathf.Round(distance_km * 10f) * 100f), "0"));
            if (distance_km < 10f) return Localization.format("format.distance_km", Localization.number(distance_km, "0.0"));
            return Localization.format("format.distance_km", Localization.number(Mathf.Round(distance_km), "0"));
        }
    }
}
