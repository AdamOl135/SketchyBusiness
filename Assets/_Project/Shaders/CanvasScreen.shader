// The theater screen: the drawing (artwork layer) with the sabotage overlay layer composited on top.
// Unlit with a brightness control so the drawing reads clearly from anywhere in the room.
Shader "Scrubble/CanvasScreen"
{
    Properties
    {
        _ArtworkTex ("Artwork", 2D) = "white" {}
        _OverlayTex ("Overlay", 2D) = "black" {}
        _Brightness ("Brightness", Range(0.5, 2)) = 1
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "Geometry" }

        Pass
        {
            Name "Unlit"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_ArtworkTex);
            SAMPLER(sampler_ArtworkTex);
            TEXTURE2D(_OverlayTex);
            SAMPLER(sampler_OverlayTex);

            CBUFFER_START(UnityPerMaterial)
                float4 _ArtworkTex_ST;
                float4 _OverlayTex_ST;
                float _Brightness;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.uv = input.uv;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                half4 art = SAMPLE_TEXTURE2D(_ArtworkTex, sampler_ArtworkTex, input.uv);
                half4 overlay = SAMPLE_TEXTURE2D(_OverlayTex, sampler_OverlayTex, input.uv);
                half3 color = lerp(art.rgb, overlay.rgb, overlay.a) * _Brightness;
                return half4(color, 1);
            }
            ENDHLSL
        }
    }
}
