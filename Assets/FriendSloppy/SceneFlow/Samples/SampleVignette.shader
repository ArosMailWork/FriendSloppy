// Full-screen effect used by the sample FullScreenPassRendererFeature, to prove that
// each scene camera runs renderer-feature post-processing during transitions.
Shader "Hidden/SceneSystemSample/Vignette"
{
    Properties
    {
        _Tint("Tint", Color) = (1, 0.95, 0.85, 1)
        _Strength("Vignette Strength", Range(0, 2)) = 1.2
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" }
        ZWrite Off Cull Off ZTest Always

        Pass
        {
            Name "SampleVignette"

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"

            float4 _Tint;
            float _Strength;

            half4 Frag(Varyings input) : SV_Target
            {
                half4 color = SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_LinearClamp, input.texcoord);
                float2 d = input.texcoord - 0.5;
                float vignette = saturate(1.0 - dot(d, d) * _Strength * 2.0);
                color.rgb *= _Tint.rgb * vignette;
                return color;
            }
            ENDHLSL
        }
    }
}
