// Placeholder "toon" look until the art pass: two-band lighting from the main light, ambient fill,
// and an optional vertex-color multiply on top of a per-object base color (the avatar's painted face band).
Shader "Scrubble/ToonPlaceholder"
{
    Properties
    {
        _BaseColor ("Base Color", Color) = (1, 1, 1, 1)
        _ShadeColor ("Shade Multiplier", Color) = (0.62, 0.62, 0.75, 1)
        _BandThreshold ("Light/Shade Threshold", Range(-1, 1)) = 0.05
        _BandSoftness ("Band Softness", Range(0.001, 0.5)) = 0.05
        _RimStrength ("Rim Strength", Range(0, 1)) = 0.15
        [Toggle] _UseVertexColor ("Use Vertex Color", Float) = 0
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "Geometry" }

        Pass
        {
            Name "ToonForward"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseColor;
                float4 _ShadeColor;
                float _BandThreshold;
                float _BandSoftness;
                float _RimStrength;
                float _UseVertexColor;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float4 color : COLOR;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 normalWS : TEXCOORD0;
                float3 viewDirWS : TEXCOORD1;
                float4 color : COLOR;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                VertexPositionInputs positions = GetVertexPositionInputs(input.positionOS.xyz);
                output.positionCS = positions.positionCS;
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.viewDirWS = GetWorldSpaceViewDir(positions.positionWS);
                output.color = input.color;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                Light mainLight = GetMainLight();
                float3 normal = normalize(input.normalWS);
                float lambert = dot(normal, mainLight.direction);
                float lit = smoothstep(_BandThreshold - _BandSoftness, _BandThreshold + _BandSoftness, lambert);

                // Built-in primitive meshes have no vertex colors, so only meshes that bake them opt in.
                half3 albedo = _BaseColor.rgb * lerp(half3(1, 1, 1), input.color.rgb, _UseVertexColor);
                half3 shade = lerp(albedo * _ShadeColor.rgb, albedo, lit) * mainLight.color;
                half3 ambient = albedo * SampleSH(normal) * 0.35;

                float rim = pow(1.0 - saturate(dot(normalize(input.viewDirWS), normal)), 3.0) * _RimStrength;
                return half4(shade + ambient + rim, 1);
            }
            ENDHLSL
        }
    }
}
