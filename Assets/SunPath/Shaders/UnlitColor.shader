// Opaque flat colour for menu panels and buttons (colour comes from a MaterialPropertyBlock
// "_Color" per button, so all buttons share one material). Two-sided, no lighting.
Shader "SunPath/UnlitColor"
{
    Properties
    {
        _Color ("Colour", Color) = (0.1, 0.12, 0.18, 1)
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry+20" }
        Cull Off
        ZWrite On

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "UnityCG.cginc"

            float4 _Color;

            struct appdata { float4 vertex : POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct v2f { float4 position : SV_POSITION; UNITY_VERTEX_OUTPUT_STEREO };

            v2f vert(appdata input)
            {
                v2f output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_OUTPUT(v2f, output);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                output.position = UnityObjectToClipPos(input.vertex);
                return output;
            }

            float4 frag(v2f input) : SV_Target
            {
                return float4(_Color.rgb, 1.0);
            }
            ENDCG
        }
    }
    FallBack Off
}
