// Round, anti-aliased brush dab stamped into the canvas render texture by CanvasSurface.
// Instanced: one draw call per run of stamps sharing a color and size.
Shader "Scrubble/BrushStamp"
{
    Properties
    {
        _StampColor ("Stamp Color (linear)", Vector) = (0, 0, 0, 1)
        _EdgeSoftness ("Edge Softness (0-1 of radius)", Float) = 0.1
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" "RenderType" = "Transparent" }

        Pass
        {
            Name "Stamp"
            // Separate alpha blend keeps the artwork layer fully opaque and the overlay layer correct.
            Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
            ZWrite Off
            ZTest Always
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _StampColor;
                float _EdgeSoftness;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.uv = input.uv;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float distanceFromCenter = length(input.uv - 0.5) * 2.0;
                float coverage = 1.0 - smoothstep(1.0 - _EdgeSoftness, 1.0, distanceFromCenter);
                return half4(_StampColor.rgb, _StampColor.a * coverage);
            }
            ENDHLSL
        }
    }
}
