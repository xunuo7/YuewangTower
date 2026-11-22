Shader "YuewangTower/MoYanDissolve"
{
    Properties
    {
        _BaseMap("Texture", 2D) = "white" {}
        _BaseColor("Color", Color) = (1,1,1,1)
        _Dissolve("Dissolve", Range(0,1)) = 0
        [HDR] _EdgeColor("Gold Edge", Color) = (2,1.3,.35,1)
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="TransparentCutout" "Queue"="AlphaTest" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST, _BaseColor, _EdgeColor;
            float _Dissolve;
            CBUFFER_END
            struct Attributes { float4 positionOS:POSITION; float3 normalOS:NORMAL; float2 uv:TEXCOORD0; };
            struct Varyings { float4 positionCS:SV_POSITION; float3 positionWS:TEXCOORD0; float3 normalWS:TEXCOORD1; float2 uv:TEXCOORD2; };
            Varyings vert(Attributes v)
            {
                Varyings o;
                o.positionWS=TransformObjectToWorld(v.positionOS.xyz);
                o.positionCS=TransformWorldToHClip(o.positionWS);
                o.normalWS=TransformObjectToWorldNormal(v.normalOS);
                o.uv=TRANSFORM_TEX(v.uv,_BaseMap);
                return o;
            }
            half4 frag(Varyings i):SV_Target
            {
                float3 p=i.positionWS*2.7;
                float n=frac(sin(dot(floor(p),float3(12.9898,78.233,37.719)))*43758.5453);
                float edge=n-_Dissolve*1.03;
                clip(edge);
                half3 albedo=SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,i.uv).rgb*_BaseColor.rgb;
                Light light=GetMainLight();
                half lighting=.45+.55*saturate(dot(normalize(i.normalWS),light.direction));
                half3 color=albedo*lighting*light.color;
                color+=_EdgeColor.rgb*(1-smoothstep(0,.07,edge))*step(.001,_Dissolve);
                return half4(color,1);
            }
            ENDHLSL
        }
    }
}
