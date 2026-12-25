// Minecraft-like nausea: slow swirl, wavy warp and a gentle drift of the picture, scaled by _Strength.
Shader "Hidden/FriendSloppy/DrunkScreen"
{
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" }
        ZWrite Off ZTest Always Cull Off

        Pass
        {
            Name "Drunk"

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"

            float _Strength, _Wave, _Swirl, _Sway;

            half4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                float2 uv = input.texcoord;
                float aspect = _ScreenParams.x / _ScreenParams.y;
                float2 p = uv - 0.5;
                p.x *= aspect;

                float angle = _Swirl * _Strength * sin(_Time.y * 0.7) * saturate(1.0 - length(p));
                float s, c;
                sincos(angle, s, c);
                p = float2(c * p.x - s * p.y, s * p.x + c * p.y);
                p.x /= aspect;

                float2 wave = float2(sin(uv.y * 9.0 + _Time.y * 2.1), sin(uv.x * 7.0 + _Time.y * 1.7)) * (_Wave * _Strength);
                float2 sway = float2(sin(_Time.y * 1.3), sin(_Time.y * 0.9)) * (_Sway * _Strength);
                float zoom = 1.0 - 2.0 * (_Wave + _Sway) * _Strength; // keeps the screen edges inside the picture

                return SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_LinearClamp, 0.5 + p * zoom + wave + sway);
            }
            ENDHLSL
        }
    }
}
