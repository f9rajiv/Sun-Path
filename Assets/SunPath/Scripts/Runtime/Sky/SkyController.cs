// Computes the sun for the current place, date and time (AppState) and publishes it to
// every Sun Path shader as global values: sun direction and colour, sky colours, ambient
// light, night amount. The sky sphere, the near ground and the props all light themselves
// from these values, so no Unity light is needed (and URP does no lighting work).
// Port of update_sun_and_sky() in the web prototype.
using UnityEngine;

namespace SunPath
{
    [DefaultExecutionOrder(-50)]
    public class SkyController : MonoBehaviour
    {
        [Tooltip("Optional. A Unity directional light kept in line with the sun (not needed by Sun Path shaders).")]
        public Light sun_light;

        public PlaceDefinition place { get; private set; }
        public LocationFile location { get; private set; }
        public SunPosition.SunSky current_sun { get; private set; }
        public Vector3 sun_direction { get; private set; } = Vector3.up;
        public float skyline_at_sun { get; private set; }
        public bool has_place => location != null;

        // Sky colours by sun elevation, authored as display colours (same table as the web version).
        struct SkyKey { public float elevation; public Color zenith, horizon, glow; public Vector3 ambient; }

        static readonly SkyKey[] sky_keys =
        {
            key(-18, "#04060c", "#070b16", "#000000", 0.012f, 0.016f, 0.03f),
            key(-10, "#070b19", "#121a33", "#1a1220", 0.02f, 0.026f, 0.05f),
            key(-5, "#13204a", "#4a3f63", "#7a3a2a", 0.06f, 0.07f, 0.12f),
            key(-1.5f, "#24386d", "#c87a5f", "#ff8a4a", 0.16f, 0.15f, 0.2f),
            key(1.5f, "#325d9c", "#efab7a", "#ffa057", 0.3f, 0.3f, 0.36f),
            key(6, "#3a6db1", "#f2cba6", "#ffc27a", 0.42f, 0.46f, 0.56f),
            key(14, "#3a76c2", "#bcd6ee", "#ffe0b0", 0.5f, 0.58f, 0.74f),
            key(40, "#2c69bd", "#a8cbeb", "#fff0d8", 0.55f, 0.64f, 0.82f),
            key(90, "#2660b3", "#9cc3e8", "#ffffff", 0.58f, 0.67f, 0.86f),
        };

        static SkyKey key(float elevation, string zenith, string horizon, string glow, float ambient_r, float ambient_g, float ambient_b)
        {
            return new SkyKey { elevation = elevation, zenith = to_radiance(zenith), horizon = to_radiance(horizon), glow = to_radiance(glow), ambient = new Vector3(ambient_r, ambient_g, ambient_b) };
        }

        // Inverse of the shaders' tone curve (display = 1 - exp(-radiance)), so the sky shows the authored colour.
        static Color to_radiance(string hex)
        {
            ColorUtility.TryParseHtmlString(hex, out Color display);
            Color linear = display.linear;
            return new Color(-Mathf.Log(1 - Mathf.Min(linear.r, 0.96f)), -Mathf.Log(1 - Mathf.Min(linear.g, 0.96f)), -Mathf.Log(1 - Mathf.Min(linear.b, 0.96f)));
        }

        static float smooth_step(float edge_from, float edge_to, float value)
        {
            float t = Mathf.Clamp01((value - edge_from) / (edge_to - edge_from));
            return t * t * (3 - 2 * t);
        }

        // Shader globals are set as vectors, never as colours: Unity would convert colours
        // from sRGB to linear in a Linear project, and these values are already linear radiance.
        static void set_rgb(string name, Color color)
        {
            Shader.SetGlobalVector(name, new Vector4(color.r, color.g, color.b, 1f));
        }

        static void set_rgb(string name, Vector3 color)
        {
            Shader.SetGlobalVector(name, new Vector4(color.x, color.y, color.z, 1f));
        }

        public void apply_place(PlaceDefinition definition)
        {
            place = definition;
            location = definition.get_data();
            configure_sky_material(definition.sky_material, location, definition.city_glow);
            refresh();
        }

