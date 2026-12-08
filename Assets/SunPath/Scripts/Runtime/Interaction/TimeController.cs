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
                announce(Localization.format("toast.sunrise", SunTimes.clock(minutes), Localization.compass_phrase(sun.azimuth_degrees), Mathf.RoundToInt(sun.azimuth_degrees)), sun);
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
            // Below the horizon the number is given as a positive height below it ("2.3° below"),
            // never as "-2.3° below".
            string key = sun.elevation_degrees >= 0f ? "toast.midday_up" : "toast.midday_down";
            string height = Localization.number(Mathf.Abs(sun.elevation_degrees));
            announce(Localization.format(key, SunTimes.clock(noon), height, Localization.compass_phrase(sun.azimuth_degrees)), sun);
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
                announce(Localization.format("toast.sunset", SunTimes.clock(minutes), Localization.compass_phrase(sun.azimuth_degrees), Mathf.RoundToInt(sun.azimuth_degrees)), sun);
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
            if (sun.elevation_degrees > 0f) message = Localization.format("toast.night_midnight_sun", Localization.number(sun.elevation_degrees));
            else if (sun.elevation_degrees > -6f) message = Localization.format("toast.night_twilight", Localization.number(-sun.elevation_degrees));
            else message = Localization.format("toast.night_dark", Localization.number(-sun.elevation_degrees, "0"));
            if (toast != null) toast.show(message);
            if (hint != null) hint.clear();
        }

        public void next_season()
        {
            if (!ready(out AppState state)) return;
            SunTimes.Season season = SunTimes.next_season(state.day_of_year);
            state.set_time(season.day, state.local_minutes);
            float daylight = SunTimes.daylight_minutes(sky.location.place(), skyline, season.day);
            if (toast != null) toast.show(Localization.format("toast.season", season.name, SunTimes.duration(daylight)));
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
            string message = Localization.text(up_at_noon ? "toast.no_set" : "toast.no_rise");
            if (toast != null) toast.show(message);
        }
    }
}
