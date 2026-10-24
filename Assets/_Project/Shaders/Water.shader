// An endless sea for the ship map: a flat plane whose normals are rippled in the pixel shader by a handful of travelling waves
// (no mesh displacement, so a single quad is enough). It mixes a deep/shallow body colour with a reflection of the sky (the
// scene's skybox reflection, via Fresnel), adds a sun glint and a little foam on the crests, and fades into a far colour with
// distance so the plane's edge never shows. Opaque, with the depth passes post-processing (SSAO) needs.
Shader "Scrubble/Water"
{
    Properties
    {
        _DeepColor ("Deep Colour", Color) = (0.02, 0.17, 0.27, 1)
        _ShallowColor ("Shallow Colour", Color) = (0.08, 0.42, 0.5, 1)
        _FarColor ("Far Colour (the horizon)", Color) = (0.62, 0.74, 0.86, 1)
        _FarDistance ("Fade Distance (m)", Float) = 900
        _WaveHeight ("Wave Strength", Range(0, 2)) = 0.8
        _WaveScale ("Wave Size", Range(0.02, 1)) = 0.16
        _WaveSpeed ("Wave Speed", Range(0, 3)) = 0.9
        _Glint ("Sun Glint", Range(0, 4)) = 1.4
        _Foam ("Crest Foam", Range(0, 1)) = 0.12
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "Geometry" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        CBUFFER_START(UnityPerMaterial)
            float4 _DeepColor;
            float4 _ShallowColor;
            float4 _FarColor;
            float _FarDistance;
            float _WaveHeight;
            float _WaveScale;
            float _WaveSpeed;
            float _Glint;
            float _Foam;
        CBUFFER_END
        ENDHLSL

        Pass
        {
            Name "WaterForward"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionWS = TransformObjectToWorld(input.positionOS.xyz);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                return output;
            }

            // Four travelling sine waves in different directions; returns the surface normal and (out) the summed height.
            float3 WaveNormal(float2 p, float time, out float height)
            {
                const float2 dirs[4] = { float2(0.82, 0.57), float2(-0.45, 0.89), float2(0.97, -0.24), float2(-0.71, -0.70) };
                const float freqs[4] = { 1.0, 1.7, 2.9, 4.6 };
                const float amps[4] = { 0.55, 0.32, 0.18, 0.09 };
                const float speeds[4] = { 0.9, 1.3, 1.9, 2.6 };

                float2 slope = 0;
                height = 0;
                [unroll]
                for (int i = 0; i < 4; i++)
                {
                    float f = freqs[i] * _WaveScale;
                    float phase = dot(dirs[i], p) * f + time * speeds[i];
                    height += sin(phase) * amps[i];
                    slope += dirs[i] * (cos(phase) * amps[i] * f);
                }
                return normalize(float3(-slope.x * _WaveHeight, 1.0, -slope.y * _WaveHeight));
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float height;
                float3 normal = WaveNormal(input.positionWS.xz, _Time.y * _WaveSpeed, height);
                float3 view = normalize(_WorldSpaceCameraPos - input.positionWS);

                float facing = saturate(dot(normal, view));
                float fresnel = 0.03 + 0.97 * pow(1.0 - facing, 5.0);
                half3 sky = GlossyEnvironmentReflection(reflect(-view, normal), 0.04, 1.0);

                Light light = GetMainLight();
                half3 body = lerp(_DeepColor.rgb, _ShallowColor.rgb, pow(facing, 2.0));
                body *= 0.55 + 0.45 * saturate(dot(normal, light.direction));

                float3 halfDir = normalize(light.direction + view);
                half3 glint = light.color * pow(saturate(dot(normal, halfDir)), 220.0) * _Glint;

                half3 color = lerp(body, sky, saturate(fresnel)) + glint;

                // Foam on the highest crests.
                float crest = smoothstep(0.72, 1.0, height / 1.14) * _Foam;
                color = lerp(color, half3(0.92, 0.97, 1.0), crest);

                // Fade into the horizon colour with distance (a smooth squared falloff).
                float distanceToCamera = distance(_WorldSpaceCameraPos, input.positionWS);
                float fade = saturate(1.0 - exp(-pow(distanceToCamera / max(1.0, _FarDistance), 2.0) * 1.6));
                color = lerp(color, _FarColor.rgb, fade);
                return half4(color, 1);
            }
            ENDHLSL
        }

        // The depth passes of URP's Lit shader (they ignore the textures, which this shader has none of).
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
        UsePass "Universal Render Pipeline/Lit/DepthNormals"
    }
}
