Shader "YuewangTower/StormMistWisp"
{
    Properties
    {
        _MainTex("Mist Wisp", 2D) = "white" {}
        _Color("Mist Color", Color) = (0.70, 0.74, 0.66, 0.42)
        _FadeNear("Camera Fade Near", Float) = 6.0
        _FadeFar("Camera Fade Far", Float) = 18.0
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent+50" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Off
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            CBUFFER_START(UnityPerMaterial)
            float4 _MainTex_ST;
            half4 _Color;
            float _FadeNear, _FadeFar;
            CBUFFER_END

            struct A { float4 positionOS:POSITION; float2 uv:TEXCOORD0; };
            struct V { float4 positionCS:SV_POSITION; float2 uv:TEXCOORD0; float3 positionWS:TEXCOORD1; };

            V Vert(A a)
            {
                V v;
                v.positionWS = TransformObjectToWorld(a.positionOS.xyz);
                v.positionCS = TransformWorldToHClip(v.positionWS);
                v.uv = TRANSFORM_TEX(a.uv, _MainTex);
                return v;
            }

            half4 Frag(V v) : SV_Target
            {
                half4 t = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, v.uv);
                float distFade = smoothstep(_FadeNear, _FadeFar, distance(v.positionWS, _WorldSpaceCameraPos));
                return half4(t.rgb * _Color.rgb, t.a * _Color.a * distFade);
            }
            ENDHLSL
        }
    }
}
