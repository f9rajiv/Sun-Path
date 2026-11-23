// Transparent flat colour for interface overlays: the gaze reticle, the hint arrow and the
// fade-to-black quad (ZTest Always, queue Overlay: drawn on top of everything), and the
// toast background (ZTest LessEqual, queue Transparent, so the toast text draws over it).
// Colour and alpha come from "_Color" (MaterialPropertyBlock per renderer).
Shader "SunPath/OverlayUnlit"
{
    Properties
    {
        _Color ("Colour", Color) = (1, 1, 1, 1)
        [Enum(UnityEngine.Rendering.CompareFunction)] _ZTest ("ZTest", Float) = 8
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Overlay" "IgnoreProjector" = "True" }
        Cull Off
        ZWrite Off
        ZTest [_ZTest]
        Blend SrcAlpha OneMinusSrcAlpha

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
                return _Color;
            }
            ENDCG
        }
    }
    FallBack Off
}
