// Mirror glass for PlanarMirror: a silver-blue "switched off" look, cross-faded to the live reflection by _Reflection.
// Unlit URP. PlanarMirror sets _BaseMap, _BaseMap_ST and _Reflection per renderer; tune the two colours on the material.
Shader "FriendSloppy/PlanarMirrorGlass"
{
    Properties
    {
        [MainColor] _BaseColor("Reflection Tint", Color) = (1, 1, 1, 1)
        [MainTexture] _BaseMap("Reflection", 2D) = "black" {}
        _OffColor("Off Glass Colour", Color) = (0.62, 0.71, 0.8, 1)
        _ShineColor("Off Glass Shine", Color) = (0.82, 0.89, 0.95, 1)
        _Reflection("Reflection Amount", Range(0, 1)) = 0
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" "RenderPipeline" = "UniversalPipeline" }

        Pass
        {
            Name "Unlit"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4 _BaseColor;
                half4 _OffColor;
                half4 _ShineColor;
                half _Reflection;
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
                float fog : TEXCOORD1;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.uv = input.uv;
                output.fog = ComputeFogFactor(output.positionCS.z);
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                // Off look: a slightly darker bottom plus two hard-edged diagonal glints (toon style).
                float2 uv = input.uv;
                float diagonal = uv.x - uv.y * 0.35;
                float glint = step(abs(diagonal - 0.18), 0.05) + step(abs(diagonal - 0.29), 0.018);
                half3 off = lerp(_OffColor.rgb * lerp(0.85, 1.05, uv.y), _ShineColor.rgb, saturate(glint));

                half3 reflection = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, TRANSFORM_TEX(uv, _BaseMap)).rgb * _BaseColor.rgb;
                half3 color = lerp(off, reflection, _Reflection);
                return half4(MixFog(color, input.fog), 1);
            }
            ENDHLSL
        }

        UsePass "Universal Render Pipeline/Unlit/DepthOnly"
        UsePass "Universal Render Pipeline/Unlit/DepthNormalsOnly"
    }
}
