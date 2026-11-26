Shader "YuewangTower/StormInkWater"
{
    Properties
    {
        _ReflectionTex("Planar Reflection", 2D) = "black" {}
        _RippleTex("Ripple Noise", 2D) = "gray" {}
        _DeepColor("Deep Water Color", Color) = (0.03, 0.045, 0.038, 1)
        _ShallowColor("Shallow Tint", Color) = (0.08, 0.11, 0.09, 1)
        _ReflectTint("Reflection Tint", Color) = (0.76, 0.79, 0.72, 1)
        _FallbackSkyColor("Fallback Sky Reflection", Color) = (0.34, 0.37, 0.33, 1)
        _RippleStrength("Ripple Distortion", Range(0, 0.06)) = 0.014
        _WaveSpeed("Wave Drift Speed", Range(0, 0.5)) = 0.04
        _ReflectAmount("Reflection Strength", Range(0, 1.2)) = 0.85
        _HasReflection("Has Planar Reflection", Float) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry+10" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_ReflectionTex); SAMPLER(sampler_ReflectionTex);
            TEXTURE2D(_RippleTex); SAMPLER(sampler_RippleTex);

            CBUFFER_START(UnityPerMaterial)
            float4 _RippleTex_ST;
            half4 _DeepColor, _ShallowColor, _ReflectTint, _FallbackSkyColor;
            float _RippleStrength, _WaveSpeed, _ReflectAmount, _HasReflection;
            CBUFFER_END

            struct A { float4 positionOS:POSITION; float3 normalOS:NORMAL; float2 uv:TEXCOORD0; };
            struct V { float4 positionCS:SV_POSITION; float4 screenPos:TEXCOORD0; float3 positionWS:TEXCOORD1; float fogCoord:TEXCOORD2; };

            V Vert(A a)
            {
                V v;
                VertexPositionInputs pos = GetVertexPositionInputs(a.positionOS.xyz);
                v.positionCS = pos.positionCS;
                v.screenPos = ComputeScreenPos(pos.positionCS);
                v.positionWS = pos.positionWS;
                v.fogCoord = ComputeFogFactor(pos.positionCS.z);
                return v;
            }

            half4 Frag(V v) : SV_Target
            {
                float2 wuv = v.positionWS.xz * 0.08;
                float t = _Time.y * _WaveSpeed;
                half n1 = SAMPLE_TEXTURE2D(_RippleTex, sampler_RippleTex, wuv + float2(t, t * 0.55)).r - 0.5;
                half n2 = SAMPLE_TEXTURE2D(_RippleTex, sampler_RippleTex, wuv * 2.2 - float2(t * 0.7, t * 1.1)).r - 0.5;
                float2 rip = float2(n1 + n2 * 0.5, n2 - n1 * 0.5) * _RippleStrength;
                rip.y *= 1.8;

                float2 screenUV = v.screenPos.xy / max(1e-4, v.screenPos.w);
                float2 reflUV = saturate(screenUV + rip);
                half3 planarRefl = SAMPLE_TEXTURE2D(_ReflectionTex, sampler_ReflectionTex, reflUV).rgb * _ReflectTint.rgb;
                half3 refl = lerp(_FallbackSkyColor.rgb * (0.85 + n1 * 0.3), planarRefl, step(0.5, _HasReflection));

                half3 viewDir = GetWorldSpaceNormalizeViewDir(v.positionWS);
                half fresnel = lerp(0.32, 0.94, pow(1.0 - saturate(viewDir.y), 2.2));
                half3 waterBase = lerp(_DeepColor.rgb, _ShallowColor.rgb, saturate(0.5 + n1 * 0.8));
                half3 color = lerp(waterBase, refl, saturate(fresnel * _ReflectAmount));

                color = MixFog(color, v.fogCoord);
                return half4(color, 1.0);
            }
            ENDHLSL
        }
    }
}
