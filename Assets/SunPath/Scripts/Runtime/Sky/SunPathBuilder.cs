// Builds the sun-path meshes: today's arc with a dot and a number for every full hour,
// plus faint arcs for 21 June, the equinox and 21 December, each labelled.
// Two meshes, two draw calls; rebuilt only when the date, the place or the clock change
// (summer time). Parts hidden behind the skyline are faint and dashed.
// Port of build_sun_paths() in the web prototype.
// Hierarchy (made by ProjectBuilder): SunPaths (this) > Ribbon (MeshFilter+MeshRenderer), Marks (same),
// both with material M_SunPath (shader SunPath/SunPathUnlit, texture hour_atlas.png).
using System.Collections.Generic;
using UnityEngine;

namespace SunPath
{
    public class SunPathBuilder : MonoBehaviour
    {
        public SkyController sky;
        public MeshFilter ribbon_filter;
        public MeshFilter marks_filter;
        public float radius_m = 880f;          // inside the sky sphere (1000 m), outside the labels (600 m)

        static readonly Color today_tint = new Color(1.0f, 0.82f, 0.48f);
        static readonly Color june_tint = new Color(1.0f, 0.60f, 0.38f);
        static readonly Color equinox_tint = new Color(0.90f, 0.90f, 0.90f);
        static readonly Color december_tint = new Color(0.55f, 0.77f, 1.0f);

        // Atlas layout (1024 x 512, pixel rows counted from the top): hours in 128 x 96 cells,
        // 8 per row; the hour dot and the three arc names on the row at y = 300;
        // an opaque white corner at x 1000..1023, y 488..511 (used by the ribbons).
        static readonly Rect dot_cell = new Rect(12, 312, 72, 72);
        static readonly Dictionary<string, Rect> name_cells = new Dictionary<string, Rect>
        {
            { "june", new Rect(110, 300, 290, 96) }, { "equinox", new Rect(410, 300, 290, 96) }, { "december", new Rect(710, 300, 290, 96) },
        };

        string built_key = "";
        bool shown = true;

        class Buffers
        {
            public readonly List<Vector3> positions = new List<Vector3>();
            public readonly List<Color> colors = new List<Color>();
            public readonly List<Vector2> uvs = new List<Vector2>();
            public readonly List<Vector2> path = new List<Vector2>();   // x = degrees along the arc, y = 1 when hidden (dashed)
            public readonly List<int> triangles = new List<int>();
        }

        struct Sample { public float azimuth, elevation; public Vector3 direction; }

        Sample sun_sample(int day, float minutes)
        {
            if (minutes >= 1440) { minutes -= 1440; day = day == 365 ? 1 : day + 1; }
            if (minutes < 0) { minutes += 1440; day = day == 1 ? 365 : day - 1; }
            SunPosition.SunSky sun = SunPosition.solar_position(sky.location.place(), day, minutes);
            return new Sample { azimuth = sun.azimuth_degrees, elevation = sun.elevation_degrees, direction = SunPosition.direction(sun.azimuth_degrees, sun.elevation_degrees) };
        }

        void Update()
        {
            AppState state = AppState.get();
            if (sky == null || !sky.has_place || state == null) return;
            bool wanted_visible = state.show_sun_path && !AppState.card_is_open;
            if (wanted_visible != shown) set_shown(wanted_visible);
            SunPosition.Place place = sky.location.place();
            string key = sky.location.location.key + "|" + state.day_of_year + "|" + SunPosition.utc_offset_hours(place, state.day_of_year);
            if (key == built_key) return;
            rebuild_now();
        }

        void set_shown(bool value)
        {
            shown = value;
            if (ribbon_filter != null) ribbon_filter.GetComponent<MeshRenderer>().enabled = value;
            if (marks_filter != null) marks_filter.GetComponent<MeshRenderer>().enabled = value;
        }

        void add_ribbon(Buffers buffers, List<Sample> samples, float width_degrees, Color tint, float alpha_visible, float alpha_hidden)
        {
            float half_width = radius_m * Mathf.Tan(width_degrees * 0.5f * Mathf.Deg2Rad);
            int first_vertex = buffers.positions.Count;
            float along = 0;
            for (int index = 0; index < samples.Count; index++)
            {
                Vector3 previous = samples[Mathf.Max(index - 1, 0)].direction;
                Vector3 next = samples[Mathf.Min(index + 1, samples.Count - 1)].direction;
                Vector3 side = Vector3.Cross(next - previous, samples[index].direction).normalized * half_width;
                Vector3 centre = samples[index].direction * radius_m;
                if (index > 0) along += Vector3.Angle(samples[index - 1].direction, samples[index].direction);
                bool is_hidden = samples[index].elevation < sky.location.skyline_at(samples[index].azimuth) - 0.1f;
                foreach (float sign in new[] { 1f, -1f })
                {
                    buffers.positions.Add(centre + side * sign);
                    buffers.colors.Add(new Color(tint.r, tint.g, tint.b, is_hidden ? alpha_hidden : alpha_visible));
                    buffers.uvs.Add(new Vector2(0.995f, 0.005f));   // the opaque white corner of the atlas
                    buffers.path.Add(new Vector2(along, is_hidden ? 1 : 0));
                }
            }
            for (int index = 0; index < samples.Count - 1; index++)
            {
                int vertex = first_vertex + index * 2;
                buffers.triangles.AddRange(new[] { vertex, vertex + 1, vertex + 2, vertex + 1, vertex + 3, vertex + 2 });
            }
        }

