// Floating names for the landmarks of the current place ("Kapaleeshwarar Temple, 400 m away"),
// drawn 600 m away in the landmark's direction, always the same size on screen.
// Built again for every place by PlaceLoader; hidden when the "Labels" toggle is off.
using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace SunPath
{
    public class LandmarkLabels : MonoBehaviour
    {
        public float distance_m = 600f;
        public float label_height_degrees = 2.2f;   // two lines of text
        public float lift_degrees = 1.0f;           // label sits just above the feature

        readonly List<GameObject> labels = new List<GameObject>();
        bool shown = true;
        LocationFile built_from;

        void OnEnable() { Localization.language_changed += rebuild_for_language; }
        void OnDisable() { Localization.language_changed -= rebuild_for_language; }

        void rebuild_for_language()
        {
            if (built_from != null) build(built_from);
        }

        public void build(LocationFile location)
        {
            built_from = location;
            clear();
            if (location == null || location.landmarks == null) return;
            foreach (Landmark landmark in location.landmarks) labels.Add(create(landmark));
            AppState state = AppState.get();
            set_shown((state == null || state.show_labels) && !AppState.card_is_open);
        }

        public void clear()
        {
            foreach (GameObject label in labels)
            {
                if (label == null) continue;
                if (Application.isPlaying) Destroy(label);
                else DestroyImmediate(label);
            }
            labels.Clear();
        }

        void Update()
        {
            AppState state = AppState.get();
            if (state == null) return;
            bool wanted = state.show_labels && !AppState.card_is_open;
            if (wanted != shown) set_shown(wanted);
        }

        void set_shown(bool value)
        {
            shown = value;
            foreach (GameObject label in labels) if (label != null) label.SetActive(value);
        }

        GameObject create(Landmark landmark)
        {
            Vector3 direction = SunPosition.direction(landmark.azimuth, landmark.elevation + lift_degrees);
            TextMeshPro text = WorldText.create(transform, "Label " + landmark.name, new Vector2(40f, 10f), 10f, TextAlignmentOptions.Bottom, wrap: false);
            text.enableAutoSizing = false;
            text.fontSize = 10f;
            text.fontStyle = FontStyles.Bold;
            text.text = Localization.landmark(landmark.name) + "\n<size=65%>" + SunTimes.distance_label(landmark.distance_km) + "</size>";
            text.ForceMeshUpdate();
            float height_at_unit_scale = Mathf.Max(text.textBounds.size.y, 0.001f);
            float wanted_height = distance_m * Mathf.Tan(label_height_degrees * Mathf.Deg2Rad);
            Transform holder = text.transform;
            holder.position = direction * distance_m;
            holder.rotation = Quaternion.LookRotation(direction, Vector3.up);   // +Z away from the viewer: text reads correctly
            holder.localScale = Vector3.one * (wanted_height / height_at_unit_scale);
            return text.gameObject;
        }
    }
}
