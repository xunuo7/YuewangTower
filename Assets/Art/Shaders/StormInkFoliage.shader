Shader "YuewangTower/StormInkFoliage"
{
    Properties
    {
        _MainTex("Texture (RGBA)", 2D) = "white" {}
        _LitColor("Lit Ink Color", Color) = (0.14, 0.18, 0.12, 1)
        _ShadowColor("Deep Ink Shadow", Color) = (0.02, 0.028, 0.02, 1)
        _RimColor("Backlight Mist Rim", Color) = (0.58, 0.62, 0.54, 1)
        _Cutoff("Alpha Cutoff", Range(0, 0.9)) = 0.34
        _RimStrength("Backlight Rim Strength", Range(0, 1)) = 0.38
        _WindStrength("Wind Sway Strength", Range(0, 0.4)) = 0.08
        _WindSpeed("Wind Sway Speed", Range(0, 5)) = 1.65
        _WindHeightBase("Root Height Offset", Float) = 1.2
        _IsBark("Is Bark (Opaque & Rigid)", Float) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="TransparentCutout" "Queue"="AlphaTest" }
        Cull Off
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            CBUFFER_START(UnityPerMaterial)
            float4 _MainTex_ST;
            half4 _LitColor, _ShadowColor, _RimColor;
            float _Cutoff, _RimStrength, _WindStrength, _WindSpeed, _WindHeightBase, _IsBark;
            CBUFFER_END

            struct A { float4 positionOS:POSITION; float3 normalOS:NORMAL; float2 uv:TEXCOORD0; };
            struct V { float4 positionCS:SV_POSITION; float3 positionWS:TEXCOORD0; half3 normalWS:TEXCOORD1; float2 uv:TEXCOORD2; float fogCoord:TEXCOORD3; };

            float3 ApplyWind(float3 posOS, float3 posWS)
            {
                if (_IsBark > 0.5) return posWS;
                float weight = saturate((posOS.y - _WindHeightBase) * 0.25);
                float phase = _Time.y * _WindSpeed + posWS.x * 0.35 + posWS.z * 0.27;
                posWS.x += sin(phase) * _WindStrength * weight;
                posWS.z += cos(phase * 0.77 + 1.1) * _WindStrength * 0.7 * weight;
                return posWS;
            }

            V Vert(A a)
            {
                V v;
                float3 posWS = TransformObjectToWorld(a.positionOS.xyz);
                posWS = ApplyWind(a.positionOS.xyz, posWS);
                v.positionWS = posWS;
                v.positionCS = TransformWorldToHClip(posWS);
                v.normalWS = TransformObjectToWorldNormal(a.normalOS);
                v.uv = TRANSFORM_TEX(a.uv, _MainTex);
                v.fogCoord = ComputeFogFactor(v.positionCS.z);
                return v;
            }

            half4 Frag(V v, half facing : VFACE) : SV_Target
            {
                half4 tex = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, v.uv);
                if (_IsBark < 0.5)
                    clip(tex.a - _Cutoff);

                half3 n = normalize(v.normalWS) * facing;
                Light light = GetMainLight(TransformWorldToShadowCoord(v.positionWS));
                half ndotl = saturate(dot(n, light.direction) * 0.5 + 0.5) * lerp(0.55, 1.0, light.shadowAttenuation);

                half texLuma = dot(tex.rgb, half3(0.299, 0.587, 0.114));
                half contrastLuma = _IsBark > 0.5 ? saturate((texLuma - 0.04) * 3.4) : saturate(texLuma * 1.65);
                half3 baseTint = lerp(_ShadowColor.rgb, _LitColor.rgb, contrastLuma);
                half3 color = lerp(_ShadowColor.rgb, baseTint * (0.72 + 0.65 * light.color), ndotl);

                #if defined(_ADDITIONAL_LIGHTS)
                InputData inputData = (InputData)0;
                inputData.positionWS = v.positionWS;
                inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(v.positionCS);
                uint lightCount = GetAdditionalLightsCount();
                LIGHT_LOOP_BEGIN(lightCount)
                    Light localLight = GetAdditionalLight(lightIndex, v.positionWS);
                    color += baseTint * localLight.color * saturate(dot(n, localLight.direction) * 0.5 + 0.5)
                             * localLight.distanceAttenuation * localLight.shadowAttenuation;
                LIGHT_LOOP_END
                #endif

                half3 viewDir = GetWorldSpaceNormalizeViewDir(v.positionWS);
                half backLight = pow(saturate(dot(-viewDir, light.direction)), 2.2) * (1.0 - abs(dot(n, viewDir)));
                color += _RimColor.rgb * backLight * _RimStrength;

                color = MixFog(color, v.fogCoord);
                return half4(color, 1.0);
            }
            ENDHLSL
        }
        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode"="ShadowCaster" }
            ZWrite On
            ZTest LEqual
            Cull Off
            HLSLPROGRAM
            #pragma vertex VertShadow
            #pragma fragment FragShadow
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            CBUFFER_START(UnityPerMaterial)
            float4 _MainTex_ST;
            float _Cutoff, _WindStrength, _WindSpeed, _WindHeightBase, _IsBark;
            CBUFFER_END
            struct A { float4 positionOS:POSITION; float2 uv:TEXCOORD0; };
            struct V { float4 positionCS:SV_POSITION; float2 uv:TEXCOORD0; };
            V VertShadow(A a)
            {
                V v;
                float3 posWS = TransformObjectToWorld(a.positionOS.xyz);
                if (_IsBark <= 0.5)
                {
                    float weight = saturate((a.positionOS.y - _WindHeightBase) * 0.25);
                    float phase = _Time.y * _WindSpeed + posWS.x * 0.35 + posWS.z * 0.27;
                    posWS.x += sin(phase) * _WindStrength * weight;
                    posWS.z += cos(phase * 0.77 + 1.1) * _WindStrength * 0.7 * weight;
                }
                v.positionCS = TransformWorldToHClip(posWS);
                v.uv = TRANSFORM_TEX(a.uv, _MainTex);
                return v;
            }
            half4 FragShadow(V v) : SV_Target
            {
                if (_IsBark < 0.5)
                    clip(SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, v.uv).a - _Cutoff);
                return 0;
            }
            ENDHLSL
        }
    }
}
