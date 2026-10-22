// Scrubble's cartoon look: soft two-band lighting from the main light (with shadows), smooth fill from additional lights
// (stage spots, chandeliers), ambient from the scene's trilight, an optional base texture and vertex colours, a rim
// highlight, a toon specular spot, emission, fog, and an optional inverted-hull outline for characters and items.
// Works in Forward and Forward+; has the shadow, depth and depth-normals passes post-processing (SSAO) needs.
Shader "Scrubble/Toon"
{
    Properties
    {
        [MainTexture] _BaseMap ("Base Map", 2D) = "white" {}
        [MainColor] _BaseColor ("Base Color", Color) = (1, 1, 1, 1)
        _ShadeColor ("Shade Multiplier", Color) = (0.62, 0.62, 0.75, 1)
        _BandThreshold ("Light/Shade Threshold", Range(-1, 1)) = 0.05
        _BandSoftness ("Band Softness", Range(0.001, 0.5)) = 0.05
        _AmbientStrength ("Ambient Strength", Range(0, 1.5)) = 0.45
        _RimStrength ("Rim Strength", Range(0, 1)) = 0.15
        _SpecStrength ("Highlight Strength", Range(0, 1)) = 0
        _SpecSize ("Highlight Size", Range(0.5, 0.999)) = 0.92
        [Toggle] _UseVertexColor ("Use Vertex Color", Float) = 0
        [HDR] _EmissionColor ("Emission", Color) = (0, 0, 0, 1)
        _OutlineWidth ("Outline Width (m)", Range(0, 0.1)) = 0
        _OutlineColor ("Outline Color", Color) = (0.08, 0.06, 0.1, 1)
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Cull", Float) = 2
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "Geometry" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        // One CBUFFER for every pass keeps the shader SRP-Batcher compatible.
        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST;
            float4 _BaseColor;
            float4 _ShadeColor;
            float4 _EmissionColor;
            float4 _OutlineColor;
            float _BandThreshold;
            float _BandSoftness;
            float _AmbientStrength;
            float _RimStrength;
            float _SpecStrength;
            float _SpecSize;
            float _UseVertexColor;
            float _OutlineWidth;
            float _Cull;
        CBUFFER_END
        ENDHLSL

        Pass
        {
            Name "ToonForward"
            Tags { "LightMode" = "UniversalForward" }
            Cull [_Cull]

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag

            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fragment _ _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile_fog
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
                float4 color : COLOR;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float2 uv : TEXCOORD2;
                float4 color : COLOR;
                half fogFactor : TEXCOORD3;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            Varyings Vert(Attributes input)
            {
                Varyings output = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);
                VertexPositionInputs positions = GetVertexPositionInputs(input.positionOS.xyz);
                output.positionCS = positions.positionCS;
                output.positionWS = positions.positionWS;
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                output.color = input.color;
                output.fogFactor = ComputeFogFactor(positions.positionCS.z);
                return output;
            }

            // Smooth two-band step: 0 in shade, 1 in light.
            half Band(half lambert)
            {
                return smoothstep(_BandThreshold - _BandSoftness, _BandThreshold + _BandSoftness, lambert);
            }

            half4 Frag(Varyings input, FRONT_FACE_TYPE facing : FRONT_FACE_SEMANTIC) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                float3 normal = normalize(input.normalWS) * IS_FRONT_VFACE(facing, 1.0, -1.0);
                float3 viewDir = normalize(GetWorldSpaceViewDir(input.positionWS));

                InputData inputData = (InputData)0;
                inputData.positionWS = input.positionWS;
                inputData.normalWS = normal;
                inputData.viewDirectionWS = viewDir;
                inputData.shadowCoord = TransformWorldToShadowCoord(input.positionWS);
                inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(input.positionCS);
                half4 shadowMask = half4(1, 1, 1, 1);

                AmbientOcclusionFactor ao = (AmbientOcclusionFactor)1;
                #if defined(_SCREEN_SPACE_OCCLUSION)
                    ao = GetScreenSpaceAmbientOcclusion(inputData.normalizedScreenSpaceUV);
                #endif

                half4 baseSample = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv);
                half3 albedo = baseSample.rgb * _BaseColor.rgb * lerp(half3(1, 1, 1), input.color.rgb, _UseVertexColor);

                // Main light: banded; shadows pull toward the shade colour rather than black.
                Light mainLight = GetMainLight(inputData.shadowCoord, inputData.positionWS, shadowMask);
                half lambert = dot(normal, mainLight.direction);
                half lit = Band(lambert) * mainLight.shadowAttenuation * mainLight.distanceAttenuation;
                half3 diffuse = lerp(_ShadeColor.rgb, half3(1, 1, 1), lit) * mainLight.color;

                half3 halfDir = normalize(mainLight.direction + viewDir);
                half spec = smoothstep(_SpecSize, _SpecSize + 0.02, dot(normal, halfDir)) * lit;
                half3 specular = spec * mainLight.color * _SpecStrength;

                // Additional lights (stage spots, chandeliers): smooth fill so they read as pools of light.
                #if defined(_ADDITIONAL_LIGHTS)
                    uint pixelLightCount = GetAdditionalLightsCount();
                    #if USE_CLUSTER_LIGHT_LOOP
                    [loop] for (uint dirIndex = 0; dirIndex < min(URP_FP_DIRECTIONAL_LIGHTS_COUNT, MAX_VISIBLE_LIGHTS); dirIndex++)
                    {
                        CLUSTER_LIGHT_LOOP_SUBTRACTIVE_LIGHT_CHECK
                        Light dirLight = GetAdditionalLight(dirIndex, inputData, shadowMask, ao);
                        diffuse += dirLight.color * (saturate(dot(normal, dirLight.direction)) * dirLight.distanceAttenuation * dirLight.shadowAttenuation);
                    }
                    #endif
                    LIGHT_LOOP_BEGIN(pixelLightCount)
                        Light light = GetAdditionalLight(lightIndex, inputData, shadowMask, ao);
                        diffuse += light.color * (saturate(dot(normal, light.direction)) * light.distanceAttenuation * light.shadowAttenuation);
                    LIGHT_LOOP_END
                #endif

                half3 ambient = SampleSH(normal) * _AmbientStrength * ao.indirectAmbientOcclusion;
                half rim = pow(1.0 - saturate(dot(viewDir, normal)), 3.0) * _RimStrength;

                half3 color = albedo * (diffuse + ambient) + specular + rim + _EmissionColor.rgb;
                color = MixFog(color, input.fogFactor);
                return half4(color, 1);
            }
            ENDHLSL
        }

        // Inverted-hull outline (only drawn when the material sets a width).
        Pass
        {
            Name "Outline"
            Tags { "LightMode" = "SRPDefaultUnlit" }
            Cull Front

            HLSLPROGRAM
            #pragma vertex OutlineVert
            #pragma fragment OutlineFrag
            #pragma multi_compile_fog

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                half fogFactor : TEXCOORD0;
            };

            Varyings OutlineVert(Attributes input)
            {
                Varyings output;
                // Width is in world metres: push the vertex out along the world-space normal.
                float3 positionWS = TransformObjectToWorld(input.positionOS.xyz);
                float3 normalWS = normalize(TransformObjectToWorldNormal(input.normalOS));
                positionWS += normalWS * _OutlineWidth;
                // With no width the vertex goes outside the clip volume, so nothing is drawn.
                output.positionCS = _OutlineWidth > 0.0001 ? TransformWorldToHClip(positionWS) : float4(2, 2, 2, 1);
                output.fogFactor = ComputeFogFactor(output.positionCS.z);
                return output;
            }

            half4 OutlineFrag(Varyings input) : SV_Target
            {
                return half4(MixFog(_OutlineColor.rgb, input.fogFactor), 1);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ZWrite On
            ZTest LEqual
            ColorMask 0
            Cull [_Cull]

            HLSLPROGRAM
            #pragma vertex ShadowPassVertex
            #pragma fragment ShadowPassFragment
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #pragma multi_compile_instancing
            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);
            #include "Packages/com.unity.render-pipelines.universal/Shaders/ShadowCasterPass.hlsl"
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On
            ColorMask R
            Cull [_Cull]

            HLSLPROGRAM
            #pragma vertex DepthOnlyVertex
            #pragma fragment DepthOnlyFragment
            #pragma multi_compile_instancing
            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);
            #include "Packages/com.unity.render-pipelines.universal/Shaders/DepthOnlyPass.hlsl"
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }
            ZWrite On
            Cull [_Cull]

            HLSLPROGRAM
            #pragma vertex DepthNormalsVertex
            #pragma fragment DepthNormalsFragment
            #pragma multi_compile_fragment _ _WRITE_RENDERING_LAYERS
            #pragma multi_compile_instancing
            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);
            #include "Packages/com.unity.render-pipelines.universal/Shaders/DepthNormalsPass.hlsl"
            ENDHLSL
        }
    }
}
