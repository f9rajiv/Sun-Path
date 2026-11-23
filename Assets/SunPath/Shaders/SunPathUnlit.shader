// Unlit, transparent, vertex-coloured: the sun-path ribbons and hour marks.
// Vertex colour alpha carries "hidden behind the horizon" (faint); uv2.x carries
// the distance along the path in degrees and uv2.y = 1 for dashed (hidden) parts.
// The hour-label quads use _MainTex (the hour atlas); ribbons use its opaque white corner.
// Works in URP and Built-in (no LightMode tag); stereo-instancing safe.
Shader "SunPath/SunPathUnlit"
{
    Properties
    {
        _MainTex ("Atlas (white = tint)", 2D) = "white" {}
        _opacity ("Opacity", Range(0, 1)) = 1
    }
    SubShader
    {
        Tags { "Queue" = "Transparent+5" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Off

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float _opacity;

            struct appdata { float4 vertex : POSITION; float4 color : COLOR; float2 uv : TEXCOORD0; float2 path : TEXCOORD1; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct v2f { float4 position : SV_POSITION; float4 color : COLOR; float2 uv : TEXCOORD0; float2 path : TEXCOORD1; UNITY_VERTEX_OUTPUT_STEREO };

            v2f vert(appdata input)
            {
                v2f output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_OUTPUT(v2f, output);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                output.position = UnityObjectToClipPos(input.vertex);
                output.color = input.color;
                output.uv = input.uv;
                output.path = input.path;
                return output;
            }

            float4 frag(v2f input) : SV_Target
            {
                float4 glyph = tex2D(_MainTex, input.uv);
                float dash = lerp(1.0, step(0.45, frac(input.path.x / 2.4)), input.path.y);
                float3 color = lerp(float3(0.03, 0.05, 0.09), input.color.rgb, saturate(glyph.r * 1.2));
                return float4(color, glyph.a * input.color.a * dash * _opacity);
            }
            ENDCG
        }
    }
}
