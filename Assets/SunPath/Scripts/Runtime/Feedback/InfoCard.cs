// The floating information card (Phase 7b, class feedback of 7 Dec 2026).
//   Page 0 (start)  "Sun around the Globe", the Frugal VR @ Oulu logo, the team, and the
//                   English / Suomi buttons. Opens by itself when the app starts (not when
//                   coming back from the calibration rulers).
//   Pages 1–5       Short, child-friendly explanations: the Sun's path, latitude, why days get
//                   longer and shorter, Oulu and Chennai, and a latitude ladder of the 5 places.
//   Place card      On arriving at a place: its latitude, the noon height and daylight on
//                   21 June and 21 December (computed with the app's own sun maths and the
//                   place's real skyline), and one comparison line.
// The card floats 1.7 m away, slightly below eye level, and stays put while you read; if you
// turn far away it drifts back in front of you. Its buttons are GazeButtons (dwell 1.2 s or the
// Cardboard button), exactly like the menu. Menu: Info → page 1, Settings › Credits → page 0.
using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace SunPath
{
    public class InfoCard : MonoBehaviour
    {
        public Transform head;
        public SkyController sky;
        public Material panel_material;          // M_UiPanel (SunPath/UnlitColor)
        public Material logo_material;           // M_Logo (SunPath/UnlitTexture with the Frugal VR @ Oulu logo)
        public float distance_m = 1.7f;
        public float below_eye_degrees = 4f;
        public float follow_after_degrees = 35f; // turn further than this and the card comes back in front
        public Vector2 card_size_m = new Vector2(1.3f, 0.86f);
        public float place_card_seconds = 20f;

        public const int welcome_page = 0;
        public const int first_info_page = 1;
        public const int last_info_page = 5;

        // Latitudes of the five places (from their location.json), for the latitude ladder.
        static readonly (string key, float latitude)[] ladder_places =
        {
            ("oulu", 65.0f), ("helsinki", 60.2f), ("everest", 28.0f), ("mexico_city", 19.4f), ("chennai", 13.0f),
        };
        static readonly (string key, float latitude)[] ladder_lines =
        {
            ("ladder.equator", 0f), ("ladder.tropic", 23.4f), ("ladder.arctic", 66.6f),
        };

        static readonly Color card_color = new Color(0.05f, 0.07f, 0.11f, 0.96f);
        static readonly Color card_border = new Color(1.0f, 0.80f, 0.45f, 0.55f);
        static readonly Color line_color = new Color(0.78f, 0.84f, 1.0f, 0.45f);
        static readonly Color dot_color = new Color(0.95f, 0.96f, 1.0f, 1f);
        static readonly Color here_color = new Color(1.0f, 0.70f, 0.25f, 1f);
        static readonly Color title_color = new Color(1.0f, 0.82f, 0.45f, 1f);

        public bool is_open { get; private set; }
        public bool is_place_mode { get; private set; }
        public int page { get; private set; }
        public string shown_place { get; private set; } = "";
        public string title_shown => title_text != null ? title_text.text : "";
        public string body_shown => body_text != null ? body_text.text : "";
        public string credits_shown => credits_text != null ? credits_text.text : "";
        public event System.Action closed;

        Transform content;
        Transform logo;
        Transform ladder;
        TextMeshPro title_text, tagline_text, body_text, credits_text, page_text, hint_text;
        GazeButton english_button, finnish_button, start_button, back_button, next_button, close_button;
        readonly List<(MeshRenderer renderer, Color color)> ladder_dots = new List<(MeshRenderer, Color)>();
        readonly List<(TextMeshPro text, string key)> ladder_labels = new List<(TextMeshPro, string)>();
        readonly List<(TextMeshPro text, string place)> ladder_place_labels = new List<(TextMeshPro, string)>();
        Material card_material;
        string pending_place;
        float place_card_close_time;
        float card_yaw;

        void Awake()
        {
            build();
            content.gameObject.SetActive(false);
        }

        void OnDestroy()
        {
            if (card_material == null) return;
            if (Application.isPlaying) Destroy(card_material);
            else DestroyImmediate(card_material);
        }

        void OnEnable() { Localization.language_changed += refresh_texts; }
        void OnDisable()
        {
            Localization.language_changed -= refresh_texts;
            if (is_open) AppState.card_is_open = false;   // never leave the world hidden
        }

        void Start()
        {
            if (!AppState.returned_from_calibration) open_page(welcome_page);
        }

        // ------------------------------------------------------------------ public API

        public void open_page(int number)
        {
            is_place_mode = false;
            page = Mathf.Clamp(number, welcome_page, last_info_page);
            show();
        }

        // Called by PlaceLoader when a place has loaded. If the start card or an info page is
        // open, the place card waits until it is closed.
        public void request_place_card(string key)
        {
            if (is_open && !is_place_mode)
            {
                pending_place = key;
                return;
            }
            show_place(key);
        }

        public void show_place(string key)
        {
            if (sky == null || !sky.has_place) return;
            is_place_mode = true;
            shown_place = key;
            place_card_close_time = Time.unscaledTime + place_card_seconds;
            show();
        }

        public void close()
        {
            if (!is_open) return;
            is_open = false;
            AppState.card_is_open = false;
            content.gameObject.SetActive(false);
            closed?.Invoke();
            if (!is_place_mode && !string.IsNullOrEmpty(pending_place))
            {
                string key = pending_place;
                pending_place = null;
                show_place(key);
            }
        }

        // ------------------------------------------------------------------ building

        void build()
        {
            content = new GameObject("Card").transform;
            content.SetParent(transform, false);

            var panel = new GameObject("Background");
            panel.transform.SetParent(content, false);
            panel.transform.localPosition = new Vector3(0f, 0f, 0.006f);
            panel.AddComponent<MeshFilter>().sharedMesh = MeshShapes.quad(card_size_m, "Info card");
            var background = panel.AddComponent<MeshRenderer>();
            background.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            // Its own material, not a MaterialPropertyBlock on the shared one: with the SRP
            // Batcher on, a block's values are not guaranteed to reach a shader that keeps its
            // properties outside a UnityPerMaterial buffer, and this big quad came out flat cyan.
            // The small quads (buttons, ladder) keep their blocks: they batch and draw correctly.
            card_material = new Material(panel_material) { name = "M_InfoCard (runtime)" };
            card_material.SetColor("_Color", card_color);
            card_material.SetColor("_border_color", card_border);
            card_material.SetVector("_size", new Vector4(card_size_m.x, card_size_m.y, 0f, 0f));
            card_material.SetFloat("_corner_radius", 0.04f);
            card_material.SetFloat("_ZTest", (float)UnityEngine.Rendering.CompareFunction.Always);
            background.sharedMaterial = card_material;

            float half_height = card_size_m.y * 0.5f;
            title_text = add_text("Title", new Vector2(1.2f, 0.12f), new Vector3(0f, half_height - 0.1f, 0f), 0.4f, 0.2f, TextAlignmentOptions.Center);
            title_text.color = title_color;
            title_text.fontStyle = FontStyles.Bold;
            tagline_text = add_text("Tagline", new Vector2(1.15f, 0.09f), new Vector3(0f, half_height - 0.21f, 0f), 0.22f, 0.12f, TextAlignmentOptions.Center);
            body_text = add_text("Body", new Vector2(1.18f, 0.46f), new Vector3(0f, -0.01f, 0f), 0.24f, 0.12f, TextAlignmentOptions.TopLeft);
            credits_text = add_text("Credits", new Vector2(1.15f, 0.2f), new Vector3(0f, -0.17f, 0f), 0.2f, 0.12f, TextAlignmentOptions.Center);
            hint_text = add_text("Hint", new Vector2(1.15f, 0.06f), new Vector3(0f, -half_height + 0.17f, 0f), 0.14f, 0.1f, TextAlignmentOptions.Center);
            hint_text.color = new Color(0.75f, 0.8f, 0.9f, 1f);

            if (logo_material != null)
            {
                Texture logo_texture = logo_material.mainTexture;
                float height = 0.17f;
                float aspect = logo_texture != null && logo_texture.height > 0 ? (float)logo_texture.width / logo_texture.height : 1f;
                Vector2 size = new Vector2(Mathf.Min(height * aspect, 1.0f), Mathf.Min(height, 1.0f / Mathf.Max(aspect, 0.01f)));
                var logo_object = new GameObject("Frugal VR @ Oulu logo");
                logo_object.transform.SetParent(content, false);
                logo_object.transform.localPosition = new Vector3(0f, 0.04f, -0.002f);
                logo_object.AddComponent<MeshFilter>().sharedMesh = MeshShapes.quad(size, "Logo");
                var logo_renderer = logo_object.AddComponent<MeshRenderer>();
                logo_renderer.sharedMaterial = logo_material;   // drawn as it is: no tint, no crop
                logo_renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                logo = logo_object.transform;
            }

            build_ladder();

            float button_y = -half_height + 0.08f;
            Vector2 button_size = new Vector2(0.27f, 0.075f);
            english_button = add_button("English", button_size, new Vector3(-0.45f, button_y, 0f), () => Localization.set_language(Localization.english), () => !Localization.is_finnish);
            finnish_button = add_button("Suomi", button_size, new Vector3(-0.15f, button_y, 0f), () => Localization.set_language(Localization.finnish), () => Localization.is_finnish);
            start_button = add_button("Start", button_size, new Vector3(0.15f, button_y, 0f), () => open_page(first_info_page));
            back_button = add_button("Back", button_size, new Vector3(-0.45f, button_y, 0f), () => open_page(page - 1));
            next_button = add_button("Next", button_size, new Vector3(0.15f, button_y, 0f), () => open_page(page + 1));
            close_button = add_button("Close", button_size, new Vector3(0.45f, button_y, 0f), close);
            page_text = add_text("Page", new Vector2(0.2f, 0.06f), new Vector3(-0.15f, button_y, 0f), 0.16f, 0.1f, TextAlignmentOptions.Center);
        }

        void build_ladder()
        {
            ladder = new GameObject("Latitude ladder").transform;
            ladder.SetParent(content, false);
            const float bottom = -0.26f;
            const float top = 0.1f;
            System.Func<float, float> height_of = latitude => bottom + latitude / 70f * (top - bottom);

            add_ladder_quad("Bar", new Vector2(0.008f, top - bottom), new Vector3(0f, (top + bottom) * 0.5f, 0f), line_color);
            foreach ((string key, float latitude) in ladder_lines)
            {
                add_ladder_quad("Line " + key, new Vector2(0.24f, 0.004f), new Vector3(0f, height_of(latitude), 0f), line_color);
                TextMeshPro label = add_text("Label " + key, new Vector2(0.46f, 0.04f), new Vector3(-0.36f, height_of(latitude), 0f), 0.13f, 0.08f, TextAlignmentOptions.Right, ladder);
                label.color = new Color(0.75f, 0.8f, 0.9f, 1f);
                ladder_labels.Add((label, key));
            }
            float last_label_y = float.MaxValue;
            foreach ((string key, float latitude) in ladder_places)
            {
                float y = height_of(latitude);
                MeshRenderer dot = add_ladder_quad("Dot " + key, new Vector2(0.03f, 0.03f), new Vector3(0f, y, -0.001f), dot_color, 0.015f);
                ladder_dots.Add((dot, dot_color));
                float label_y = Mathf.Min(y, last_label_y - 0.034f);   // keep Oulu and Helsinki apart
                last_label_y = label_y;
                TextMeshPro label = add_text("Place " + key, new Vector2(0.44f, 0.04f), new Vector3(0.26f, label_y, 0f), 0.15f, 0.08f, TextAlignmentOptions.Left, ladder);
                ladder_place_labels.Add((label, key));
            }
        }

        MeshRenderer add_ladder_quad(string name, Vector2 size, Vector3 position, Color color, float corner_radius = 0.001f)
        {
            var holder = new GameObject(name);
            holder.transform.SetParent(ladder, false);
            holder.transform.localPosition = position;
            holder.AddComponent<MeshFilter>().sharedMesh = MeshShapes.quad(size, name);
            var renderer = holder.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = panel_material;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var block = new MaterialPropertyBlock();
            block.SetColor("_Color", color);
            block.SetColor("_border_color", color);
            block.SetVector("_size", new Vector4(size.x, size.y, 0f, 0f));
            block.SetFloat("_corner_radius", corner_radius);
            renderer.SetPropertyBlock(block);
            return renderer;
        }

        TextMeshPro add_text(string name, Vector2 box, Vector3 position, float max_size, float min_size, TextAlignmentOptions alignment, Transform parent = null)
        {
            TextMeshPro text = WorldText.create(parent != null ? parent : content, name, box, max_size, alignment);
            text.fontSizeMin = min_size;
            text.transform.localPosition = position + new Vector3(0f, 0f, -0.003f);
            return text;
        }

        GazeButton add_button(string name, Vector2 size, Vector3 position, System.Action action, System.Func<bool> selected = null)
        {
            var holder = new GameObject("Card button " + name);
            holder.transform.SetParent(content, false);
            holder.transform.localPosition = position + new Vector3(0f, 0f, -0.004f);
            GazeButton button = holder.AddComponent<GazeButton>();
            button.build(name, size, panel_material, action, selected);
            return button;
        }

        // ------------------------------------------------------------------ showing

        void show()
        {
            bool was_open = is_open;
            is_open = true;
            AppState.card_is_open = true;
            content.gameObject.SetActive(true);
            refresh_texts();
            if (!was_open && head != null)
            {
                SunPosition.to_azimuth_elevation(head.forward, out card_yaw, out _);
                place_card(1f);
            }
            Debug.Log("SUNPATH_CARD " + (is_place_mode ? "place " + shown_place : "page " + page));
        }

        void refresh_texts()
        {
            if (content == null || !is_open) return;
            bool welcome = !is_place_mode && page == welcome_page;
            bool info = !is_place_mode && page >= first_info_page;
            bool ladder_page = info && page == last_info_page;

            tagline_text.gameObject.SetActive(welcome);
            credits_text.gameObject.SetActive(welcome);
            if (logo != null) logo.gameObject.SetActive(welcome);
            body_text.gameObject.SetActive(!welcome);
            ladder.gameObject.SetActive(ladder_page);
            hint_text.gameObject.SetActive(welcome || ladder_page);
            english_button.gameObject.SetActive(welcome);
            finnish_button.gameObject.SetActive(welcome);
            start_button.gameObject.SetActive(welcome);
            back_button.gameObject.SetActive(info);
            next_button.gameObject.SetActive(info && page < last_info_page);
            page_text.gameObject.SetActive(info);

            english_button.set_label(Localization.text("lang.english"));
            finnish_button.set_label(Localization.text("lang.finnish"));
            start_button.set_label(Localization.text("card.start"));
            back_button.set_label(Localization.text("card.previous"));
            next_button.set_label(Localization.text("card.next"));
            close_button.set_label(Localization.text("card.close"));
            hint_text.text = Localization.text("card.hint");

            if (welcome)
            {
                title_text.text = Localization.text("app.title");
                tagline_text.text = Localization.text("app.tagline");
                credits_text.text = "<size=75%>" + Localization.text("app.developed_by") + "</size>\n" + string.Join("   ·   ", Localization.list("team"));
                title_text.transform.localPosition = new Vector3(0f, card_size_m.y * 0.5f - 0.1f, -0.003f);
            }
            else if (info)
            {
                title_text.text = Localization.text("info." + page + ".title");
                body_text.text = Localization.text("info." + page + ".body");
                page_text.text = Localization.format("card.page", page, last_info_page);
                body_text.rectTransform.sizeDelta = ladder_page ? new Vector2(1.18f, 0.1f) : new Vector2(1.18f, 0.46f);
                body_text.transform.localPosition = ladder_page ? new Vector3(0f, 0.22f, -0.003f) : new Vector3(0f, -0.01f, -0.003f);
                if (ladder_page) refresh_ladder();
            }
            else
            {
                title_text.text = place_header();
                body_text.text = place_body();
                body_text.rectTransform.sizeDelta = new Vector2(1.18f, 0.46f);
                body_text.transform.localPosition = new Vector3(0f, -0.01f, -0.003f);
            }
        }

        void refresh_ladder()
        {
            AppState state = AppState.get();
            string here = state != null ? state.place_key : "";
            foreach ((TextMeshPro text, string key) in ladder_labels) text.text = Localization.text(key);
            for (int index = 0; index < ladder_places.Length; index++)
            {
                (string key, float latitude) = ladder_places[index];
                ladder_place_labels[index].text.text = PlaceCatalog.title(key) + "  " + Localization.number(latitude, "0") + "°";
                ladder_place_labels[index].text.color = key == here ? here_color : Color.white;
                MeshRenderer dot = ladder_dots[index].renderer;
                var block = new MaterialPropertyBlock();
                dot.GetPropertyBlock(block);
                Color color = key == here ? here_color : dot_color;
                block.SetColor("_Color", color);
                block.SetColor("_border_color", color);
                dot.SetPropertyBlock(block);
            }
        }

        string place_header()
        {
            float latitude = sky.location.viewpoint.latitude;
            return Localization.format("place.header", PlaceCatalog.title(shown_place).ToUpperInvariant(), Localization.number(Mathf.Abs(latitude), "0.0"));
        }

        string place_body()
        {
            LocationFile data = sky.location;
            SunPosition.Place place = data.place();
            System.Func<float, float> skyline = azimuth => data.skyline_at(azimuth);
            string june = day_line(place, skyline, SunPosition.day_of_year(6, 21), "place.june", "place.june_no_set", "place.december_no_rise");
            string december = day_line(place, skyline, SunPosition.day_of_year(12, 21), "place.december", "place.june_no_set", "place.december_no_rise");
            string body = june + "\n" + december + "\n\n" + Localization.text("place." + shown_place + ".compare");
            string collage_key = "place." + shown_place + ".collage";
            if (Localization.has_text(collage_key)) body += "\n\n<size=85%>" + Localization.text(collage_key) + "</size>";
            return body;
        }

        static string day_line(SunPosition.Place place, System.Func<float, float> skyline, int day, string normal_key, string no_set_key, string no_rise_key)
        {
            float daylight = SunTimes.daylight_minutes(place, skyline, day);
            if (daylight >= 1439f) return Localization.text(no_set_key);
            if (daylight <= 1f) return Localization.text(no_rise_key);
            float noon = SunTimes.solar_noon(place, day);
            float height = SunPosition.solar_position(place, day, noon).elevation_degrees;
            return Localization.format(normal_key, Localization.number(height, "0.0"), Localization.duration(daylight));
        }

        // ------------------------------------------------------------------ every frame

        void LateUpdate()
        {
            if (!is_open || head == null) return;
            if (is_place_mode && Time.unscaledTime > place_card_close_time)
            {
                close();
                return;
            }
            SunPosition.to_azimuth_elevation(head.forward, out float gaze_yaw, out _);
            if (Mathf.Abs(Mathf.DeltaAngle(card_yaw, gaze_yaw)) > follow_after_degrees)
            {
                card_yaw = Mathf.Repeat(Mathf.LerpAngle(card_yaw, gaze_yaw, 1f - Mathf.Exp(-3f * Time.unscaledDeltaTime)), 360f);
            }
            place_card(1f);
        }

        void place_card(float follow)
        {
            Vector3 target = head.position + SunPosition.direction(card_yaw, -below_eye_degrees) * distance_m;
            transform.position = Vector3.Lerp(transform.position, target, follow);
            transform.rotation = Quaternion.LookRotation(transform.position - head.position, Vector3.up);
        }
    }
}
