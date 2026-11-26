Shader "YuewangTower/StormOvercastSky"
{
    Properties
    {
        _MainTex("Qianli Panorama (LatLong)", 2D) = "white" {}
        _Rotation("Panorama Rotation", Range(0, 360)) = 270
        _ZenithColor("Storm Zenith Cloud Color", Color) = (0.18, 0.21, 0.18, 1)
        _HorizonColor("Storm Horizon Mist Color", Color) = (0.48, 0.51, 0.45, 1)
        _MountainInkTint("Mountain Ink Tint", Color) = (0.13, 0.17, 0.15, 1)
        _SunGlowColor("Backlight Cloud Break", Color) = (0.80, 0.82, 0.74, 1)
        _Desaturate("Panorama Desaturation", Range(0, 1)) = 0.78
        _MountainContrast("Mountain Ink Contrast", Range(0.5, 3.0)) = 1.75
        _MountainMist("Mountain Mist Veil", Range(0, 1)) = 0.34
        _CloudContrast("Cloud Streak Contrast", Range(0, 1)) = 0.48
        _CloudSpeed("Cloud Drift Speed", Range(0, 0.05)) = 0.008
        _ClearBlend("Return To Original Panorama", Range(0, 1)) = 0
        _SunDir("Key Direction", Vector) = (-0.60, 0.28, -0.75, 0)
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
        Cull Off ZWrite Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            CBUFFER_START(UnityPerMaterial)
            half4 _ZenithColor, _HorizonColor, _MountainInkTint, _SunGlowColor;
            float _Rotation, _Desaturate, _MountainContrast, _MountainMist, _CloudContrast, _CloudSpeed, _ClearBlend;
            float4 _SunDir;
            CBUFFER_END

            struct A { float4 positionOS:POSITION; };
            struct V { float4 positionCS:SV_POSITION; float3 dir:TEXCOORD0; };

            float hash21(float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);
                return frac(p.x * p.y);
            }

            float vnoise(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                return lerp(lerp(hash21(i), hash21(i + float2(1, 0)), f.x),
                            lerp(hash21(i + float2(0, 1)), hash21(i + float2(1, 1)), f.x), f.y);
            }

            float fbm(float2 p)
            {
                float v = 0.0, a = 0.5;
                for (int k = 0; k < 4; k++)
                {
                    v += a * vnoise(p);
                    p = p * 2.07 + float2(13.1, 7.7);
                    a *= 0.5;
                }
                return v;
            }

            float2 ToLatLongUV(float3 dir, float rotDeg)
            {
                float rad = rotDeg * (PI / 180.0);
                float s, c;
                sincos(rad, s, c);
                float3 r = float3(dir.x * c - dir.z * s, dir.y, dir.x * s + dir.z * c);
                float u = atan2(r.x, -r.z) / (2.0 * PI) + 0.5;
                float v = asin(clamp(r.y, -1.0, 1.0)) / PI + 0.5;
                return float2(u, v);
            }

            V Vert(A a)
            {
                V v;
                v.dir = a.positionOS.xyz;
                v.positionCS = TransformObjectToHClip(a.positionOS.xyz);
                return v;
            }

            half4 Frag(V v) : SV_Target
            {
                float3 d = normalize(v.dir);
                float2 panUV = ToLatLongUV(d, _Rotation);
                half3 panCol = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, panUV).rgb;
                half luma = dot(panCol, half3(0.299, 0.587, 0.114));
                half sat = max(max(panCol.r, panCol.g), panCol.b) - min(min(panCol.r, panCol.g), panCol.b);
                half3 panDesat = lerp(panCol, half3(luma, luma, luma), _Desaturate);

                // Extract painted Qianli Jiangshan mountain peaks vs pale paper/sea backdrop
                half mountainMask = saturate(((0.76 - luma) * 2.1 + sat * 1.65) * _MountainContrast)
                                  * smoothstep(-0.04, 0.03, d.y)
                                  * (1.0 - smoothstep(0.18, 0.34, d.y));

                // Stormy overcast cloud dome + backlit cloud break
                float elev = saturate(d.y);
                float2 skyUV = d.xz / (abs(d.y) + 0.28) + float2(_Time.y * _CloudSpeed, _Time.y * _CloudSpeed * 0.4);
                float clouds = fbm(skyUV * float2(1.4, 2.8) + float2(1.2, 0.5));
                half3 sky = lerp(_HorizonColor.rgb, _ZenithColor.rgb, pow(elev, 0.58));
                sky = lerp(sky * (1.0 - _CloudContrast * 0.35), sky * (1.0 + _CloudContrast * 0.22), clouds);

                float sunDot = saturate(dot(d, normalize(_SunDir.xyz)));
                half breakMask = pow(sunDot, 4.0) * smoothstep(0.0, 0.45, elev) * (0.45 + 0.55 * clouds);
                sky = lerp(sky, _SunGlowColor.rgb, saturate(breakMask * 0.85));

                // Blend ink-graded Qianli Jiangshan mountains into the stormy mist horizon
                half3 peakColor = panDesat * _MountainInkTint.rgb * (2.6 + 0.8 * breakMask);
                peakColor = lerp(peakColor, _HorizonColor.rgb, _MountainMist + clouds * 0.18);
                half3 finalSky = lerp(sky, peakColor, mountainMask * 0.88);

                // Seamlessly blend below horizon into fog color
                half horizonFade = 1.0 - smoothstep(-0.06, 0.04, d.y);
                finalSky = lerp(finalSky, _HorizonColor.rgb, horizonFade);
                float2 clearUV = float2(1.25 - panUV.x, panUV.y);
                half3 clearSky = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, clearUV).rgb * 0.97;
                #if !defined(UNITY_COLORSPACE_GAMMA)
                    clearSky *= 2.2973967;
                #endif
                finalSky = lerp(finalSky, clearSky, _ClearBlend);
                return half4(finalSky, 1.0);
            }
            ENDHLSL
        }
    }
}
