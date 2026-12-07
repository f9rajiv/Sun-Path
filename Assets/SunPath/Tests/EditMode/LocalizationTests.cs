// Phase 7b gate (part 1): the English / Finnish texts.
// The English texts must stay exactly the app's original texts; every text must exist in
// both languages with the same {0} placeholders; the Finnish formats (comma decimals,
// 21.6. dates, compass words) work; title and team names are exactly as the team wrote them.
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace SunPath.Tests
{
    public class LocalizationTests
    {
        string language_before;

        [SetUp]
        public void remember_language() { language_before = Localization.active_language; }

        [TearDown]
        public void restore_language() { Localization.set_language(language_before); }

        [Test]
        public void strings_file_is_in_resources()
        {
            Assert.NotNull(Resources.Load<TextAsset>("sunpath_strings"), "Assets/SunPath/Resources/sunpath_strings.json");
            Assert.IsTrue(Localization.has_text("app.title"));
        }

        [Test]
        public void every_text_exists_in_both_languages_with_the_same_placeholders()
        {
            foreach (string key in Localization.all_text_keys)
            {
                Assert.IsTrue(Localization.both_languages_complete(key), key + " is empty in one language");
                if (key == "format.date") continue;   // English and Finnish dates use different parts on purpose
                string english = Localization.text_in(key, Localization.english);
                string finnish = Localization.text_in(key, Localization.finnish);
                for (int number = 0; number < 6; number++)
                {
                    string placeholder = "{" + number + "}";
                    Assert.AreEqual(english.Contains(placeholder), finnish.Contains(placeholder), key + ": " + placeholder);
                }
            }
            foreach (string key in Localization.all_list_keys) Assert.IsTrue(Localization.both_languages_complete(key), key);
        }

        [Test]
        public void title_and_team_are_exact()
        {
            Assert.AreEqual("Sun around the Globe", Localization.text_in("app.title", Localization.english));
            Localization.set_language(Localization.english);
            CollectionAssert.AreEqual(new[] { "Rajiv Ranjan Sah", "Héctor Miranda García", "Kopperumdevi Pugazhendhi" }, Localization.list("team"));
        }

        [Test]
        public void english_reads_exactly_like_the_original_app()
        {
            Localization.set_language(Localization.english);
            Assert.AreEqual("Sunrise", Localization.text("menu.sunrise"));
            Assert.AreEqual("Settings ›", Localization.text("menu.settings"));
            Assert.AreEqual("Labels: on", Localization.text("menu.labels_on"));
            Assert.AreEqual("Sunrise 06:37, in the ENE (68°)", Localization.format("toast.sunrise", "06:37", Localization.compass_phrase(67.5f), "68"));
            Assert.AreEqual("Midday 13:22: the sun is 48.4° high in the S", Localization.format("toast.midday_up", "13:22", Localization.number(48.4f), Localization.compass_phrase(180f)));
            Assert.AreEqual("13:22: the sun is 48.4° high, in the S.", Localization.format("toast.carry", "13:22", Localization.number(48.4f), Localization.compass_phrase(180f)));
            Assert.AreEqual("21 Jun", Localization.date(172));
            Assert.AreEqual("18 h 52 min", Localization.duration(18 * 60 + 52));
            Assert.AreEqual("ENE", Localization.compass_short(67.5f));
            Assert.AreEqual("5.6 km away", Localization.format("format.distance_km", Localization.number(5.6f)));
        }

        [Test]
        public void finnish_uses_finnish_formats()
        {
            Localization.set_language(Localization.finnish);
            Assert.AreEqual("Auringonnousu", Localization.text("menu.sunrise"));
            Assert.AreEqual("48,4", Localization.number(48.4f));
            Assert.AreEqual("21.6.", Localization.date(172));
            Assert.AreEqual("21.12.", Localization.date(355));
            Assert.AreEqual("etelässä", Localization.compass_phrase(180f));
            Assert.AreEqual("KO", Localization.compass_short(50f));
            Assert.AreEqual("Pohjanlahti", Localization.landmark("Gulf of Bothnia"));
            Assert.AreEqual("Popocatépetl", Localization.landmark("Popocatépetl"), "names without a Finnish form stay as they are");
        }

        [Test]
        public void every_place_and_info_page_has_its_texts()
        {
            foreach (string key in PlaceCatalog.keys)
            {
                Assert.IsTrue(Localization.has_text("place.title." + key), "place.title." + key);
                Assert.IsTrue(Localization.has_text("place." + key + ".compare"), "place." + key + ".compare");
            }
            for (int page = InfoCard.first_info_page; page <= InfoCard.last_info_page; page++)
            {
                Assert.IsTrue(Localization.has_text("info." + page + ".title"), "info." + page + ".title");
                Assert.IsTrue(Localization.has_text("info." + page + ".body"), "info." + page + ".body");
            }
        }

        [Test]
        public void switching_language_tells_listeners()
        {
            Localization.set_language(Localization.english);
            int calls = 0;
            System.Action listener = () => calls++;
            Localization.language_changed += listener;
            try
            {
                Localization.toggle_language();
                Assert.IsTrue(Localization.is_finnish);
                Assert.AreEqual(1, calls);
            }
            finally
            {
                Localization.language_changed -= listener;
            }
        }
    }
}
