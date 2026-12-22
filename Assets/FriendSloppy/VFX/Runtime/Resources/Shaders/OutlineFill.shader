// Outline pass 2 (URP): draws the object again, pushed out along the smooth normal (UV3, baked by Outline.cs; falls back to the
// vertex normal), only where stencil != 1 (outside the mask). Width is _OutlineWidth/1000 of the view depth => constant on screen.
// Properties set by Outline.cs: _OutlineColor, _OutlineWidth, _ZTest. Pair with OutlineMask.
Shader "FriendSloppy/OutlineFill"
{
    Properties
    {
        [HDR] _OutlineColor ("Outline Color", Color) = (1, 1, 0, 1)
        _OutlineWidth ("Outline Width", Range(0, 10)) = 2
        [Enum(UnityEngine.Rendering.CompareFunction)] _ZTest ("ZTest", Float) = 8
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent+110" }

        Pass
        {
            Name "OutlineFill"
            Tags { "LightMode" = "SRPDefaultUnlit" }

            Cull Off
            ZTest [_ZTest]
            ZWrite Off
            Blend SrcAlpha OneMinusSrcAlpha
            ColorMask RGB

            Stencil
            {
                Ref 1
                Comp NotEqual
            }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _OutlineColor;
                float _OutlineWidth;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float3 smoothNormalOS : TEXCOORD3;
            };

            struct Varyings { float4 positionCS : SV_POSITION; };

            Varyings vert(Attributes input)
            {
                Varyings output;
                float3 normalOS = any(input.smoothNormalOS) ? input.smoothNormalOS : input.normalOS;
                float3 positionVS = TransformWorldToView(TransformObjectToWorld(input.positionOS.xyz));
                float3 normalVS = normalize(TransformWorldToViewDir(TransformObjectToWorldNormal(normalOS)));
                positionVS += normalVS * (-positionVS.z * _OutlineWidth / 1000.0);
                output.positionCS = TransformWViewToHClip(positionVS);
                return output;
            }

            half4 frag(Varyings input) : SV_Target { return _OutlineColor; }
            ENDHLSL
        }
    }
}