        // The per-place constants of the sky material (also written by ProjectBuilder at edit time).
        public static void configure_sky_material(Material material, LocationFile data, Vector3 city_glow)
        {
            if (material == null || data == null) return;
            StripInfo strip = data.strip;
            material.SetFloat("_strip_bottom", strip.bottom_degrees);
            material.SetFloat("_strip_top", strip.top_degrees);
            material.SetFloat("_left_azimuth", strip.left_azimuth_degrees);
            material.SetFloat("_distance_near", strip.distance_near_m);
            material.SetFloat("_distance_log_range", Mathf.Log(strip.distance_far_m / strip.distance_near_m));
            material.SetFloat("_horizon_low", strip.horizon_low_degrees);
            material.SetFloat("_horizon_range", strip.horizon_high_degrees - strip.horizon_low_degrees);
            material.SetFloat("_haze_density", 1f / Mathf.Max(data.location.air.haze_distance_m, 1f));
            material.SetFloat("_valley_air_strength", data.location.air.valley_air);
            material.SetVector("_city_glow", new Vector4(city_glow.x, city_glow.y, city_glow.z, 0f));
        }

        void Update()
        {
            if (location != null) refresh();
        }

        public void refresh()
        {
            AppState state = AppState.get();
            if (state == null || location == null) return;

            SunPosition.Place sun_place = location.place();
            current_sun = SunPosition.solar_position(sun_place, state.day_of_year, state.local_minutes);
            float elevation = current_sun.elevation_degrees;
            sun_direction = SunPosition.direction(current_sun.azimuth_degrees, elevation);
            skyline_at_sun = location.skyline_at(current_sun.azimuth_degrees);

            SkyKey lower = sky_keys[0], upper = sky_keys[sky_keys.Length - 1];
            for (int index = 1; index < sky_keys.Length; index++)
            {
                if (elevation <= sky_keys[index].elevation) { lower = sky_keys[index - 1]; upper = sky_keys[index]; break; }
            }
            float amount = Mathf.Clamp01((elevation - lower.elevation) / Mathf.Max(upper.elevation - lower.elevation, 0.001f));
            Color zenith = Color.Lerp(lower.zenith, upper.zenith, amount);
            Color horizon = Color.Lerp(lower.horizon, upper.horizon, amount);
            if (location.location.air.thin_air > 0f) { zenith *= 0.62f; horizon *= 0.9f; }
            Vector3 ambient = Vector3.Lerp(lower.ambient, upper.ambient, amount);

            float sun_strength = 2.2f * smooth_step(-1.0f, 6.0f, elevation);
            Color sun_tint = Color.Lerp(new Color(1.0f, 0.42f, 0.16f), new Color(1.0f, 0.94f, 0.86f), smooth_step(0, 22, elevation));
            float night = smooth_step(1.5f, -7, elevation);
            float visible_over_skyline = smooth_step(skyline_at_sun - 0.4f, skyline_at_sun + 0.6f, elevation);

            Shader.SetGlobalVector("_sun_direction", sun_direction);
            Shader.SetGlobalFloat("_sun_elevation", elevation);
            Shader.SetGlobalFloat("_sun_azimuth", current_sun.azimuth_degrees);
            set_rgb("_sun_radiance", sun_tint * sun_strength);
            set_rgb("_sun_disc_color", sun_tint * (26f * smooth_step(-1.2f, 0.5f, elevation)));
            set_rgb("_sky_zenith", zenith);
            set_rgb("_sky_horizon", horizon);
            set_rgb("_glow_color", Color.Lerp(lower.glow, upper.glow, amount));
            Shader.SetGlobalFloat("_glow_strength", smooth_step(-9, -1, elevation) * (1 - 0.6f * smooth_step(5, 35, elevation)));
            set_rgb("_ambient_color", ambient);
            Shader.SetGlobalFloat("_night_amount", night);
            Shader.SetGlobalFloat("_skyglow_amount", night);
            Shader.SetGlobalFloat("_near_sun_visible", visible_over_skyline);
            set_rgb("_city_light_color", new Vector3(1.0f, 0.56f, 0.26f));
            set_rgb("_led_light_color", new Vector3(0.86f, 0.9f, 1.0f));

            if (sun_light != null)
            {
                sun_light.transform.rotation = Quaternion.LookRotation(-sun_direction);
                sun_light.color = sun_tint;
                sun_light.intensity = sun_strength * visible_over_skyline;
                sun_light.shadows = LightShadows.None;
            }
        }
    }
}
