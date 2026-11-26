Shader "YuewangTower/StormInkSurface"
{
    Properties
    {
        _BaseMap("Base Albedo", 2D) = "white" {}
        _NormalMap("Normal Map", 2D) = "bump" {}
        _ChiselMask("Chisel Ink Mask", 2D) = "gray" {}
        _WetMask("Wet Puddle Mask", 2D) = "black" {}
        _BaseColor("Lit Tint", Color) = (0.22, 0.24, 0.22, 1)
        _ShadowColor("Ink Shadow Tint", Color) = (0.04, 0.05, 0.045, 1)
        _MossColor("Moss Tint", Color) = (0.12, 0.17, 0.10, 1)
        _SkySpecColor("Overcast Sky Specular", Color) = (0.70, 0.73, 0.65, 1)
        _TileScale("World Tile Scale", Float) = 0.34
        _NormalScale("Normal Strength", Range(0, 2)) = 1.15
        _Wetness("Surface Wetness", Range(0, 1)) = 0.85
        _MossAmount("Moss Coverage", Range(0, 1)) = 0.36
        _ChiselStrength("Ink Chisel Contrast", Range(0, 1.5)) = 0.42
        _ContourStrength("Edge Ink Darkening", Range(0, 1)) = 0.14
        _ShoreWaterY("Water Y For Wet Edge", Float) = 9.15
        _ShoreDarken("Shoreline Wet Darken", Range(0, 1)) = 0.58
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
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

            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            TEXTURE2D(_NormalMap); SAMPLER(sampler_NormalMap);
            TEXTURE2D(_ChiselMask); SAMPLER(sampler_ChiselMask);
            TEXTURE2D(_WetMask); SAMPLER(sampler_WetMask);

            CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST;
            half4 _BaseColor, _ShadowColor, _MossColor, _SkySpecColor;
            float _TileScale, _NormalScale, _Wetness, _MossAmount, _ChiselStrength;
            float _ContourStrength, _ShoreWaterY, _ShoreDarken;
            CBUFFER_END

            struct A
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float4 tangentOS : TANGENT;
                float2 uv : TEXCOORD0;
            };

            struct V
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                half3 normalWS : TEXCOORD1;
                half3 tangentWS : TEXCOORD2;
                half3 bitangentWS : TEXCOORD3;
                float fogCoord : TEXCOORD4;
            };

            V Vert(A a)
            {
                V v;
                VertexPositionInputs pos = GetVertexPositionInputs(a.positionOS.xyz);
                VertexNormalInputs norm = GetVertexNormalInputs(a.normalOS, a.tangentOS);
                v.positionCS = pos.positionCS;
                v.positionWS = pos.positionWS;
                v.normalWS = norm.normalWS;
                v.tangentWS = norm.tangentWS;
                v.bitangentWS = norm.bitangentWS;
                v.fogCoord = ComputeFogFactor(pos.positionCS.z);
                return v;
            }

            half4 Frag(V v) : SV_Target
            {
                half3 blend = abs(normalize(v.normalWS));
                blend /= (blend.x + blend.y + blend.z + 1e-4);
                float2 uvX = v.positionWS.zy * _TileScale;
                float2 uvY = v.positionWS.xz * _TileScale;
                float2 uvZ = v.positionWS.xy * _TileScale;

                half3 texAl = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uvX).rgb * blend.x
                            + SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uvY).rgb * blend.y
                            + SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uvZ).rgb * blend.z;
                half chisel = SAMPLE_TEXTURE2D(_ChiselMask, sampler_ChiselMask, uvY * 0.6 + float2(v.positionWS.y * 0.2, 0)).r;
                half puddle = SAMPLE_TEXTURE2D(_WetMask, sampler_WetMask, uvY * 0.45).r;

                half3 nTS = UnpackNormalScale(SAMPLE_TEXTURE2D(_NormalMap, sampler_NormalMap, uvY), _NormalScale);
                half3x3 tbn = half3x3(normalize(v.tangentWS), normalize(v.bitangentWS), normalize(v.normalWS));
                half3 nWS = normalize(mul(nTS, tbn));

                half luma = dot(texAl, half3(0.299, 0.587, 0.114));
                half3 baseTone = lerp(_ShadowColor.rgb, _BaseColor.rgb, saturate(luma * 1.15));
                baseTone *= lerp(1.0 - _ChiselStrength * 0.55, 1.0 + _ChiselStrength * 0.25, chisel);

                half mossMask = saturate((nWS.y - 0.35) * 1.6) * saturate(1.2 - chisel) * _MossAmount;
                baseTone = lerp(baseTone, _MossColor.rgb, mossMask);

                half shoreMask = 1.0 - smoothstep(0.0, 1.25, max(0.0, v.positionWS.y - _ShoreWaterY));
                half localWet = saturate(_Wetness * (0.45 + 0.55 * puddle) + shoreMask * 0.65);
                baseTone *= lerp(1.0, 0.50, saturate(shoreMask * _ShoreDarken + puddle * _Wetness * 0.35));

                Light light = GetMainLight(TransformWorldToShadowCoord(v.positionWS));
                half ndotl = saturate(dot(nWS, light.direction));
                half shadow = light.shadowAttenuation;

                half3 viewDir = GetWorldSpaceNormalizeViewDir(v.positionWS);
                half skyFacing = saturate(nWS.y * 0.5 + 0.5);
                half3 ambient = lerp(_ShadowColor.rgb * 1.25, SampleSH(nWS) + _SkySpecColor.rgb * 0.22, skyFacing);
                half3 color = baseTone * (ambient + light.color * (ndotl * shadow) * 0.85);

                #if defined(_ADDITIONAL_LIGHTS)
                InputData inputData = (InputData)0;
                inputData.positionWS = v.positionWS;
                inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(v.positionCS);
                uint lightCount = GetAdditionalLightsCount();
                LIGHT_LOOP_BEGIN(lightCount)
                    Light localLight = GetAdditionalLight(lightIndex, v.positionWS);
                    color += baseTone * localLight.color * saturate(dot(nWS, localLight.direction))
                             * localLight.distanceAttenuation * localLight.shadowAttenuation;
                LIGHT_LOOP_END
                #endif

                half3 reflDir = reflect(-viewDir, nWS);
                half fresnel = pow(1.0 - saturate(dot(nWS, viewDir)), 3.2);
                half skySheen = smoothstep(0.05, 0.72, reflDir.y) * localWet;
                half3 halfVec = normalize(light.direction + viewDir);
                half specPower = lerp(20.0, 96.0, localWet);
                half spec = pow(saturate(dot(nWS, halfVec)), specPower) * localWet * 0.75 * shadow;
                color += _SkySpecColor.rgb * (fresnel * skySheen * 0.58 + spec * 0.45);

                half rimInk = smoothstep(0.56, 0.92, 1.0 - saturate(dot(normalize(v.normalWS), viewDir)));
                color = lerp(color, _ShadowColor.rgb * 0.45, rimInk * _ContourStrength);

                color = MixFog(color, v.fogCoord);
                return half4(color, 1.0);
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
    }
}
