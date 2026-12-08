// Near ground and library models (stalls, cows, palms, temples...): vertex colour albedo,
// lit by the SAME sun and ambient values as the baked strip (globals from SkyController),
// with the same tone curve, so the 3D foreground matches the strip behind it.
// No Unity lights, no shadows, no lightmaps. Two-sided (back faces flip their normal),
// because some low-poly faces (palm fronds, canopies) are single quads seen from both sides.
// GPU instancing on; URP and Built-in compatible (single pass without LightMode tag).
Shader "SunPath/VertexColorLit"
{
    Properties
    {
        _Color ("Tint", Color) = (1, 1, 1, 1)
        _albedo_scale ("Albedo scale (strip uses 0.78)", Float) = 0.78
        _sky_light ("Sky light on up-facing surfaces", Float) = 1.2
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" }
        Cull Off
        ZWrite On

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #pragma multi_compile_instancing
            #include "UnityCG.cginc"

            float4 _Color;
            float _albedo_scale;
            float _sky_light;

            // Set every frame by SkyController.cs
            float3 _sun_direction;
            float3 _sun_radiance;
            float3 _ambient_color;
            float _near_sun_visible;

            struct appdata
            {
                float4 vertex : POSITION;
                float3 normal : NORMAL;
                float4 color : COLOR;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct v2f
            {
                float4 position : SV_POSITION;
                float3 normal : TEXCOORD0;
                float4 color : COLOR;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            v2f vert(appdata input)
            {
                v2f output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_OUTPUT(v2f, output);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                output.position = UnityObjectToClipPos(input.vertex);
                output.normal = UnityObjectToWorldNormal(input.normal);
                output.color = input.color;
                return output;
            }

            float4 frag(v2f input, fixed facing : VFACE) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                float3 normal = normalize(input.normal) * (facing > 0 ? 1.0 : -1.0);
                float3 albedo = input.color.rgb * _Color.rgb * _albedo_scale;   // vertex colours are linear albedo
                float direct = max(dot(normal, _sun_direction), 0.0) * _near_sun_visible;
                float sky = lerp(0.55, _sky_light, saturate(normal.y * 0.5 + 0.5));
                float3 radiance = albedo * (_ambient_color * sky + _sun_radiance * direct);
                return float4(1.0 - exp(-radiance), 1.0);                       // same tone curve as the strip
            }
            ENDCG
        }
    }
    FallBack Off
}
