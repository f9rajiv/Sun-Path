// Phase 4 gate. The sun maths against independent reference values (Python "astral" 3.x,
// with refraction), computed for this plan. The NOAA approximation used by the web
// prototype is off by up to ~0.4° near the equinoxes, hence the tolerances.
using NUnit.Framework;
using UnityEngine;

namespace SunPath.Tests
{
    public class SunMathTests
    {
        // text_helpers() and the season names read localized texts, so this fixture runs in
        // English whatever language is saved in PlayerPrefs (Phase 7b).
        string language_before;

        [SetUp]
        public void use_english()
        {
            language_before = Localization.active_language;
            Localization.set_language(Localization.english);
        }

        [TearDown]
        public void restore_language()
        {
            Localization.set_language(language_before);
        }

        struct Reference
        {
            public string name;
            public SunPosition.Place place;
            public int day;
            public float sunrise, sunset, noon, noon_elevation, elevation_1500, azimuth_1500;   // local minutes / degrees
        }

        static readonly Reference[] references =
        {
            new Reference { name = "Helsinki 21 June", place = new SunPosition.Place { latitude = 60.155472f, longitude = 24.955417f, standard_offset_hours = 2f, summer_rule = "eu" },
                day = 172, sunrise = 234.72f, sunset = 1369.23f, noon = 801.88f, noon_elevation = 53.295f, elevation_1500 = 49.521f, azimuth_1500 = 215.868f },
            new Reference { name = "Oulu 20 March", place = new SunPosition.Place { latitude = 65.0296f, longitude = 25.4045f, standard_offset_hours = 2f, summer_rule = "eu" },
                day = 79, sunrise = 379.88f, sunset = 1113.50f, noon = 745.95f, noon_elevation = 24.936f, elevation_1500 = 19.298f, azimuth_1500 = 221.308f },
            new Reference { name = "Chennai (Mylapore) 21 December", place = new SunPosition.Place { latitude = 13.03225f, longitude = 80.26711f, standard_offset_hours = 5.5f, summer_rule = "none" },
                day = 355, sunrise = 386.27f, sunset = 1067.52f, noon = 726.75f, noon_elevation = 53.543f, elevation_1500 = 34.167f, azimuth_1500 = 229.440f },
            new Reference { name = "Mexico City 21 June", place = new SunPosition.Place { latitude = 19.36f, longitude = -99.27f, standard_offset_hours = -6f, summer_rule = "none" },
                day = 172, sunrise = 360.15f, sunset = 1157.75f, noon = 758.78f, noon_elevation = 85.922f, elevation_1500 = 57.016f, azimuth_1500 = 283.473f },
        };

        static float flat_horizon(float azimuth) => SunTimes.sea_horizon_degrees;

        [Test]
        public void solar_noon_matches_reference()
        {
            foreach (Reference reference in references)
                Assert.AreEqual(reference.noon, SunTimes.solar_noon(reference.place, reference.day), 1.0f, reference.name);
        }

        [Test]
        public void noon_elevation_matches_reference()
        {
            foreach (Reference reference in references)
            {
                float noon = SunTimes.solar_noon(reference.place, reference.day);
                Assert.AreEqual(reference.noon_elevation, SunPosition.solar_position(reference.place, reference.day, noon).elevation_degrees, 0.5f, reference.name);
            }
        }

        [Test]
        public void afternoon_position_matches_reference()
        {
            foreach (Reference reference in references)
            {
                SunPosition.SunSky sun = SunPosition.solar_position(reference.place, reference.day, 900f);
                Assert.AreEqual(reference.elevation_1500, sun.elevation_degrees, 0.5f, reference.name + " elevation");
                Assert.AreEqual(reference.azimuth_1500, sun.azimuth_degrees, 0.5f, reference.name + " azimuth");
            }
        }

        [Test]
        public void sunrise_and_sunset_match_reference()
        {
            foreach (Reference reference in references)
            {
                Assert.IsTrue(SunTimes.find_rise(reference.place, flat_horizon, reference.day, out float rise), reference.name + " rise");
                Assert.IsTrue(SunTimes.find_set(reference.place, flat_horizon, reference.day, out float set), reference.name + " set");
                Assert.AreEqual(reference.sunrise, rise, 5f, reference.name + " sunrise");
                Assert.AreEqual(reference.sunset, set, 5f, reference.name + " sunset");
            }
        }

