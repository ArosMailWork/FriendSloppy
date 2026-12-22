// Grab beam (URP, unlit, additive): soft-edged HDR ribbon with bright pulses running along it, hand (uv.x = 0) -> object (uv.x = 1).
// Used by GrabBeam.cs on a LineRenderer (textureMode Stretch: uv.x along the length, uv.y across the width).
// _Phase (pulse scroll position) and _Strain (0..1, blends _Color -> _WarnColor) are set per beam by GrabBeam.cs through a
// MaterialPropertyBlock; _PulseSpeed here is the base speed GrabBeam.cs reads (it integrates the phase so speed changes never jump).
Shader "FriendSloppy/GrabBeam"
{
    Properties
    {
        [HDR] _Color ("Color", Color) = (0.35, 1.1, 2.2, 1)
        [HDR] _WarnColor ("Strain Color", Color) = (2.6, 0.55, 0.15, 1)
        _Intensity ("Intensity", Range(0, 8)) = 1
        _PulseSpeed ("Pulse Speed (pulses/s along the beam)", Float) = 1.6
        _PulseCount ("Pulse Count (along the beam)", Float) = 4
        _PulseSharpness ("Pulse Sharpness (higher = shorter dashes)", Range(1, 16)) = 3
        _Strain ("Strain (set by script)", Range(0, 1)) = 0
        _Phase ("Phase (set by script)", Float) = 0
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" }

        Pass
        {
            Name "GrabBeam"
            Tags { "LightMode" = "SRPDefaultUnlit" }

            Cull Off
            ZWrite Off
            Blend SrcAlpha One

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                half4 _WarnColor;
                float _Intensity;
                float _PulseSpeed;
                float _PulseCount;
                float _PulseSharpness;
                float _Strain;
                float _Phase;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
                half4 color : COLOR;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                half4 color : COLOR;
            };

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                OUT.positionCS = TransformObjectToHClip(IN.positionOS.xyz);
                OUT.uv = IN.uv;
                OUT.color = IN.color;
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float edge = 1.0 - abs(IN.uv.y * 2.0 - 1.0);               // 0 at the border, 1 in the middle
                float soft = smoothstep(0.0, 0.7, edge);                    // soft falloff across the width
                float core = edge * edge;                                   // brighter center line

                float s = frac(IN.uv.x * _PulseCount - _Phase);             // 0..1 inside one pulse period, moves toward uv.x = 1
                float pulse = pow(saturate(1.0 - s), _PulseSharpness);      // bright head, fading tail

                float fade = smoothstep(0.0, 0.06, IN.uv.x);                // no hard start at the hand
                float energy = (0.3 + 1.7 * pulse) * (0.5 + 0.5 * core);

                half3 tint = lerp(_Color.rgb, _WarnColor.rgb, saturate(_Strain));
                half3 rgb = tint * _Intensity * energy * IN.color.rgb;
                return half4(rgb, soft * fade * saturate(_Color.a) * IN.color.a);
            }
            ENDHLSL
        }
    }
}
