Shader "YuewangTower/Brush Ink"
{
    Properties
    {
        _BaseColor ("Tint", Color) = (1,1,1,1)
        _Particle ("Particle shape", Float) = 0
        _Opacity ("Ink opacity", Range(1,3)) = 1
        _WhiteInk ("Mixed white ink", Range(0,1)) = 0
        _SplatTex ("Ink splatter", 2D) = "white" {}
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent" }
        Pass
        {
            Tags { "LightMode"="SRPDefaultUnlit" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                float _Particle;
                float _Opacity;
                float _WhiteInk;
            CBUFFER_END
            TEXTURE2D(_SplatTex);
            SAMPLER(sampler_SplatTex);
            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; half4 color : COLOR; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; half4 color : COLOR; };
            float Hash(float2 p) { return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453); }
            float Noise(float2 p)
            {
                float2 cell = floor(p), t = frac(p);
                t = t * t * (3.0 - 2.0 * t);
                return lerp(lerp(Hash(cell), Hash(cell + float2(1,0)), t.x),
                    lerp(Hash(cell + float2(0,1)), Hash(cell + 1), t.x), t.y);
            }
            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.uv = input.uv;
                output.color = input.color * _BaseColor;
                return output;
            }
            half4 Frag(Varyings input) : SV_Target
            {
                float grain = Noise(input.uv * float2(47, 19));
                float wash = Noise(input.uv * float2(13, 9));
                float distanceToEdge = _Particle > .5 ? length(input.uv * 2 - 1) : abs(input.uv.y * 2 - 1);
                float alpha = 1 - smoothstep(.38 + wash * .27, .93, distanceToEdge);
                alpha *= lerp(.5, 1, grain);
                if (_Particle > 1.5)
                {
                    alpha = SAMPLE_TEXTURE2D(_SplatTex, sampler_SplatTex, input.uv).a;
                    alpha *= lerp(.65, 1, grain);
                }
                if (_Particle > 2.5)
                    alpha = saturate(SAMPLE_TEXTURE2D(_SplatTex, sampler_SplatTex, input.uv).r * 2.8)
                        * lerp(.8, 1, grain);
                float lightInk = smoothstep(.38, .58, wash * .75 + grain * .25);
                half3 mixedInk = lerp(half3(.012, .014, .016), half3(.96, .97, .95), lightInk);
                return half4(lerp(input.color.rgb, mixedInk, _WhiteInk), saturate(input.color.a * alpha * _Opacity));
            }
            ENDHLSL
        }
    }
}
