// Sky + baked horizon strip, relit by the sun. A port of the web prototype's
// sky shader (site/sun_path_vr.html). Put it on a standard Unity Sphere (NOT flipped:
// the shader culls front faces and draws the inside), scale 2000 (radius 1000),
// position (0,0,0), rotation (0,0,0), rendered after the near ground (Queue Geometry+10).
// Works in URP and the Built-in pipeline: one pass without a LightMode tag, all lighting
// done here from the globals set by SkyController. Stereo-instancing safe (XR macros).
//
// Project settings: Color Space = Linear. Textures: strip_color = sRGB on;
// strip_surface, strip_lights, strip_horizon_a/b = sRGB OFF, Wrap U = Repeat,
// Wrap V = Clamp, mipmaps on (horizon maps: mipmaps off).
// The 6144 px strips come as two halves (north half: azimuth 270..90 through
// north, south half: 90..270 through south) because older phones stop at 4096 px.
Shader "SunPath/SkyAndHorizonStrip"
{
    Properties
    {
        _color_north ("Colour, north half", 2D) = "black" {}
        _color_south ("Colour, south half", 2D) = "black" {}
        _surface_north ("Surface, north half", 2D) = "black" {}
        _surface_south ("Surface, south half", 2D) = "black" {}
        _lights_map ("Lights + water", 2D) = "black" {}
        _horizon_a_map ("Horizon N NE E SE", 2D) = "black" {}
        _horizon_b_map ("Horizon S SW W NW", 2D) = "black" {}
        _strip_bottom ("Strip bottom (deg)", Float) = -28
        _strip_top ("Strip top (deg)", Float) = 12.08
        _left_azimuth ("Strip left azimuth (deg)", Float) = 270
        _distance_near ("Distance near (m)", Float) = 100
        _distance_log_range ("ln(far / near)", Float) = 7.31
        _horizon_low ("Horizon low (deg)", Float) = -8
        _horizon_range ("Horizon range (deg)", Float) = 64
        _haze_density ("Haze density (1/m)", Float) = 0.0000105
        _valley_air_strength ("Valley air", Float) = 0
        _city_glow ("City glow: azimuth, width, amount", Vector) = (90, 50, 1, 0)
    }
    SubShader
    {
        Tags { "Queue" = "Geometry+10" "RenderType" = "Opaque" }
        Cull Front
        ZWrite Off
        ZTest LEqual

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #pragma multi_compile_instancing
            #include "UnityCG.cginc"

            sampler2D _color_north, _color_south, _surface_north, _surface_south;
            sampler2D _lights_map, _horizon_a_map, _horizon_b_map;
            float _strip_bottom, _strip_top, _left_azimuth, _distance_near, _distance_log_range;
            float _horizon_low, _horizon_range, _haze_density, _valley_air_strength;
            float4 _city_glow;

            // Set every frame by SkyController.cs
            float3 _sun_direction;        // unit vector, x = east, y = up, z = north
            float _sun_elevation, _sun_azimuth;
            float3 _sun_radiance, _sun_disc_color;
            float3 _sky_zenith, _sky_horizon, _glow_color, _ambient_color;
            float _glow_strength, _night_amount, _skyglow_amount;
            float3 _city_light_color, _led_light_color;

            struct appdata { float4 vertex : POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct v2f { float4 position : SV_POSITION; float3 direction : TEXCOORD0; UNITY_VERTEX_OUTPUT_STEREO };

            v2f vert(appdata input)
            {
                v2f output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_OUTPUT(v2f, output);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                output.position = UnityObjectToClipPos(input.vertex);
                output.direction = mul(unity_ObjectToWorld, float4(input.vertex.xyz, 0)).xyz;
                return output;
            }

            float hash12(float2 p)
            {
                float3 p3 = frac(float3(p.xyx) * 0.1031);
                p3 += dot(p3, p3.yzx + 33.33);
                return frac((p3.x + p3.y) * p3.z);
            }

            float3 sky_color(float3 direction, float azimuth)
            {
                float height = saturate(direction.y);
                float3 color = lerp(_sky_horizon, _sky_zenith, pow(height, 0.42));
                if (direction.y < 0.0) color = _sky_horizon * lerp(1.0, 0.8, saturate(-direction.y * 5.0));
                float facing = max(dot(direction, _sun_direction), 0.0);
                float band = 1.0 - smoothstep(0.0, 0.32, abs(direction.y));
                color += _glow_color * _glow_strength * (pow(facing, 18.0) * 0.32 + pow(facing, 3.0) * band * 0.22);
                float glow_offset = abs(fmod(azimuth - _city_glow.x + 540.0, 360.0) - 180.0);
                float city_side = exp(-pow(glow_offset / _city_glow.y, 2.0)) * _city_glow.z;
                color += float3(0.22, 0.11, 0.045) * _skyglow_amount * city_side * exp(-max(direction.y, 0.0) * 9.0);
                return color;
            }

            float horizon_toward_sun(float4 horizon_a, float4 horizon_b)
            {
                float position = _sun_azimuth / 45.0;
                float first = fmod(floor(position), 8.0);
                float second = fmod(first + 1.0, 8.0);
                float blend = frac(position);
                float4 index_a = float4(0, 1, 2, 3);
                float4 index_b = float4(4, 5, 6, 7);
                float4 weights_a = (1.0 - blend) * (1.0 - step(0.5, abs(index_a - first))) + blend * (1.0 - step(0.5, abs(index_a - second)));
                float4 weights_b = (1.0 - blend) * (1.0 - step(0.5, abs(index_b - first))) + blend * (1.0 - step(0.5, abs(index_b - second)));
                return _horizon_low + _horizon_range * (dot(horizon_a, weights_a) + dot(horizon_b, weights_b));
            }

            // One strip texture split into two halves: pick the half, keep derivatives smooth.
            float4 sample_halves(sampler2D north_half, sampler2D south_half, float2 uv, float2 uv_dx, float2 uv_dy)
            {
                if (uv.x < 0.5)
                    return tex2Dgrad(north_half, float2(uv.x * 2.0, uv.y), uv_dx * float2(2, 1), uv_dy * float2(2, 1));
                return tex2Dgrad(south_half, float2(uv.x * 2.0 - 1.0, uv.y), uv_dx * float2(2, 1), uv_dy * float2(2, 1));
            }

            float4 frag(v2f input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                float3 direction = normalize(input.direction);
                float elevation = degrees(asin(clamp(direction.y, -1.0, 1.0)));
                float azimuth = degrees(atan2(direction.x, direction.z));   // 0 = north (+z), 90 = east (+x)
                if (azimuth < 0.0) azimuth += 360.0;

                float3 sky = sky_color(direction, azimuth);
                float sun_angle = degrees(acos(clamp(dot(direction, _sun_direction), -1.0, 1.0)));
                float3 background = sky + _sun_disc_color * (1.0 - smoothstep(0.36, 0.46, sun_angle));
                background += _sun_disc_color * 0.012 * exp(-sun_angle / 1.4);

                // Strip coordinates; two versions of u avoid a mip seam where the strip wraps.
                float u_raw = (azimuth - _left_azimuth) / 360.0;
                float u_first = frac(u_raw);
                float u_second = frac(u_raw + 0.5) - 0.5;
                float u = fwidth(u_first) > fwidth(u_second) + 0.00001 ? frac(u_second) : u_first;
                float v = saturate((elevation - _strip_bottom) / (_strip_top - _strip_bottom));
                float2 uv = float2(u, v);
                float2 smooth_uv = float2(fwidth(u_first) > fwidth(u_second) + 0.00001 ? u_second : u_first, v);
                float2 uv_dx = ddx(smooth_uv);
                float2 uv_dy = ddy(smooth_uv);

                float4 color_sample = sample_halves(_color_north, _color_south, uv, uv_dx, uv_dy);
                float4 surface_sample = sample_halves(_surface_north, _surface_south, uv, uv_dx, uv_dy);
                float4 horizon_a = tex2D(_horizon_a_map, uv);
                float4 horizon_b = tex2D(_horizon_b_map, uv);
                float3 lights_sample = tex2Dgrad(_lights_map, uv, uv_dx, uv_dy).rgb;
                float in_strip = step(_strip_bottom, elevation) * step(elevation, _strip_top);
                float coverage = color_sample.a * in_strip;

                float3 albedo = color_sample.rgb * 0.78;   // texture is sRGB: Unity already made it linear
                float east = surface_sample.r * 2.0 - 1.0;
                float north = surface_sample.g * 2.0 - 1.0;
                float3 normal = normalize(float3(east, sqrt(max(0.0, 1.0 - east * east - north * north)), north));
                float distance_m = _distance_near * exp(surface_sample.b * _distance_log_range);
                float sky_light = surface_sample.a * 1.25;

                float horizon = horizon_toward_sun(horizon_a, horizon_b);
                float sun_visible = smoothstep(horizon - 0.5, horizon + 0.7, _sun_elevation);
                float3 direct = _sun_radiance * max(dot(normal, _sun_direction), 0.0) * sun_visible;
                float3 lit = albedo * (_ambient_color * sky_light + direct);
                lit += (_city_light_color * lights_sample.r * lights_sample.r + _led_light_color * lights_sample.g * lights_sample.g) * _night_amount * 1.6;

                float water = lights_sample.b;
                if (water > 0.02)
                {
                    float2 wave_cell = floor(uv * float2(3072.0, 900.0));
                    float3 wave_normal = normalize(float3((hash12(wave_cell) - 0.5) * 0.16, 1.0, (hash12(wave_cell + 19.7) - 0.5) * 0.16));
                    float3 reflected = reflect(direction, wave_normal);
                    reflected.y = abs(reflected.y);
                    float facing_up = saturate(-direction.y);
                    float fresnel = 0.02 + 0.98 * pow(1.0 - facing_up, 5.0);
                    float3 reflection = sky_color(normalize(reflected), azimuth);
                    float toward_sun = max(dot(normalize(reflected), _sun_direction), 0.0);
                    float3 glint = _sun_radiance * (pow(toward_sun, 700.0) * 40.0 + pow(toward_sun, 40.0) * 0.35) * sun_visible;
                    float3 sea = lit * (1.0 - fresnel) + reflection * fresnel * 0.85 + glint;
                    lit = lerp(lit, sea, saturate(water));
                }

                float valley_air = 1.0 + _valley_air_strength * smoothstep(0.3, -3.5, elevation);
                float transmittance = exp(-distance_m * _haze_density * valley_air);
                float3 land = lit * transmittance + sky * (1.0 - transmittance);
                float3 radiance = lerp(background, land, coverage);

                // Same exponential tone curve as the prototype: display = 1 - exp(-radiance).
                return float4(1.0 - exp(-radiance), 1.0);
            }
            ENDCG
        }
    }
}
