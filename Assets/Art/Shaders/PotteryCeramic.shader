Shader "YuewangTower/PotteryCeramic"
{
    Properties
    {
        _BaseColor("Glaze", Color) = (.28,.48,.4,1)
        _Motif("Motif", Float) = 0
        _Glazed("Glazed", Range(0,1)) = 0
        _KeepCrack("Keep old trace", Range(0,1)) = 0
        _KilnHeat("Kiln heat", Range(0,1)) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            CBUFFER_START(UnityPerMaterial)
            half4 _BaseColor;
            float _Motif, _Glazed, _KeepCrack, _KilnHeat;
            CBUFFER_END
            struct A { float4 positionOS:POSITION; float3 normalOS:NORMAL; float2 uv:TEXCOORD0; };
            struct V { float4 positionCS:SV_POSITION; float3 world:TEXCOORD0; half3 normal:TEXCOORD1; float2 uv:TEXCOORD2; };
            V Vert(A a)
            {
                V v; v.world=TransformObjectToWorld(a.positionOS.xyz);
                v.positionCS=TransformWorldToHClip(v.world);v.normal=TransformObjectToWorldNormal(a.normalOS);v.uv=a.uv;return v;
            }
            half4 Frag(V v):SV_Target
            {
                float u=v.uv.x, y=v.uv.y;
                float grain=sin(u*1256+y*77)*sin(y*803+u*51)*.018;
                half3 color=lerp(half3(.47,.27,.14),_BaseColor.rgb,_Glazed);
                color*=1+grain+sin(y*640)*.012;
                float border=(1-smoothstep(.006,.012,abs(y-.86)))+(1-smoothstep(.006,.012,abs(y-.18)));
                float wave=1-smoothstep(.002,.005,abs(y-(.47+.025*sin(u*75.398))));
                float cloud=1-smoothstep(.002,.006,abs(y-(.54+.04*cos(u*37.699)+.012*cos(u*113.097))));
                float motif=_Motif<.5?0:(_Motif<1.5?wave:cloud);
                color=lerp(color,color*.65,saturate((border*.7+motif)*_Glazed));
                float segment=floor(y*12), f=frac(y*12);
                float noise=lerp(frac(sin(segment*73.13)*532.1),frac(sin((segment+1)*73.13)*532.1),f);
                float center=.27+(noise-.5)*.018;
                float crack=1-smoothstep(.0008,.002,abs(u-center));
                float branch=1-smoothstep(.0008,.0018,abs(u-(center+(y-.55)*.12)));
                crack=max(crack,branch*step(.55,y)*step(y,.77));
                color=lerp(color,half3(.11,.065,.035),crack*_KeepCrack*step(.16,y));
                half3 n=normalize(v.normal);
                Light light=GetMainLight(TransformWorldToShadowCoord(v.world));
                half diffuse=saturate(dot(n,light.direction));
                // 工坊室内保留柔和补光，避免屋顶阴影把釉面压成单色。
                half3 studio=normalize(half3(.35,.8,.55));
                half fill=saturate(dot(n,studio));
                half3 lit=color*(max(SampleSH(n),half3(.36,.36,.36))+.6*fill+light.color*.45*diffuse*light.shadowAttenuation);
                half3 h=normalize(studio+GetWorldSpaceNormalizeViewDir(v.world));
                half spec=pow(saturate(dot(n,h)),48)*.42*_Glazed;
                return half4(lit+spec*half3(1,.96,.87)+_KilnHeat*half3(.45,.12,.015),1);
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
    }
}
