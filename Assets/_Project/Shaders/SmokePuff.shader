// Soft smoke puffs for stink clouds: unlit, alpha-blended, depth-tested but not depth-writing. The soft round
// shape is computed from the quad's UVs (no texture), and the tint comes from the particle's vertex colour, so a
// whole cloud is a handful of cheap billboards. Placeholder until the art pass brings real smoke textures.
Shader "Scrubble/SmokePuff"
{
    Properties
    {
        _Softness ("Edge Softness", Range(0.05, 1)) = 0.6
        _Wobble ("Edge Wobble", Range(0, 0.5)) = 0.18
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent" "IgnoreProjector" = "True" }

        Pass
        {
            Name "SmokeForward"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float _Softness;
                float _Wobble;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
                float4 color : COLOR;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float4 color : COLOR;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.uv = input.uv;
                output.color = input.color;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float2 centred = input.uv * 2.0 - 1.0;
                float angle = atan2(centred.y, centred.x);
                // A slightly lumpy edge so puffs don't look like perfect discs.
                float radius = length(centred) * (1.0 + _Wobble * sin(angle * 3.0 + input.color.r * 12.0));
                float alpha = saturate((1.0 - radius) / max(_Softness, 0.001));
                alpha *= alpha * (3.0 - 2.0 * alpha); // Smoothstep: thick middle, feathered rim.
                return half4(input.color.rgb, input.color.a * alpha);
            }
            ENDHLSL
        }
    }
}
