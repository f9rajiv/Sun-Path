// The time presets of the menu: Sunrise, Midday, Sunset, Night, Season.
// Each one moves AppState's clock, tells the student what happened (toast) and, because
// in VR we must never turn the student's head for them, points an arrow at the sun.
// Sunrise/sunset are measured against the place's real skyline (mountains, buildings),
// like the web prototype.
using UnityEngine;

namespace SunPath
{
    public class TimeController : MonoBehaviour
    {
        public SkyController sky;
        public Toast toast;
        public TargetHint hint;

        System.Func<float, float> skyline => azimuth => sky.location.skyline_at(azimuth);

        bool ready(out AppState state)
        {
            state = AppState.get();
            return state != null && sky != null && sky.has_place;
        }

        public void sunrise()
        {
            if (!ready(out AppState state)) return;
            SunPosition.Place place = sky.location.place();
            int day = state.day_of_year;
            if (SunTimes.find_rise(place, skyline, day, out float minutes))
            {
                state.set_time(day, minutes + 1f);   // one minute after: the sun is just visible
                SunPosition.SunSky sun = SunPosition.solar_position(place, day, minutes);
                announce("Sunrise " + SunTimes.clock(minutes) + ", in the " + SunTimes.compass(sun.azimuth_degrees) + " (" + Mathf.RoundToInt(sun.azimuth_degrees) + "°)", sun);
            }
            else
            {
                announce_no_crossing(place, day);
                midday();
            }
        }

        public void midday()
        {
            if (!ready(out AppState state)) return;
            SunPosition.Place place = sky.location.place();
            int day = state.day_of_year;
            float noon = SunTimes.solar_noon(place, day);
            state.set_time(day, noon);
            SunPosition.SunSky sun = SunPosition.solar_position(place, day, noon);
            string where = sun.elevation_degrees >= 0f ? " high in the " : " below the horizon in the ";
            announce("Midday " + SunTimes.clock(noon) + ": the sun is " + sun.elevation_degrees.ToString("0.0") + "°" + where + SunTimes.compass(sun.azimuth_degrees), sun);
        }

        public void sunset()
        {
            if (!ready(out AppState state)) return;
            SunPosition.Place place = sky.location.place();
            int day = state.day_of_year;
            if (SunTimes.find_set(place, skyline, day, out float minutes))
            {
                state.set_time(day, minutes - 1f);
                SunPosition.SunSky sun = SunPosition.solar_position(place, day, minutes);
                announce("Sunset " + SunTimes.clock(minutes) + ", in the " + SunTimes.compass(sun.azimuth_degrees) + " (" + Mathf.RoundToInt(sun.azimuth_degrees) + "°)", sun);
            }
            else
            {
                announce_no_crossing(place, day);
                midday();
            }
        }

        public void night()
        {
            if (!ready(out AppState state)) return;
            SunPosition.Place place = sky.location.place();
            int day = state.day_of_year;
            float midnight = SunTimes.solar_noon(place, day) + 720f;
            SunPosition.SunSky sun = SunPosition.solar_position(place, day, midnight);
            state.set_time(day, midnight);
            string message;
            if (sun.elevation_degrees > 0f) message = "Midnight sun: at solar midnight the sun is still " + sun.elevation_degrees.ToString("0.0") + "° up.";
            else if (sun.elevation_degrees > -6f) message = "Solar midnight: the sun is only " + (-sun.elevation_degrees).ToString("0.0") + "° below the horizon, so the sky stays light.";
            else message = "Solar midnight: the sun is " + Mathf.RoundToInt(-sun.elevation_degrees) + "° below the horizon.";
            if (toast != null) toast.show(message);
            if (hint != null) hint.clear();
        }

        public void next_season()
        {
            if (!ready(out AppState state)) return;
            SunTimes.Season season = SunTimes.next_season(state.day_of_year);
            state.set_time(season.day, state.local_minutes);
            float daylight = SunTimes.daylight_minutes(sky.location.place(), skyline, season.day);
            if (toast != null) toast.show(season.name + ": daylight " + SunTimes.duration(daylight) + ".");
        }

        void announce(string message, SunPosition.SunSky sun)
        {
            if (toast != null) toast.show(message);
            if (hint != null) hint.point_to(sun.azimuth_degrees, sun.elevation_degrees);
        }

        void announce_no_crossing(SunPosition.Place place, int day)
        {
            float noon = SunTimes.solar_noon(place, day);
            bool up_at_noon = SunTimes.clearance(place, skyline, day, noon) >= 0f;
            string message = up_at_noon ? "The sun does not set today: midnight sun." : "The sun stays below the horizon all day today.";
            if (toast != null) toast.show(message);
        }
    }
}
