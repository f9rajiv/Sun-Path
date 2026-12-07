// Flat colour panel for the menu: buttons and the status bar.
// Rounded corners and a thin border are computed in the fragment shader from the quad's UV and
// its size in metres (no textures, no extra meshes), so one material still serves every panel:
// colour, border colour and size come from a MaterialPropertyBlock per renderer (see GazeButton).
// Two-sided, no lighting, drawn after the world (Queue Geometry+20) and before TextMeshPro's
// transparent text (queue 3000), so the labels stay on top of their panel.
Shader "SunPath/UnlitColor"
{
    Properties
    {
        _Color ("Fill colour", Color) = (0.1, 0.12, 0.18, 1)
        _border_color ("Border colour", Color) = (1, 1, 1, 0.18)
        _size ("Panel size in metres (x, y)", Vector) = (0.19, 0.07, 0, 0)
        _corner_radius ("Corner radius (m)", Float) = 0.016
        _border_width ("Border width (m)", Float) = 0.0016
        // The menu panels sit below the horizon with nothing in front of them and keep LEqual.
        // The info card floats at reading distance, where a tree or the classmate figure can be
        // nearer than it is, so its own material sets Always and the card stays readable.
        [Enum(UnityEngine.Rendering.CompareFunction)] _ZTest ("ZTest", Float) = 4
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Geometry+20" "IgnoreProjector" = "True" }
        Cull Off
        ZWrite Off
        ZTest [_ZTest]
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #pragma multi_compile_instancing
            #include "UnityCG.cginc"

            float4 _Color;
            float4 _border_color;
            float4 _size;
            float _corner_radius;
            float _border_width;

            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct v2f { float4 position : SV_POSITION; float2 uv : TEXCOORD0; UNITY_VERTEX_OUTPUT_STEREO };

            v2f vert(appdata input)
            {
                v2f output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_OUTPUT(v2f, output);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                output.position = UnityObjectToClipPos(input.vertex);
                output.uv = input.uv;
                return output;
            }

            // Distance to the edge of a rounded rectangle, in metres: negative inside, 0 on the edge.
            float rounded_rect_distance(float2 uv, float2 size, float radius)
            {
                float2 half_size = size * 0.5;
                radius = min(radius, min(half_size.x, half_size.y));
                float2 from_centre = abs((uv - 0.5) * size);
                float2 corner = from_centre - (half_size - radius);
                return length(max(corner, 0.0)) + min(max(corner.x, corner.y), 0.0) - radius;
            }

            float4 frag(v2f input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                float2 size = max(_size.xy, 0.001);
                float distance_m = rounded_rect_distance(input.uv, size, _corner_radius);

                // One screen pixel of the panel, so the edge stays smooth at any distance.
                float edge = max(fwidth(distance_m), 0.00001);
                float inside = 1.0 - smoothstep(-edge, edge, distance_m);
                float border = (1.0 - smoothstep(-edge, edge, distance_m + _border_width)) ;

                float3 color = lerp(_border_color.rgb, _Color.rgb, border);
                float alpha = inside * lerp(_border_color.a, _Color.a, border);
                return float4(color, alpha);
            }
            ENDCG
        }
    }
    FallBack Off
}