        // A quad on the sphere around the viewer, facing the centre, showing one atlas cell.
        void add_sky_quad(Buffers buffers, float azimuth, float elevation, float width_degrees, float height_degrees, Rect cell, Color tint, float alpha)
        {
            int first_vertex = buffers.positions.Count;
            float cosine = Mathf.Max(Mathf.Cos(elevation * Mathf.Deg2Rad), 0.08f);
            Vector2[] corners = { new Vector2(-0.5f, -0.5f), new Vector2(0.5f, -0.5f), new Vector2(0.5f, 0.5f), new Vector2(-0.5f, 0.5f) };
            Vector2[] cell_uvs =
            {
                new Vector2(cell.xMin / 1024f, 1 - cell.yMax / 512f), new Vector2(cell.xMax / 1024f, 1 - cell.yMax / 512f),
                new Vector2(cell.xMax / 1024f, 1 - cell.yMin / 512f), new Vector2(cell.xMin / 1024f, 1 - cell.yMin / 512f),
            };
            for (int corner = 0; corner < 4; corner++)
            {
                buffers.positions.Add(SunPosition.direction(azimuth + corners[corner].x * width_degrees / cosine, elevation + corners[corner].y * height_degrees) * (radius_m - 20f));
                buffers.colors.Add(new Color(tint.r, tint.g, tint.b, alpha));
                buffers.uvs.Add(cell_uvs[corner]);
                buffers.path.Add(Vector2.zero);
            }
            buffers.triangles.AddRange(new[] { first_vertex, first_vertex + 1, first_vertex + 2, first_vertex, first_vertex + 2, first_vertex + 3 });
        }

        public void rebuild_now()
        {
            AppState state = AppState.get();
            if (sky == null || !sky.has_place || state == null) return;
            SunPosition.Place place = sky.location.place();
            int today = state.day_of_year;
            built_key = sky.location.location.key + "|" + today + "|" + SunPosition.utc_offset_hours(place, today);

            var ribbon = new Buffers();
            var marks = new Buffers();
            Sample today_noon = sun_sample(today, SunPosition.solar_noon_minutes(place, today));
            var references = new (string key, int day, Color tint)[]
            {
                ("june", SunPosition.day_of_year(6, 21), june_tint), ("equinox", SunPosition.day_of_year(3, 20), equinox_tint), ("december", SunPosition.day_of_year(12, 21), december_tint),
            };
            foreach (var reference in references)
            {
                var samples = new List<Sample>();
                for (int minutes = 0; minutes <= 1440; minutes += 8) samples.Add(sun_sample(reference.day, minutes));
                add_ribbon(ribbon, samples, 0.22f, reference.tint, 0.55f, 0.16f);
                Sample highest = samples[0];
                foreach (Sample sample in samples) if (sample.elevation > highest.elevation) highest = sample;
                if (highest.elevation > -2)
                {
                    float offset = highest.elevation < today_noon.elevation ? -1.7f : 1.7f;
                    add_sky_quad(marks, highest.azimuth, Mathf.Min(highest.elevation + offset, 88f), 4.6f, 1.5f, name_cells[reference.key], reference.tint, 0.85f);
                }
            }
            var today_samples = new List<Sample>();
            for (int minutes = 0; minutes <= 1440; minutes += 4) today_samples.Add(sun_sample(today, minutes));
            add_ribbon(ribbon, today_samples, 0.5f, today_tint, 0.95f, 0.3f);

            for (int hour = 0; hour < 24; hour++)
            {
                Sample mark = sun_sample(today, hour * 60);
                if (mark.elevation < -9) continue;
                bool is_hidden = mark.elevation < sky.location.skyline_at(mark.azimuth) - 0.1f;
                float alpha = is_hidden ? 0.4f : 1f;
                add_sky_quad(marks, mark.azimuth, mark.elevation, 1f, 1f, dot_cell, today_tint, alpha);
                Vector3 tangent = (sun_sample(today, hour * 60 + 20).direction - sun_sample(today, hour * 60 - 20).direction).normalized;
                Vector3 side = Vector3.Cross(tangent, mark.direction).normalized;
                if (side.y > 0) side = -side;
                Vector3 label_direction = (mark.direction + side * (1.9f * Mathf.Deg2Rad)).normalized;
                SunPosition.to_azimuth_elevation(label_direction, out float label_azimuth, out float label_elevation);
                float cell_x = (hour % 8) * 128f;
                float cell_y = (hour / 8) * 96f;
                Rect number_cell = hour < 10 ? new Rect(cell_x + 32, cell_y + 8, 64, 80) : new Rect(cell_x + 8, cell_y + 8, 112, 80);
                add_sky_quad(marks, label_azimuth, label_elevation, hour < 10 ? 1.25f : 1.9f, 1.4f, number_cell, Color.white, alpha);
            }

            replace_mesh(ribbon_filter, "Sun paths", ribbon);
            replace_mesh(marks_filter, "Hour marks", marks);
        }

        static void replace_mesh(MeshFilter filter, string name, Buffers buffers)
        {
            if (filter == null) return;
            Mesh old_mesh = filter.sharedMesh;
            var mesh = new Mesh { name = name, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            mesh.SetVertices(buffers.positions);
            mesh.SetColors(buffers.colors);
            mesh.SetUVs(0, buffers.uvs);
            mesh.SetUVs(1, buffers.path);
            mesh.SetTriangles(buffers.triangles, 0);
            mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 2000f);
            filter.sharedMesh = mesh;
            if (old_mesh != null)
            {
                if (Application.isPlaying) Destroy(old_mesh);
                else DestroyImmediate(old_mesh);
            }
        }
    }
}
