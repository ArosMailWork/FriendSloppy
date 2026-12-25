Shader "Roystan/ToonURP"
{
    Properties
    {
        //Base Settings
        _Color("Color", Color) = (1,1,1,1)
        _MainTex("Main Texture", 2D) = "white" {}
        _AmbientColor("Ambient Color", Color) = (0.4,0.4,0.4,1)
        _Glossiness("Glossiness", Float) = 32

        //Rim Settings
        [HDR] _RimColor("Rim Color", Color) = (1,1,1,1)
        _RimAmount("Rim Amount", Range(0, 1)) = 0.716
        _RimThreshold("Rim Threshold", Range(0, 1)) = 0.1

        //Shadow Settings
        [ToggleUI] _Segmented ("Segmented", Float) = 1
        _ShadowSmoothness("Shadow Smoothness", Range(0.0, 1.0)) = 0.5
        _ShadowStrength("Shadow Strength", Range(0, 1)) = 0.25
        _ShadowSteps ("Shadow Steps", Int) = 3

        //Emission Map
        [HDR]_EmissionColor("Emission Color", Color) = (0,0,0)
        _EmissionStrength("Emission Strength", float) = 0
        _EmissionMap("Emission Map", 2D) = "white" {}

        // Alpha Clip
        _Cutoff ("Alpha Cutoff", Range(0,1)) = 0.5
        _Smoothness ("Alpha Cut", Range(0, 0.1)) = 0.01
    }
    SubShader
    {
        // "UniversalPipeline" is the tag URP matches at build time. Any other value
        // (e.g. "UniversalRenderPipeline") makes the build strip every variant -> pink.
        Tags
        {
            "RenderType" = "Opaque"
            "RenderPipeline" = "UniversalPipeline"
            "Queue" = "Geometry"
        }
        LOD 100

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        // Same layout in every pass -> SRP Batcher compatible.
        CBUFFER_START(UnityPerMaterial)
            float4 _MainTex_ST;
            float4 _Color;
            float4 _AmbientColor;
            float _Glossiness;
            float4 _RimColor;
            float _RimAmount;
            float _RimThreshold;
            float _Segmented;
            float _ShadowSmoothness;
            float _ShadowStrength;
            float _ShadowSteps;
            float4 _EmissionColor;
            float _EmissionStrength;
            float _Cutoff;
            float _Smoothness;
        CBUFFER_END

        TEXTURE2D(_MainTex);     SAMPLER(sampler_MainTex);
        TEXTURE2D(_EmissionMap); SAMPLER(sampler_EmissionMap);

        void ToonAlphaClip(float alpha)
        {
            float smoothAlpha = smoothstep(_Cutoff - _Smoothness, _Cutoff + _Smoothness, alpha);
            clip(smoothAlpha - 0.001);
        }
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags
            {
                "LightMode" = "UniversalForward"
                "UniversalMaterialType" = "Lit"
            }

            ZWrite On
            Cull Off
            ZTest LEqual

            HLSLPROGRAM
            #pragma target 2.0
            #pragma vertex vert
            #pragma fragment frag

            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fragment _ _LIGHT_COOKIES
            #pragma multi_compile _ LIGHTMAP_ON

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct appdata
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
                float3 normal : NORMAL;
            #if defined(LIGHTMAP_ON)
                float2 lightmapUV : TEXCOORD1;
            #endif
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 worldNormal : TEXCOORD1;
                float3 positionWS : TEXCOORD2;
            #if defined(LIGHTMAP_ON)
                float2 lightmapUV : TEXCOORD3;
            #endif
            };

            // Set to 1 by ToonBakedProbes while a scene with baked light probes is loaded. Without it SampleSH would
            // return the ambient probe and brighten every unbaked scene.
            float _ToonBakedProbes;

            // Baked light is banded like the realtime light (one band per shadow step), but the band edges are soft and
            // part of the smooth gradient is kept: hard bands turn lightmap noise and bounce light into blotches.
            #define BAKED_BAND_EDGE 0.2     // half width of the blend between two bands, in bands (0 = hard edge)
            #define BAKED_BAND_STRENGTH 0.7 // 0 = smooth baked light, 1 = fully banded

            float3 ToonBaked(float3 light, float bandSize)
            {
                float level = max(max(light.r, max(light.g, light.b)), 0.0001);
                float x = level / bandSize;
                float banded = (floor(x) + smoothstep(0.5 - BAKED_BAND_EDGE, 0.5 + BAKED_BAND_EDGE, frac(x))) * bandSize;
                return max(light, 0.0) * (lerp(level, banded, BAKED_BAND_STRENGTH) / level); // scaling keeps the hue
            }

            v2f vert (appdata input)
            {
                v2f o;
                o.positionWS = TransformObjectToWorld(input.vertex.xyz);
                o.pos = TransformWorldToHClip(o.positionWS);
                o.worldNormal = TransformObjectToWorldNormal(input.normal);
                o.uv = TRANSFORM_TEX(input.uv, _MainTex);
            #if defined(LIGHTMAP_ON)
                OUTPUT_LIGHTMAP_UV(input.lightmapUV, unity_LightmapST, o.lightmapUV);
            #endif
                return o;
            }

            float ToonSteps(float NdotL, int steps, float stepSize)
            {
                float intensity = 0;
                for (int s = 0; s < steps; s++)
                {
                    float stepStart = (float)s * stepSize;
                    float stepEnd = (float)(s + 1) * stepSize;
                    intensity += (NdotL >= stepStart && NdotL < stepEnd) ? (float)(s + 1) * stepSize : 0.0;
                }
                return intensity;
            }

            float3 ToonAdditionalLight(uint lightIndex, float3 positionWS, float3 normal, int steps, float stepSize)
            {
                Light light = GetAdditionalLight(lightIndex, positionWS);
                float NdotL = dot(light.direction, normal);
                return ToonSteps(NdotL, steps, stepSize) * light.color * light.distanceAttenuation;
            }

            half4 frag (v2f i) : SV_Target
            {
                float3 normal = normalize(i.worldNormal);
                float3 viewDir = normalize(GetWorldSpaceViewDir(i.positionWS));

                Light mainLight = GetMainLight();
                float NdotL = dot(mainLight.direction, normal);

                float4 _sample = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv);
                float4 emissionTex = SAMPLE_TEXTURE2D(_EmissionMap, sampler_EmissionMap, i.uv);

                #if defined(_MAIN_LIGHT_SHADOWS_SCREEN)
                    float4 shadowCoord = ComputeScreenPos(TransformWorldToHClip(i.positionWS));
                #else
                    float4 shadowCoord = TransformWorldToShadowCoord(i.positionWS);
                #endif
                float shadow = MainLightRealtimeShadow(shadowCoord);
                float shadowSmoothness = _Segmented > 0.5 ? _ShadowSmoothness : 1.0;
                shadow = smoothstep(0.0, shadowSmoothness, shadow);
                // Fade out at the shadow distance, after sharpening so the fade stays soft
                shadow = lerp(shadow, 1.0, GetMainLightShadowFade(i.positionWS));

                int steps = max(1, (int)_ShadowSteps); // 0 steps would divide by zero
                float stepSize = 1.0 / (float)steps;

                // Same banding as ToonSteps, plus the shadow strength on the first lit band
                float lightIntensity = 0;
                for (int step = 0; step < steps; step++)
                {
                    float stepStart = (float)step * stepSize;
                    float stepEnd = (float)(step + 1) * stepSize;

                    float lightStep = (NdotL >= stepStart && NdotL < stepEnd) ? (float)(step + 1) * stepSize : 0.0;

                    if (lightIntensity < 0.01 && lightStep > 0.01)
                    {
                        lightStep -= _ShadowStrength;
                        lightStep = clamp(lightStep, 0.0, 1.0);
                    }

                    lightIntensity += lightStep;
                }

                float4 Mainlight = 0;
                Mainlight.xyz = lightIntensity * mainLight.color * shadow;

                float4 AdditionalLight = 0;
                // Forward+ (cluster loop) needs InputData for the light iterator macro
                InputData inputData = (InputData)0;
                inputData.positionWS = i.positionWS;
                inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.pos);

                #if USE_CLUSTER_LIGHT_LOOP
                for (uint dirIndex = 0; dirIndex < min(URP_FP_DIRECTIONAL_LIGHTS_COUNT, MAX_VISIBLE_LIGHTS); dirIndex++)
                {
                    AdditionalLight.xyz += ToonAdditionalLight(dirIndex, i.positionWS, normal, steps, stepSize);
                }
                #endif

                uint additionalLightsCount = GetAdditionalLightsCount();
                LIGHT_LOOP_BEGIN(additionalLightsCount)
                    AdditionalLight.xyz += ToonAdditionalLight(lightIndex, i.positionWS, normal, steps, stepSize);
                LIGHT_LOOP_END

                float3 halfVector = normalize(mainLight.direction + viewDir);
                float NdotH = saturate(dot(normal, halfVector));
                float specularIntensity = pow(max(0.0001, NdotH * lightIntensity), _Glossiness * 0.1);
                float specular = smoothstep(0.005, 0.01, specularIntensity);

                float rimDot = 1.0 - saturate(dot(viewDir, normal));
                float rimIntensity = rimDot * pow(saturate(NdotL), _RimThreshold);
                rimIntensity = smoothstep(_RimAmount - 0.01, _RimAmount + 0.01, rimIntensity);
                // Curved surfaces only: on a flat floor the view angle alone would draw a bright ring around the camera
                rimIntensity *= saturate(length(fwidth(normal)) * 1000.0);
                float4 rim = rimIntensity * _RimColor;

                specular *= shadow;
                rim *= shadow;

                // Without a directional light URP still reports a default direction: faces edge-on to it would flicker pixel by pixel.
                if (!any(mainLight.color)) { specular = 0; rim = 0; }

                ToonAlphaClip(_sample.a);

                // Baked lamps and bounce light. Baked lamps are not in the realtime light list, so nothing counts twice.
                float4 BakedLight = 0;
                #if defined(LIGHTMAP_ON)
                    BakedLight.xyz = ToonBaked(SampleLightmap(i.lightmapUV, normal), stepSize);
                #else
                    if (_ToonBakedProbes > 0.5) BakedLight.xyz = ToonBaked(SampleSH(normal), stepSize);
                #endif

                float4 Lights = AdditionalLight + Mainlight + BakedLight;
                float4 LightToonEffect = Lights + (_AmbientColor + specular + rim);
                float4 col = LightToonEffect * _Color * _sample;
                float4 emission = emissionTex * _EmissionColor * _EmissionStrength;

                return emission + col;
            }
            ENDHLSL
        }

        // DepthOnly Pass
        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }

            ZWrite On
            ColorMask R
            Cull Off

            HLSLPROGRAM
            #pragma target 2.0
            #pragma vertex DepthOnlyVert
            #pragma fragment DepthOnlyFrag

            struct Attributes
            {
                float4 position : POSITION;
                float2 texcoord : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            Varyings DepthOnlyVert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.position.xyz);
                output.uv = TRANSFORM_TEX(input.texcoord, _MainTex);
                return output;
            }

            half DepthOnlyFrag(Varyings input) : SV_Target
            {
                ToonAlphaClip(SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv).a);
                return input.positionCS.z;
            }
            ENDHLSL
        }

        // Meta Pass: tells the lightmapper the surface colour and emission
        Pass
        {
            Name "Meta"
            Tags { "LightMode" = "Meta" }

            Cull Off

            HLSLPROGRAM
            #pragma target 2.0
            #pragma vertex MetaVert
            #pragma fragment MetaFrag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/MetaInput.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv0 : TEXCOORD0;
                float2 uv1 : TEXCOORD1;
                float2 uv2 : TEXCOORD2;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            Varyings MetaVert(Attributes input)
            {
                Varyings output;
                output.positionCS = UnityMetaVertexPosition(input.positionOS.xyz, input.uv1, input.uv2);
                output.uv = TRANSFORM_TEX(input.uv0, _MainTex);
                return output;
            }

            half4 MetaFrag(Varyings input) : SV_Target
            {
                float4 albedo = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv);
                ToonAlphaClip(albedo.a);

                MetaInput meta = (MetaInput)0;
                meta.Albedo = albedo.rgb * _Color.rgb;
                meta.Emission = SAMPLE_TEXTURE2D(_EmissionMap, sampler_EmissionMap, input.uv).rgb * _EmissionColor.rgb * _EmissionStrength;
                return UnityMetaFragment(meta);
            }
            ENDHLSL
        }

        // ShadowCaster Pass
        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }

            ZWrite On
            ZTest LEqual
            ColorMask 0
            Cull Off

            HLSLPROGRAM
            #pragma target 2.0
            #pragma vertex ShadowCasterVert
            #pragma fragment ShadowCasterFrag

            // Point/spot light shadows use _LightPosition, directional uses _LightDirection
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"

            // Set by URP for each shadow-casting light
            float3 _LightDirection;
            float3 _LightPosition;

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 texcoord : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            Varyings ShadowCasterVert(Attributes input)
            {
                Varyings output;
                float3 positionWS = TransformObjectToWorld(input.positionOS.xyz);
                float3 normalWS = TransformObjectToWorldNormal(input.normalOS);

                #if _CASTING_PUNCTUAL_LIGHT_SHADOW
                    float3 lightDirectionWS = normalize(_LightPosition - positionWS);
                #else
                    float3 lightDirectionWS = _LightDirection;
                #endif

                float4 positionCS = TransformWorldToHClip(ApplyShadowBias(positionWS, normalWS, lightDirectionWS));
                output.positionCS = ApplyShadowClamping(positionCS);
                output.uv = TRANSFORM_TEX(input.texcoord, _MainTex);
                return output;
            }

            half4 ShadowCasterFrag(Varyings input) : SV_Target
            {
                ToonAlphaClip(SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv).a);
                return 0;
            }
            ENDHLSL
        }
    }
}
