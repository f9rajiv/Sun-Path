// Every text the player sees, in English or Finnish (Phase 7b, class feedback of 7 Dec 2026).
// The texts live in Resources/sunpath_strings.json, English and Finnish side by side so they
// are easy to proofread. The English texts are the app's original texts: in English the app
// reads exactly as before. The chosen language is kept in PlayerPrefs; on the very first start
// it follows the phone's language (a Finnish phone starts in Finnish), otherwise English.
using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace SunPath
{
    public static class Localization
    {
        public const string english = "en";
        public const string finnish = "fi";
        const string language_key = "SunPath.Language";
        const string resource_name = "sunpath_strings";

        [Serializable] class Entry { public string key; public string en; public string fi; }
        [Serializable] class ListEntry { public string key; public string[] en; public string[] fi; }
        [Serializable] class StringsFile { public Entry[] entries; public ListEntry[] lists; }

        static Dictionary<string, Entry> entries;
        static Dictionary<string, ListEntry> lists;
        static string current_language;

        // Raised after set_language: menus, cards and labels rebuild their texts.
        public static event Action language_changed;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void clear_statics()
        {
            entries = null;
            lists = null;
            current_language = null;
            language_changed = null;
        }

        // Named active_language, not language: a property called "language" would reserve the
        // accessor name set_language, which is this class's own method (C# error CS0082).
        public static string active_language
        {
            get
            {
                ensure_loaded();
                return current_language;
            }
        }

        public static bool is_finnish => active_language == finnish;

        public static void set_language(string code)
        {
            ensure_loaded();
            string wanted = code == finnish ? finnish : english;
            if (wanted == current_language) return;
            current_language = wanted;
            PlayerPrefs.SetString(language_key, wanted);
            PlayerPrefs.Save();
            Debug.Log("SUNPATH_LANGUAGE " + wanted);
            language_changed?.Invoke();
        }

        public static void toggle_language()
        {
            set_language(is_finnish ? english : finnish);
        }

        // The text for a key in the current language. A missing key returns the key itself
        // (and a warning), so a gap is visible on screen and in LocalizationTests.
        public static string text(string key)
        {
            ensure_loaded();
            if (!entries.TryGetValue(key, out Entry entry))
            {
                Debug.LogWarning("SUNPATH_LANGUAGE missing text '" + key + "'");
                return key;
            }
            return is_finnish ? entry.fi : entry.en;
        }

        public static bool has_text(string key)
        {
            ensure_loaded();
            return entries.ContainsKey(key);
        }

        // text(key) with {0}, {1}… filled in. Pass numbers already formatted with number().
        public static string format(string key, params object[] values)
        {
            return string.Format(CultureInfo.InvariantCulture, text(key), values);
        }

        public static string[] list(string key)
        {
            ensure_loaded();
            if (!lists.TryGetValue(key, out ListEntry entry))
            {
                Debug.LogWarning("SUNPATH_LANGUAGE missing list '" + key + "'");
                return new string[0];
            }
            return is_finnish ? entry.fi : entry.en;
        }

        // "48.4" in English, "48,4" in Finnish.
        public static string number(float value, string pattern = "0.0")
        {
            string written = value.ToString(pattern, CultureInfo.InvariantCulture);
            return is_finnish ? written.Replace('.', ',') : written;
        }

        // English: the app's 16-point codes ("ENE"); Finnish: 8 points ("KO").
        public static string compass_short(float azimuth_degrees)
        {
            return pick_direction(list("compass_short"), azimuth_degrees);
        }

        // English: "in the ENE"; Finnish: "koillisessa".
        public static string compass_phrase(float azimuth_degrees)
        {
            return pick_direction(list("compass_phrase"), azimuth_degrees);
        }

        static string pick_direction(string[] names, float azimuth_degrees)
        {
            if (names.Length == 0) return "";
            float step = 360f / names.Length;
            int index = Mathf.RoundToInt(Mathf.Repeat(azimuth_degrees, 360f) / step) % names.Length;
            return names[index];
        }

        // "21 Jun" in English, "21.6." in Finnish.
        public static string date(int day_of_year)
        {
            DateTime date = new DateTime(SunPosition.calendar_year, 1, 1).AddDays(day_of_year - 1);
            string[] months = list("month_short");
            string month_name = months.Length == 12 ? months[date.Month - 1] : date.Month.ToString(CultureInfo.InvariantCulture);
            return format("format.date", date.Day, month_name, date.Month);
        }

        // "18 h 52 min" (both languages).
        public static string duration(float minutes)
        {
            int total = Mathf.RoundToInt(minutes);
            return format("format.duration", total / 60, total % 60);
        }

        // Landmark names keep their own name unless the strings file has a Finnish one.
        public static string landmark(string english_name)
        {
            string key = "landmark." + english_name;
            return has_text(key) ? text(key) : english_name;
        }

        // For LocalizationTests.
        public static IEnumerable<string> all_text_keys
        {
            get
            {
                ensure_loaded();
                return entries.Keys;
            }
        }

        public static IEnumerable<string> all_list_keys
        {
            get
            {
                ensure_loaded();
                return lists.Keys;
            }
        }

        public static bool both_languages_complete(string key)
        {
            ensure_loaded();
            if (entries.TryGetValue(key, out Entry entry)) return !string.IsNullOrWhiteSpace(entry.en) && !string.IsNullOrWhiteSpace(entry.fi);
            if (lists.TryGetValue(key, out ListEntry list_entry)) return list_entry.en != null && list_entry.fi != null && list_entry.en.Length > 0 && list_entry.fi.Length > 0;
            return false;
        }

        public static string text_in(string key, string code)
        {
            ensure_loaded();
            if (!entries.TryGetValue(key, out Entry entry)) return null;
            return code == finnish ? entry.fi : entry.en;
        }

        static void ensure_loaded()
        {
            if (entries != null) return;
            entries = new Dictionary<string, Entry>();
            lists = new Dictionary<string, ListEntry>();
            TextAsset file = Resources.Load<TextAsset>(resource_name);
            if (file == null)
            {
                Debug.LogError("SUNPATH_LANGUAGE Resources/" + resource_name + ".json is missing");
            }
            else
            {
                StringsFile parsed = JsonUtility.FromJson<StringsFile>(file.text);
                if (parsed.entries != null) foreach (Entry entry in parsed.entries) entries[entry.key] = entry;
                if (parsed.lists != null) foreach (ListEntry entry in parsed.lists) lists[entry.key] = entry;
            }
            string fallback = Application.systemLanguage == SystemLanguage.Finnish ? finnish : english;
            current_language = PlayerPrefs.GetString(language_key, fallback) == finnish ? finnish : english;
        }
    }
}
