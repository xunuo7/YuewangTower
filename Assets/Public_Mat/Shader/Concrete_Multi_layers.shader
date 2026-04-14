
Shader "Stone/Concrete_dust_road/Tiles" {
    Properties {
        _FirstLayer_mask ("FirstLayer_mask", 2D) = "white" {}
        _FirstLayer_ConcreteUV_scale ("FirstLayer_ConcreteUV_scale", Float ) = 3
        _Hue_FirstLayer ("Hue_FirstLayer", Color) = (1,1,1,1)
        _Hue_2t_FirstLayer ("Hue_2t_FirstLayer", Color) = (1,1,1,1)
        _FirstLayer_2tex_mask ("FirstLayer_2tex_mask", 2D) = "white" {}
        _Base_concret ("FirstLayer_concrete_col", 2D) = "white" {}
        _FirstLayer_concrete_col2 ("FirstLayer_concrete_col2", 2D) = "white" {}
        _FirstLayer_MAHR ("FirstLayer_MAHR", 2D) = "white" {}
        _FirstLayerNormap ("FirstLayerNormap", 2D) = "bump" {}
        _Secondlayer_mask ("Secondlayer_mask", 2D) = "white" {}
        _Second_Dust_color ("Second_Dust_color", Color) = (1,1,1,1)
        _SecondLayer_ConcreteUV_scale ("SecondLayer_ConcreteUV_scale", Float ) = 2
        _Secondlayer_Dust_color ("Secondlayer_Dust_color", 2D) = "white" {}
        _Secondlayer_MAHR ("Secondlayer_MAHR", 2D) = "white" {}
        _Secondlayer_nor ("Secondlayer_nor", 2D) = "bump" {}
        _Thirdlayer_Dust_color ("Thirdlayer_Dust_color", 2D) = "white" {}
        _Thirdlayer_ConcreteUV_scale ("Thirdlayer_ConcreteUV_scale", Float ) = 2
        _Thirdlayer_MAHR ("Thirdlayer_MAHR", 2D) = "white" {}
        _Thirdlayer_nor ("Thirdlayer_nor", 2D) = "bump" {}
        _bright_scale ("bright_scale", Float ) = 1
        _Third_Dust_color_copy ("Third_Dust_color_copy", Color) = (1,1,1,1)
    }
    SubShader {
        Tags {
            "RenderType"="Opaque"
        }
        Pass {
            Name "FORWARD"
            Tags {
                "LightMode"="ForwardBase"
            }
            
            
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #define UNITY_PASS_FORWARDBASE
            #define SHOULD_SAMPLE_SH ( defined (LIGHTMAP_OFF) && defined(DYNAMICLIGHTMAP_OFF) )
            #define _GLOSSYENV 1
            #include "UnityCG.cginc"
            #include "AutoLight.cginc"
            #include "Lighting.cginc"
            #include "UnityPBSLighting.cginc"
            #include "UnityStandardBRDF.cginc"
            #pragma multi_compile_fwdbase_fullshadows
            #pragma multi_compile LIGHTMAP_OFF LIGHTMAP_ON
            #pragma multi_compile DIRLIGHTMAP_OFF DIRLIGHTMAP_COMBINED DIRLIGHTMAP_SEPARATE
            #pragma multi_compile DYNAMICLIGHTMAP_OFF DYNAMICLIGHTMAP_ON
            #pragma multi_compile_fog
            #pragma only_renderers d3d9 d3d11 glcore gles gles3 metal d3d11_9x xboxone ps4 psp2 n3ds wiiu 
            #pragma target 3.0
            uniform sampler2D _Base_concret; uniform float4 _Base_concret_ST;
            uniform sampler2D _Secondlayer_Dust_color; uniform float4 _Secondlayer_Dust_color_ST;
            uniform float _FirstLayer_ConcreteUV_scale;
            uniform float _SecondLayer_ConcreteUV_scale;
            uniform sampler2D _FirstLayer_mask; uniform float4 _FirstLayer_mask_ST;
            uniform float4 _Hue_FirstLayer;
            uniform float4 _Second_Dust_color;
            uniform float _Thirdlayer_ConcreteUV_scale;
            uniform sampler2D _Thirdlayer_Dust_color; uniform float4 _Thirdlayer_Dust_color_ST;
            uniform sampler2D _Secondlayer_mask; uniform float4 _Secondlayer_mask_ST;
            uniform sampler2D _FirstLayerNormap; uniform float4 _FirstLayerNormap_ST;
            uniform sampler2D _Secondlayer_nor; uniform float4 _Secondlayer_nor_ST;
            uniform sampler2D _Thirdlayer_nor; uniform float4 _Thirdlayer_nor_ST;
            uniform sampler2D _FirstLayer_MAHR; uniform float4 _FirstLayer_MAHR_ST;
            uniform sampler2D _Secondlayer_MAHR; uniform float4 _Secondlayer_MAHR_ST;
            uniform sampler2D _Thirdlayer_MAHR; uniform float4 _Thirdlayer_MAHR_ST;
            uniform float _bright_scale;
            uniform sampler2D _FirstLayer_concrete_col2; uniform float4 _FirstLayer_concrete_col2_ST;
            uniform float4 _Hue_2t_FirstLayer;
            uniform sampler2D _FirstLayer_2tex_mask; uniform float4 _FirstLayer_2tex_mask_ST;
            uniform float4 _Third_Dust_color_copy;
            struct VertexInput {
                float4 vertex : POSITION;
                float3 normal : NORMAL;
                float4 tangent : TANGENT;
                float2 texcoord0 : TEXCOORD0;
                float2 texcoord1 : TEXCOORD1;
                float2 texcoord2 : TEXCOORD2;
            };
            struct VertexOutput {
                float4 pos : SV_POSITION;
                float2 uv0 : TEXCOORD0;
                float2 uv1 : TEXCOORD1;
                float2 uv2 : TEXCOORD2;
                float4 posWorld : TEXCOORD3;
                float3 normalDir : TEXCOORD4;
                float3 tangentDir : TEXCOORD5;
                float3 bitangentDir : TEXCOORD6;
                LIGHTING_COORDS(7,8)
                UNITY_FOG_COORDS(9)
                #if defined(LIGHTMAP_ON) || defined(UNITY_SHOULD_SAMPLE_SH)
                    float4 ambientOrLightmapUV : TEXCOORD10;
                #endif
            };
            VertexOutput vert (VertexInput v) {
                VertexOutput o = (VertexOutput)0;
                o.uv0 = v.texcoord0;
                o.uv1 = v.texcoord1;
                o.uv2 = v.texcoord2;
                #ifdef LIGHTMAP_ON
                    o.ambientOrLightmapUV.xy = v.texcoord1.xy * unity_LightmapST.xy + unity_LightmapST.zw;
                    o.ambientOrLightmapUV.zw = 0;
                #elif UNITY_SHOULD_SAMPLE_SH
                #endif
                #ifdef DYNAMICLIGHTMAP_ON
                    o.ambientOrLightmapUV.zw = v.texcoord2.xy * unity_DynamicLightmapST.xy + unity_DynamicLightmapST.zw;
                #endif
                o.normalDir = UnityObjectToWorldNormal(v.normal);
                o.tangentDir = normalize( mul( unity_ObjectToWorld, float4( v.tangent.xyz, 0.0 ) ).xyz );
                o.bitangentDir = normalize(cross(o.normalDir, o.tangentDir) * v.tangent.w);
                o.posWorld = mul(unity_ObjectToWorld, v.vertex);
                float3 lightColor = _LightColor0.rgb;
                o.pos = UnityObjectToClipPos( v.vertex );
                UNITY_TRANSFER_FOG(o,o.pos);
                TRANSFER_VERTEX_TO_FRAGMENT(o)
                return o;
            }
            float4 frag(VertexOutput i) : COLOR {
                i.normalDir = normalize(i.normalDir);
                float3x3 tangentTransform = float3x3( i.tangentDir, i.bitangentDir, i.normalDir);
                float3 viewDirection = normalize(_WorldSpaceCameraPos.xyz - i.posWorld.xyz);
                float node_6375 = 0.5;
                float2 node_1957 = ((i.uv0*_FirstLayer_ConcreteUV_scale)+(node_6375-(node_6375*_FirstLayer_ConcreteUV_scale)));
                float3 _FirstLayerNormap_var = UnpackNormal(tex2D(_FirstLayerNormap,TRANSFORM_TEX(node_1957, _FirstLayerNormap)));
                float2 node_2085 = ((i.uv0*_SecondLayer_ConcreteUV_scale)+(node_6375-(node_6375*_SecondLayer_ConcreteUV_scale)));
                float3 _Secondlayer_nor_var = UnpackNormal(tex2D(_Secondlayer_nor,TRANSFORM_TEX(node_2085, _Secondlayer_nor)));
                float2 node_2996 = ((i.uv0*_Thirdlayer_ConcreteUV_scale)+(node_6375-(node_6375*_Thirdlayer_ConcreteUV_scale)));
                float3 _Thirdlayer_nor_var = UnpackNormal(tex2D(_Thirdlayer_nor,TRANSFORM_TEX(node_2996, _Thirdlayer_nor)));
                float4 _Secondlayer_mask_var = tex2D(_Secondlayer_mask,TRANSFORM_TEX(i.uv0, _Secondlayer_mask));
                float4 _FirstLayer_mask_var = tex2D(_FirstLayer_mask,TRANSFORM_TEX(i.uv0, _FirstLayer_mask));
                float3 normalLocal = lerp(_FirstLayerNormap_var.rgb,lerp(_Secondlayer_nor_var.rgb,_Thirdlayer_nor_var.rgb,_Secondlayer_mask_var.rgb),_FirstLayer_mask_var.rgb);
                float3 normalDirection = normalize(mul( normalLocal, tangentTransform )); // Perturbed normals
                float3 viewReflectDirection = reflect( -viewDirection, normalDirection );
                float3 lightDirection = normalize(_WorldSpaceLightPos0.xyz);
                float3 lightColor = _LightColor0.rgb;
                float3 halfDirection = normalize(viewDirection+lightDirection);
////// Lighting:
                float attenuation = LIGHT_ATTENUATION(i);
                float3 attenColor = attenuation * _LightColor0.xyz;
                float Pi = 3.141592654;
                float InvPi = 0.31830988618;
///////// Gloss:
                float4 _FirstLayer_MAHR_var = tex2D(_FirstLayer_MAHR,TRANSFORM_TEX(i.uv0, _FirstLayer_MAHR));
                float4 _Secondlayer_MAHR_var = tex2D(_Secondlayer_MAHR,TRANSFORM_TEX(i.uv0, _Secondlayer_MAHR));
                float4 _Thirdlayer_MAHR_var = tex2D(_Thirdlayer_MAHR,TRANSFORM_TEX(i.uv0, _Thirdlayer_MAHR));
                float4 node_6342 = float4(float3(float2(lerp(_FirstLayer_MAHR_var.r,lerp(_Secondlayer_MAHR_var.r,_Thirdlayer_MAHR_var.r,_Secondlayer_mask_var.r),_FirstLayer_mask_var.r),lerp(_FirstLayer_MAHR_var.g,lerp(_Secondlayer_MAHR_var.g,_Thirdlayer_MAHR_var.g,_Secondlayer_mask_var.g),_FirstLayer_mask_var.g)),lerp(_FirstLayer_MAHR_var.b,lerp(_Secondlayer_MAHR_var.b,_Thirdlayer_MAHR_var.b,_Secondlayer_mask_var.g),_FirstLayer_mask_var.g)),lerp(_FirstLayer_MAHR_var.a,lerp(_Secondlayer_MAHR_var.a,_Thirdlayer_MAHR_var.a,_Secondlayer_mask_var.g),_FirstLayer_mask_var.g)).rgba;
                float gloss = 1.0 - node_6342.a; // Convert roughness to gloss
                float perceptualRoughness = node_6342.a;
                float roughness = perceptualRoughness * perceptualRoughness;
                float specPow = exp2( gloss * 10.0 + 1.0 );
/////// GI Data:
                UnityLight light;
                #ifdef LIGHTMAP_OFF
                    light.color = lightColor;
                    light.dir = lightDirection;
                    light.ndotl = LambertTerm (normalDirection, light.dir);
                #else
                    light.color = half3(0.f, 0.f, 0.f);
                    light.ndotl = 0.0f;
                    light.dir = half3(0.f, 0.f, 0.f);
                #endif
                UnityGIInput d;
                d.light = light;
                d.worldPos = i.posWorld.xyz;
                d.worldViewDir = viewDirection;
                d.atten = attenuation;
                #if defined(LIGHTMAP_ON) || defined(DYNAMICLIGHTMAP_ON)
                    d.ambient = 0;
                    d.lightmapUV = i.ambientOrLightmapUV;
                #else
                    d.ambient = i.ambientOrLightmapUV;
                #endif
                #if UNITY_SPECCUBE_BLENDING || UNITY_SPECCUBE_BOX_PROJECTION
                    d.boxMin[0] = unity_SpecCube0_BoxMin;
                    d.boxMin[1] = unity_SpecCube1_BoxMin;
                #endif
                #if UNITY_SPECCUBE_BOX_PROJECTION
                    d.boxMax[0] = unity_SpecCube0_BoxMax;
                    d.boxMax[1] = unity_SpecCube1_BoxMax;
                    d.probePosition[0] = unity_SpecCube0_ProbePosition;
                    d.probePosition[1] = unity_SpecCube1_ProbePosition;
                #endif
                d.probeHDR[0] = unity_SpecCube0_HDR;
                d.probeHDR[1] = unity_SpecCube1_HDR;
                Unity_GlossyEnvironmentData ugls_en_data;
                ugls_en_data.roughness = 1.0 - gloss;
                ugls_en_data.reflUVW = viewReflectDirection;
                UnityGI gi = UnityGlobalIllumination(d, 1, normalDirection, ugls_en_data );
                lightDirection = gi.light.dir;
                lightColor = gi.light.color;
////// Specular:
                float NdotL = saturate(dot( normalDirection, lightDirection ));
                float LdotH = saturate(dot(lightDirection, halfDirection));
                float3 specularColor = node_6342.r;
                float specularMonochrome;
                float4 _FirstLayer_concrete_col2_var = tex2D(_FirstLayer_concrete_col2,TRANSFORM_TEX(node_1957, _FirstLayer_concrete_col2));
                float4 _Base_concret_var = tex2D(_Base_concret,TRANSFORM_TEX(node_1957, _Base_concret));
                float4 _FirstLayer_2tex_mask_var = tex2D(_FirstLayer_2tex_mask,TRANSFORM_TEX(i.uv0, _FirstLayer_2tex_mask));
                float4 _Secondlayer_Dust_color_var = tex2D(_Secondlayer_Dust_color,TRANSFORM_TEX(node_2085, _Secondlayer_Dust_color));
                float4 _Thirdlayer_Dust_color_var = tex2D(_Thirdlayer_Dust_color,TRANSFORM_TEX(node_2996, _Thirdlayer_Dust_color));
                float3 diffuseColor = lerp(lerp((_FirstLayer_concrete_col2_var.rgb*_Hue_2t_FirstLayer.rgb),(_Base_concret_var.rgb*_Hue_FirstLayer.rgb),_FirstLayer_2tex_mask_var.rgb),(lerp((_Secondlayer_Dust_color_var.rgb*_Second_Dust_color.rgb),(_Thirdlayer_Dust_color_var.rgb*_Third_Dust_color_copy.rgb),_Secondlayer_mask_var.rgb)*_bright_scale),_FirstLayer_mask_var.rgb); // Need this for specular when using metallic
                diffuseColor = DiffuseAndSpecularFromMetallic( diffuseColor, specularColor, specularColor, specularMonochrome );
                specularMonochrome = 1.0-specularMonochrome;
                float NdotV = abs(dot( normalDirection, viewDirection ));
                float NdotH = saturate(dot( normalDirection, halfDirection ));
                float VdotH = saturate(dot( viewDirection, halfDirection ));
                float visTerm = SmithJointGGXVisibilityTerm( NdotL, NdotV, roughness );
                float normTerm = GGXTerm(NdotH, roughness);
                float specularPBL = (visTerm*normTerm) * UNITY_PI;
                #ifdef UNITY_COLORSPACE_GAMMA
                    specularPBL = sqrt(max(1e-4h, specularPBL));
                #endif
                specularPBL = max(0, specularPBL * NdotL);
                #if defined(_SPECULARHIGHLIGHTS_OFF)
                    specularPBL = 0.0;
                #endif
                half surfaceReduction;
                #ifdef UNITY_COLORSPACE_GAMMA
                    surfaceReduction = 1.0-0.28*roughness*perceptualRoughness;
                #else
                    surfaceReduction = 1.0/(roughness*roughness + 1.0);
                #endif
                specularPBL *= any(specularColor) ? 1.0 : 0.0;
                float3 directSpecular = attenColor*specularPBL*FresnelTerm(specularColor, LdotH);
                half grazingTerm = saturate( gloss + specularMonochrome );
                float3 indirectSpecular = (gi.indirect.specular);
                indirectSpecular *= FresnelLerp (specularColor, grazingTerm, NdotV);
                indirectSpecular *= surfaceReduction;
                float3 specular = (directSpecular + indirectSpecular);
/////// Diffuse:
                NdotL = max(0.0,dot( normalDirection, lightDirection ));
                half fd90 = 0.5 + 2 * LdotH * LdotH * (1-gloss);
                float nlPow5 = Pow5(1-NdotL);
                float nvPow5 = Pow5(1-NdotV);
                float3 directDiffuse = ((1 +(fd90 - 1)*nlPow5) * (1 + (fd90 - 1)*nvPow5) * NdotL) * attenColor;
                float3 indirectDiffuse = float3(0,0,0);
                indirectDiffuse += gi.indirect.diffuse;
                float3 diffuse = (directDiffuse + indirectDiffuse) * diffuseColor;
/// Final Color:
                float3 finalColor = diffuse + specular;
                fixed4 finalRGBA = fixed4(finalColor,1);
                UNITY_APPLY_FOG(i.fogCoord, finalRGBA);
                return finalRGBA;
            }
            ENDCG
        }
        Pass {
            Name "FORWARD_DELTA"
            Tags {
                "LightMode"="ForwardAdd"
            }
            Blend One One
            
            
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #define UNITY_PASS_FORWARDADD
            #define SHOULD_SAMPLE_SH ( defined (LIGHTMAP_OFF) && defined(DYNAMICLIGHTMAP_OFF) )
            #define _GLOSSYENV 1
            #include "UnityCG.cginc"
            #include "AutoLight.cginc"
            #include "Lighting.cginc"
            #include "UnityPBSLighting.cginc"
            #include "UnityStandardBRDF.cginc"
            #pragma multi_compile_fwdadd_fullshadows
            #pragma multi_compile LIGHTMAP_OFF LIGHTMAP_ON
            #pragma multi_compile DIRLIGHTMAP_OFF DIRLIGHTMAP_COMBINED DIRLIGHTMAP_SEPARATE
            #pragma multi_compile DYNAMICLIGHTMAP_OFF DYNAMICLIGHTMAP_ON
            #pragma multi_compile_fog
            #pragma only_renderers d3d9 d3d11 glcore gles gles3 metal d3d11_9x xboxone ps4 psp2 n3ds wiiu 
            #pragma target 3.0
            uniform sampler2D _Base_concret; uniform float4 _Base_concret_ST;
            uniform sampler2D _Secondlayer_Dust_color; uniform float4 _Secondlayer_Dust_color_ST;
            uniform float _FirstLayer_ConcreteUV_scale;
            uniform float _SecondLayer_ConcreteUV_scale;
            uniform sampler2D _FirstLayer_mask; uniform float4 _FirstLayer_mask_ST;
            uniform float4 _Hue_FirstLayer;
            uniform float4 _Second_Dust_color;
            uniform float _Thirdlayer_ConcreteUV_scale;
            uniform sampler2D _Thirdlayer_Dust_color; uniform float4 _Thirdlayer_Dust_color_ST;
            uniform sampler2D _Secondlayer_mask; uniform float4 _Secondlayer_mask_ST;
            uniform sampler2D _FirstLayerNormap; uniform float4 _FirstLayerNormap_ST;
            uniform sampler2D _Secondlayer_nor; uniform float4 _Secondlayer_nor_ST;
            uniform sampler2D _Thirdlayer_nor; uniform float4 _Thirdlayer_nor_ST;
            uniform sampler2D _FirstLayer_MAHR; uniform float4 _FirstLayer_MAHR_ST;
            uniform sampler2D _Secondlayer_MAHR; uniform float4 _Secondlayer_MAHR_ST;
            uniform sampler2D _Thirdlayer_MAHR; uniform float4 _Thirdlayer_MAHR_ST;
            uniform float _bright_scale;
            uniform sampler2D _FirstLayer_concrete_col2; uniform float4 _FirstLayer_concrete_col2_ST;
            uniform float4 _Hue_2t_FirstLayer;
            uniform sampler2D _FirstLayer_2tex_mask; uniform float4 _FirstLayer_2tex_mask_ST;
            uniform float4 _Third_Dust_color_copy;
            struct VertexInput {
                float4 vertex : POSITION;
                float3 normal : NORMAL;
                float4 tangent : TANGENT;
                float2 texcoord0 : TEXCOORD0;
                float2 texcoord1 : TEXCOORD1;
                float2 texcoord2 : TEXCOORD2;
            };
            struct VertexOutput {
                float4 pos : SV_POSITION;
                float2 uv0 : TEXCOORD0;
                float2 uv1 : TEXCOORD1;
                float2 uv2 : TEXCOORD2;
                float4 posWorld : TEXCOORD3;
                float3 normalDir : TEXCOORD4;
                float3 tangentDir : TEXCOORD5;
                float3 bitangentDir : TEXCOORD6;
                LIGHTING_COORDS(7,8)
                UNITY_FOG_COORDS(9)
            };
            VertexOutput vert (VertexInput v) {
                VertexOutput o = (VertexOutput)0;
                o.uv0 = v.texcoord0;
                o.uv1 = v.texcoord1;
                o.uv2 = v.texcoord2;
                o.normalDir = UnityObjectToWorldNormal(v.normal);
                o.tangentDir = normalize( mul( unity_ObjectToWorld, float4( v.tangent.xyz, 0.0 ) ).xyz );
                o.bitangentDir = normalize(cross(o.normalDir, o.tangentDir) * v.tangent.w);
                o.posWorld = mul(unity_ObjectToWorld, v.vertex);
                float3 lightColor = _LightColor0.rgb;
                o.pos = UnityObjectToClipPos( v.vertex );
                UNITY_TRANSFER_FOG(o,o.pos);
                TRANSFER_VERTEX_TO_FRAGMENT(o)
                return o;
            }
            float4 frag(VertexOutput i) : COLOR {
                i.normalDir = normalize(i.normalDir);
                float3x3 tangentTransform = float3x3( i.tangentDir, i.bitangentDir, i.normalDir);
                float3 viewDirection = normalize(_WorldSpaceCameraPos.xyz - i.posWorld.xyz);
                float node_6375 = 0.5;
                float2 node_1957 = ((i.uv0*_FirstLayer_ConcreteUV_scale)+(node_6375-(node_6375*_FirstLayer_ConcreteUV_scale)));
                float3 _FirstLayerNormap_var = UnpackNormal(tex2D(_FirstLayerNormap,TRANSFORM_TEX(node_1957, _FirstLayerNormap)));
                float2 node_2085 = ((i.uv0*_SecondLayer_ConcreteUV_scale)+(node_6375-(node_6375*_SecondLayer_ConcreteUV_scale)));
                float3 _Secondlayer_nor_var = UnpackNormal(tex2D(_Secondlayer_nor,TRANSFORM_TEX(node_2085, _Secondlayer_nor)));
                float2 node_2996 = ((i.uv0*_Thirdlayer_ConcreteUV_scale)+(node_6375-(node_6375*_Thirdlayer_ConcreteUV_scale)));
                float3 _Thirdlayer_nor_var = UnpackNormal(tex2D(_Thirdlayer_nor,TRANSFORM_TEX(node_2996, _Thirdlayer_nor)));
                float4 _Secondlayer_mask_var = tex2D(_Secondlayer_mask,TRANSFORM_TEX(i.uv0, _Secondlayer_mask));
                float4 _FirstLayer_mask_var = tex2D(_FirstLayer_mask,TRANSFORM_TEX(i.uv0, _FirstLayer_mask));
                float3 normalLocal = lerp(_FirstLayerNormap_var.rgb,lerp(_Secondlayer_nor_var.rgb,_Thirdlayer_nor_var.rgb,_Secondlayer_mask_var.rgb),_FirstLayer_mask_var.rgb);
                float3 normalDirection = normalize(mul( normalLocal, tangentTransform )); // Perturbed normals
                float3 lightDirection = normalize(lerp(_WorldSpaceLightPos0.xyz, _WorldSpaceLightPos0.xyz - i.posWorld.xyz,_WorldSpaceLightPos0.w));
                float3 lightColor = _LightColor0.rgb;
                float3 halfDirection = normalize(viewDirection+lightDirection);
////// Lighting:
                float attenuation = LIGHT_ATTENUATION(i);
                float3 attenColor = attenuation * _LightColor0.xyz;
                float Pi = 3.141592654;
                float InvPi = 0.31830988618;
///////// Gloss:
                float4 _FirstLayer_MAHR_var = tex2D(_FirstLayer_MAHR,TRANSFORM_TEX(i.uv0, _FirstLayer_MAHR));
                float4 _Secondlayer_MAHR_var = tex2D(_Secondlayer_MAHR,TRANSFORM_TEX(i.uv0, _Secondlayer_MAHR));
                float4 _Thirdlayer_MAHR_var = tex2D(_Thirdlayer_MAHR,TRANSFORM_TEX(i.uv0, _Thirdlayer_MAHR));
                float4 node_6342 = float4(float3(float2(lerp(_FirstLayer_MAHR_var.r,lerp(_Secondlayer_MAHR_var.r,_Thirdlayer_MAHR_var.r,_Secondlayer_mask_var.r),_FirstLayer_mask_var.r),lerp(_FirstLayer_MAHR_var.g,lerp(_Secondlayer_MAHR_var.g,_Thirdlayer_MAHR_var.g,_Secondlayer_mask_var.g),_FirstLayer_mask_var.g)),lerp(_FirstLayer_MAHR_var.b,lerp(_Secondlayer_MAHR_var.b,_Thirdlayer_MAHR_var.b,_Secondlayer_mask_var.g),_FirstLayer_mask_var.g)),lerp(_FirstLayer_MAHR_var.a,lerp(_Secondlayer_MAHR_var.a,_Thirdlayer_MAHR_var.a,_Secondlayer_mask_var.g),_FirstLayer_mask_var.g)).rgba;
                float gloss = 1.0 - node_6342.a; // Convert roughness to gloss
                float perceptualRoughness = node_6342.a;
                float roughness = perceptualRoughness * perceptualRoughness;
                float specPow = exp2( gloss * 10.0 + 1.0 );
////// Specular:
                float NdotL = saturate(dot( normalDirection, lightDirection ));
                float LdotH = saturate(dot(lightDirection, halfDirection));
                float3 specularColor = node_6342.r;
                float specularMonochrome;
                float4 _FirstLayer_concrete_col2_var = tex2D(_FirstLayer_concrete_col2,TRANSFORM_TEX(node_1957, _FirstLayer_concrete_col2));
                float4 _Base_concret_var = tex2D(_Base_concret,TRANSFORM_TEX(node_1957, _Base_concret));
                float4 _FirstLayer_2tex_mask_var = tex2D(_FirstLayer_2tex_mask,TRANSFORM_TEX(i.uv0, _FirstLayer_2tex_mask));
                float4 _Secondlayer_Dust_color_var = tex2D(_Secondlayer_Dust_color,TRANSFORM_TEX(node_2085, _Secondlayer_Dust_color));
                float4 _Thirdlayer_Dust_color_var = tex2D(_Thirdlayer_Dust_color,TRANSFORM_TEX(node_2996, _Thirdlayer_Dust_color));
                float3 diffuseColor = lerp(lerp((_FirstLayer_concrete_col2_var.rgb*_Hue_2t_FirstLayer.rgb),(_Base_concret_var.rgb*_Hue_FirstLayer.rgb),_FirstLayer_2tex_mask_var.rgb),(lerp((_Secondlayer_Dust_color_var.rgb*_Second_Dust_color.rgb),(_Thirdlayer_Dust_color_var.rgb*_Third_Dust_color_copy.rgb),_Secondlayer_mask_var.rgb)*_bright_scale),_FirstLayer_mask_var.rgb); // Need this for specular when using metallic
                diffuseColor = DiffuseAndSpecularFromMetallic( diffuseColor, specularColor, specularColor, specularMonochrome );
                specularMonochrome = 1.0-specularMonochrome;
                float NdotV = abs(dot( normalDirection, viewDirection ));
                float NdotH = saturate(dot( normalDirection, halfDirection ));
                float VdotH = saturate(dot( viewDirection, halfDirection ));
                float visTerm = SmithJointGGXVisibilityTerm( NdotL, NdotV, roughness );
                float normTerm = GGXTerm(NdotH, roughness);
                float specularPBL = (visTerm*normTerm) * UNITY_PI;
                #ifdef UNITY_COLORSPACE_GAMMA
                    specularPBL = sqrt(max(1e-4h, specularPBL));
                #endif
                specularPBL = max(0, specularPBL * NdotL);
                #if defined(_SPECULARHIGHLIGHTS_OFF)
                    specularPBL = 0.0;
                #endif
                specularPBL *= any(specularColor) ? 1.0 : 0.0;
                float3 directSpecular = attenColor*specularPBL*FresnelTerm(specularColor, LdotH);
                float3 specular = directSpecular;
/////// Diffuse:
                NdotL = max(0.0,dot( normalDirection, lightDirection ));
                half fd90 = 0.5 + 2 * LdotH * LdotH * (1-gloss);
                float nlPow5 = Pow5(1-NdotL);
                float nvPow5 = Pow5(1-NdotV);
                float3 directDiffuse = ((1 +(fd90 - 1)*nlPow5) * (1 + (fd90 - 1)*nvPow5) * NdotL) * attenColor;
                float3 diffuse = directDiffuse * diffuseColor;
/// Final Color:
                float3 finalColor = diffuse + specular;
                fixed4 finalRGBA = fixed4(finalColor * 1,0);
                UNITY_APPLY_FOG(i.fogCoord, finalRGBA);
                return finalRGBA;
            }
            ENDCG
        }
        Pass {
            Name "Meta"
            Tags {
                "LightMode"="Meta"
            }
            Cull Off
            
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #define UNITY_PASS_META 1
            #define SHOULD_SAMPLE_SH ( defined (LIGHTMAP_OFF) && defined(DYNAMICLIGHTMAP_OFF) )
            #define _GLOSSYENV 1
            #include "UnityCG.cginc"
            #include "Lighting.cginc"
            #include "UnityPBSLighting.cginc"
            #include "UnityStandardBRDF.cginc"
            #include "UnityMetaPass.cginc"
            #pragma fragmentoption ARB_precision_hint_fastest
            #pragma multi_compile_shadowcaster
            #pragma multi_compile LIGHTMAP_OFF LIGHTMAP_ON
            #pragma multi_compile DIRLIGHTMAP_OFF DIRLIGHTMAP_COMBINED DIRLIGHTMAP_SEPARATE
            #pragma multi_compile DYNAMICLIGHTMAP_OFF DYNAMICLIGHTMAP_ON
            #pragma multi_compile_fog
            #pragma only_renderers d3d9 d3d11 glcore gles gles3 metal d3d11_9x xboxone ps4 psp2 n3ds wiiu 
            #pragma target 3.0
            uniform sampler2D _Base_concret; uniform float4 _Base_concret_ST;
            uniform sampler2D _Secondlayer_Dust_color; uniform float4 _Secondlayer_Dust_color_ST;
            uniform float _FirstLayer_ConcreteUV_scale;
            uniform float _SecondLayer_ConcreteUV_scale;
            uniform sampler2D _FirstLayer_mask; uniform float4 _FirstLayer_mask_ST;
            uniform float4 _Hue_FirstLayer;
            uniform float4 _Second_Dust_color;
            uniform float _Thirdlayer_ConcreteUV_scale;
            uniform sampler2D _Thirdlayer_Dust_color; uniform float4 _Thirdlayer_Dust_color_ST;
            uniform sampler2D _Secondlayer_mask; uniform float4 _Secondlayer_mask_ST;
            uniform sampler2D _FirstLayer_MAHR; uniform float4 _FirstLayer_MAHR_ST;
            uniform sampler2D _Secondlayer_MAHR; uniform float4 _Secondlayer_MAHR_ST;
            uniform sampler2D _Thirdlayer_MAHR; uniform float4 _Thirdlayer_MAHR_ST;
            uniform float _bright_scale;
            uniform sampler2D _FirstLayer_concrete_col2; uniform float4 _FirstLayer_concrete_col2_ST;
            uniform float4 _Hue_2t_FirstLayer;
            uniform sampler2D _FirstLayer_2tex_mask; uniform float4 _FirstLayer_2tex_mask_ST;
            uniform float4 _Third_Dust_color_copy;
            struct VertexInput {
                float4 vertex : POSITION;
                float2 texcoord0 : TEXCOORD0;
                float2 texcoord1 : TEXCOORD1;
                float2 texcoord2 : TEXCOORD2;
            };
            struct VertexOutput {
                float4 pos : SV_POSITION;
                float2 uv0 : TEXCOORD0;
                float2 uv1 : TEXCOORD1;
                float2 uv2 : TEXCOORD2;
                float4 posWorld : TEXCOORD3;
            };
            VertexOutput vert (VertexInput v) {
                VertexOutput o = (VertexOutput)0;
                o.uv0 = v.texcoord0;
                o.uv1 = v.texcoord1;
                o.uv2 = v.texcoord2;
                o.posWorld = mul(unity_ObjectToWorld, v.vertex);
                o.pos = UnityMetaVertexPosition(v.vertex, v.texcoord1.xy, v.texcoord2.xy, unity_LightmapST, unity_DynamicLightmapST );
                return o;
            }
            float4 frag(VertexOutput i) : SV_Target {
                float3 viewDirection = normalize(_WorldSpaceCameraPos.xyz - i.posWorld.xyz);
                UnityMetaInput o;
                UNITY_INITIALIZE_OUTPUT( UnityMetaInput, o );
                
                o.Emission = 0;
                
                float node_6375 = 0.5;
                float2 node_1957 = ((i.uv0*_FirstLayer_ConcreteUV_scale)+(node_6375-(node_6375*_FirstLayer_ConcreteUV_scale)));
                float4 _FirstLayer_concrete_col2_var = tex2D(_FirstLayer_concrete_col2,TRANSFORM_TEX(node_1957, _FirstLayer_concrete_col2));
                float4 _Base_concret_var = tex2D(_Base_concret,TRANSFORM_TEX(node_1957, _Base_concret));
                float4 _FirstLayer_2tex_mask_var = tex2D(_FirstLayer_2tex_mask,TRANSFORM_TEX(i.uv0, _FirstLayer_2tex_mask));
                float2 node_2085 = ((i.uv0*_SecondLayer_ConcreteUV_scale)+(node_6375-(node_6375*_SecondLayer_ConcreteUV_scale)));
                float4 _Secondlayer_Dust_color_var = tex2D(_Secondlayer_Dust_color,TRANSFORM_TEX(node_2085, _Secondlayer_Dust_color));
                float2 node_2996 = ((i.uv0*_Thirdlayer_ConcreteUV_scale)+(node_6375-(node_6375*_Thirdlayer_ConcreteUV_scale)));
                float4 _Thirdlayer_Dust_color_var = tex2D(_Thirdlayer_Dust_color,TRANSFORM_TEX(node_2996, _Thirdlayer_Dust_color));
                float4 _Secondlayer_mask_var = tex2D(_Secondlayer_mask,TRANSFORM_TEX(i.uv0, _Secondlayer_mask));
                float4 _FirstLayer_mask_var = tex2D(_FirstLayer_mask,TRANSFORM_TEX(i.uv0, _FirstLayer_mask));
                float3 diffColor = lerp(lerp((_FirstLayer_concrete_col2_var.rgb*_Hue_2t_FirstLayer.rgb),(_Base_concret_var.rgb*_Hue_FirstLayer.rgb),_FirstLayer_2tex_mask_var.rgb),(lerp((_Secondlayer_Dust_color_var.rgb*_Second_Dust_color.rgb),(_Thirdlayer_Dust_color_var.rgb*_Third_Dust_color_copy.rgb),_Secondlayer_mask_var.rgb)*_bright_scale),_FirstLayer_mask_var.rgb);
                float specularMonochrome;
                float3 specColor;
                float4 _FirstLayer_MAHR_var = tex2D(_FirstLayer_MAHR,TRANSFORM_TEX(i.uv0, _FirstLayer_MAHR));
                float4 _Secondlayer_MAHR_var = tex2D(_Secondlayer_MAHR,TRANSFORM_TEX(i.uv0, _Secondlayer_MAHR));
                float4 _Thirdlayer_MAHR_var = tex2D(_Thirdlayer_MAHR,TRANSFORM_TEX(i.uv0, _Thirdlayer_MAHR));
                float4 node_6342 = float4(float3(float2(lerp(_FirstLayer_MAHR_var.r,lerp(_Secondlayer_MAHR_var.r,_Thirdlayer_MAHR_var.r,_Secondlayer_mask_var.r),_FirstLayer_mask_var.r),lerp(_FirstLayer_MAHR_var.g,lerp(_Secondlayer_MAHR_var.g,_Thirdlayer_MAHR_var.g,_Secondlayer_mask_var.g),_FirstLayer_mask_var.g)),lerp(_FirstLayer_MAHR_var.b,lerp(_Secondlayer_MAHR_var.b,_Thirdlayer_MAHR_var.b,_Secondlayer_mask_var.g),_FirstLayer_mask_var.g)),lerp(_FirstLayer_MAHR_var.a,lerp(_Secondlayer_MAHR_var.a,_Thirdlayer_MAHR_var.a,_Secondlayer_mask_var.g),_FirstLayer_mask_var.g)).rgba;
                diffColor = DiffuseAndSpecularFromMetallic( diffColor, node_6342.r, specColor, specularMonochrome );
                float roughness = node_6342.a;
                o.Albedo = diffColor + specColor * roughness * roughness * 0.5;
                
                return UnityMetaFragment( o );
            }
            ENDCG
        }
    }
    FallBack "Standard (Roughness setup)"
    CustomEditor "ShaderForgeMaterialInspector"
}