        [Test]
        public void mountains_delay_sunrise()
        {
            Reference reference = references[2];
            SunTimes.find_rise(reference.place, flat_horizon, reference.day, out float flat_rise);
            SunTimes.find_rise(reference.place, azimuth => 10f, reference.day, out float mountain_rise);
            Assert.Greater(mountain_rise, flat_rise + 30f);
        }

        [Test]
        public void midnight_sun_and_polar_night_have_no_crossing()
        {
            var oulu = references[1].place;
            Assert.IsFalse(SunTimes.find_rise(oulu, azimuth => -20f, 172, out _), "a horizon far below: no sunrise at midsummer");
            Assert.IsFalse(SunTimes.find_rise(oulu, azimuth => 60f, 172, out _), "a horizon far above: no sunrise either");
        }

        [Test]
        public void eu_summer_time_dates_2026()
        {
            var finland = references[0].place;
            Assert.AreEqual(2f, SunPosition.utc_offset_hours(finland, 87));   // Saturday 28 March
            Assert.AreEqual(3f, SunPosition.utc_offset_hours(finland, 88));   // Sunday 29 March
            Assert.AreEqual(3f, SunPosition.utc_offset_hours(finland, 297));  // Saturday 24 October
            Assert.AreEqual(2f, SunPosition.utc_offset_hours(finland, 298));  // Sunday 25 October
            Assert.AreEqual(5.5f, SunPosition.utc_offset_hours(references[2].place, 172));
        }

        [Test]
        public void directions_follow_the_axes()
        {
            Assert.That(Vector3.Distance(SunPosition.direction(0f, 0f), new Vector3(0, 0, 1)), Is.LessThan(1e-5f), "north = +z");
            Assert.That(Vector3.Distance(SunPosition.direction(90f, 0f), new Vector3(1, 0, 0)), Is.LessThan(1e-5f), "east = +x");
            Assert.That(Vector3.Distance(SunPosition.direction(0f, 90f), new Vector3(0, 1, 0)), Is.LessThan(1e-5f), "up = +y");
            SunPosition.to_azimuth_elevation(SunPosition.direction(237f, 21f), out float azimuth, out float elevation);
            Assert.AreEqual(237f, azimuth, 1e-3f);
            Assert.AreEqual(21f, elevation, 1e-3f);
            // Unity's yaw equals the azimuth: rotating +Z by 90° about +Y gives +X (east).
            Assert.That(Vector3.Distance(Quaternion.Euler(0f, 90f, 0f) * Vector3.forward, SunPosition.direction(90f, 0f)), Is.LessThan(1e-5f));
        }

        [Test]
        public void text_helpers()
        {
            Assert.AreEqual("06:37", SunTimes.clock(396.6f));
            Assert.AreEqual("00:00", SunTimes.clock(1439.8f));
            Assert.AreEqual("ESE", SunTimes.compass(111f));
            Assert.AreEqual("N", SunTimes.compass(355f));
            Assert.AreEqual("18 Nov", SunTimes.date_label(322));
            Assert.AreEqual("400 m away", SunTimes.distance_label(0.4f));
            Assert.AreEqual("5.6 km away", SunTimes.distance_label(5.6f));
            Assert.AreEqual("17 km away", SunTimes.distance_label(16.6f));
            Assert.AreEqual("18 h 52 min", SunTimes.duration(1132f));
        }

        [Test]
        public void seasons_cycle()
        {
            Assert.AreEqual(SunPosition.day_of_year(3, 20), SunTimes.next_season(1).day);
            Assert.AreEqual(SunPosition.day_of_year(6, 21), SunTimes.next_season(SunPosition.day_of_year(3, 20)).day);
            Assert.AreEqual(SunPosition.day_of_year(3, 20), SunTimes.next_season(360).day);
        }

        [Test]
        public void app_state_wraps_time_into_the_next_day()
        {
            var holder = new GameObject("state");
            try
            {
                var state = holder.AddComponent<AppState>();
                state.set_time(365, 1440f + 30f);
                Assert.AreEqual(1, state.day_of_year);
                Assert.AreEqual(30f, state.local_minutes, 1e-3f);
                state.set_time(1, -60f);
                Assert.AreEqual(365, state.day_of_year);
                Assert.AreEqual(1380f, state.local_minutes, 1e-3f);
            }
            finally
            {
                Object.DestroyImmediate(holder);
            }
        }
    }
}
