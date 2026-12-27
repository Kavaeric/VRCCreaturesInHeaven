#ifndef HIYU_STANDARD_INCLUDED
    #define HIYU_STANDARD_INCLUDED

    struct appdata_full_custom
    {
        float4 vertex : POSITION;
        float4 color : COLOR;
        float3 normal : NORMAL;
        float4 tangent : TANGENT;
        float2 uv : TEXCOORD0;
        float2 uv1 : TEXCOORD1;
        float2 uv2 : TEXCOORD2;
        float2 uv3 : TEXCOORD3;
        float2 uv4 : TEXCOORD4;
        float2 uv5 : TEXCOORD5;
        float2 uv6 : TEXCOORD6;
        float2 uv7 : TEXCOORD7;
        UNITY_VERTEX_INPUT_INSTANCE_ID
    };

    struct v2f
    {
        float4 pos : SV_POSITION;
        float4 color : COLOR;
        float3 normal : NORMAL;
        float4 tangent : TANGENT;
        float4 uvs01 : TEXCOORD0;
        float4 uvs23 : TEXCOORD1;
        float4 uvs45 : TEXCOORD2;
        float4 uvs67 : TEXCOORD3;
        float3 worldPos : TEXCOORD4;
        UNITY_LIGHTING_COORDS(6,7)
        UNITY_FOG_COORDS(8)
        UNITY_VERTEX_INPUT_INSTANCE_ID
        UNITY_VERTEX_OUTPUT_STEREO
    };

    v2f vert (appdata_full_custom v)
    {
        v2f o;
        UNITY_SETUP_INSTANCE_ID(v);
        UNITY_INITIALIZE_OUTPUT(v2f, o);
        UNITY_TRANSFER_INSTANCE_ID(v, o);
        UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
        
        o.pos = UnityObjectToClipPos(v.vertex);
        o.color = v.color;
        o.normal = UnityObjectToWorldDir(v.normal);
        o.tangent = float4(UnityObjectToWorldDir(v.tangent.xyz), v.tangent.w * unity_WorldTransformParams.w);
        o.uvs01 = float4(v.uv, v.uv1);
        o.uvs23 = float4(v.uv2, v.uv3);
        o.uvs45 = float4(v.uv4, v.uv5);
        o.uvs67 = float4(v.uv6, v.uv7);
        o.worldPos = mul(unity_ObjectToWorld, v.vertex).xyz;
        UNITY_TRANSFER_LIGHTING(o, v.uv1)
        UNITY_TRANSFER_FOG(o, o.pos)
        return o;
    }

    uint _DecalSrcFileNumberOfColumns = 8;
    uint _SrcFileNumberOfColumns = 8;
    
    struct decalData {
        float3 uvw;
        float opacity;
    };
    decalData GetDecalData(v2f i) {
        float2 uv = i.uvs45.zw;
        float2 indexCoord = floor(i.uvs67.xy);
        int index = indexCoord.x + indexCoord.y * _DecalSrcFileNumberOfColumns;

        decalData data;
        data.uvw = float3(uv, index);
        data.opacity = i.uvs45.x;
        return data;
    }

    //  Unpack main UV from v2f
    float3 GetMainTexCoord(v2f i) {
        float2 uv = i.uvs01.xy;
        float2 indexCoord = floor(i.uvs67.zw);
        float indexBias = UNITY_ACCESS_INSTANCED_PROP(Props, _IndexBias);
        int index = indexCoord.x + indexCoord.y * _SrcFileNumberOfColumns + indexBias;
        return float3(uv, index);
    }

    void RotateUVs(inout float3 uvw, float rotationSpeed) {
        UNITY_BRANCH
        if(uvw.z == 9) {
            float g = 1.875;
            float h = 0.125;
            bool a = abs(uvw.x - g) < h;
            bool b = abs(uvw.y - g) < h;
            
            if(a && b) {
                float sinX = sin ( rotationSpeed * _Time );
                float cosX = cos ( rotationSpeed * _Time );
                float sinY = sin ( rotationSpeed * _Time );
                float2x2 rotationMatrix = float2x2( cosX, -sinX, sinY, cosX);
                uvw.xy = mul ( uvw.xy - float2(g,g), rotationMatrix ) + float2(g,g);
            }
        }
    }
    
    //  Get diffuse color from tinted maintex & decal tex
    float4 SampleDiffuse(float3 uvw, decalData decal, float4 vertexColor) {
        float4 mainTex = UNITY_SAMPLE_TEX2DARRAY(_MainTex, uvw);
        float4 color = UNITY_ACCESS_INSTANCED_PROP(Props, _Color);
        mainTex.rgb *= vertexColor.rgb * color.rgb;
        mainTex.a *= color.a;
        
        float4 decalTex = UNITY_SAMPLE_TEX2DARRAY(_DecalArray, float3(decal.uvw));
        mainTex.rgb = lerp(mainTex.rgb, decalTex.rgb, decalTex.a * decal.opacity);
        return mainTex;
    }

    //  Forward Base & Add Passes
    fixed4 frag (v2f i) : SV_Target
    {
        UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
        UNITY_SETUP_INSTANCE_ID(i);

        float3 uvw = GetMainTexCoord(i);
        RotateUVs(uvw, 120);
        float4 pos = i.pos;

        surfaceData d;
        d.worldPos = i.worldPos;
        d.viewDir = normalize(UnityWorldSpaceViewDir(d.worldPos));

        float normalStrengthOffset = i.uvs45.y;
        _NormalStrength0 += normalStrengthOffset;
        float3 normal = SurfaceNormal(uvw, i.normal, i.tangent);
        d.normal = normal;
        d.tangent = i.tangent;

        //  Diffuse Texture
        decalData decalInfo = GetDecalData(i);
        float4 sampled_diffuse_tex = SampleDiffuse(uvw, decalInfo, i.color);

        float3 substrate_color = sampled_diffuse_tex.rgb;
        float alpha = sampled_diffuse_tex.a;

        UNITY_LIGHT_ATTENUATION(shadowAtten, i, d.worldPos)

        float2 metalRoughOffsets = i.uvs23.zw;
        float metallic, occlusion, roughness;
        SampleMetallicAORoughness(uvw, metalRoughOffsets, metallic, occlusion, roughness);

        light directLight;
        directLight.direction = SafeNormalize(UnityWorldSpaceLightDir(d.worldPos), d.normal);
        directLight.color = _LightColor0.rgb * saturate(shadowAtten);
        lightingDots dots = CalculateLightingDots(d.viewDir, normal, directLight.direction);
        
        //  Diffuse Light
        float3 diffuseFront = BurleyDiffuse(dots.NdotV, dots.NdotL, dot(d.viewDir, directLight.direction), substrate_color);
        float3 diffuseLight = diffuseFront * dots.NdotL * directLight.color;
        diffuseLight *= 1.0 - metallic;

        float3 surfaceRadiance = diffuseLight;
        
        float3 f0 = SpecularColor(substrate_color,  metallic);

        float3 ambientDiffuse = 0;
        float3 lightmapForSpecOcclusion = 0;
        float3 lightmapColor = 0;
        float3 lightmapSpecular = 0;
        float3 realtimeColor = 0;
        #ifdef UNITY_PASS_FORWARDBASE

            #if UNITY_SHOULD_SAMPLE_SH && !defined(_VRCLV) // VRC LightVolumes replaces SH9
                ambientDiffuse += ShadeSH9(half4(d.normal, 1));
                lightmapForSpecOcclusion += ambientDiffuse;
                ambientDiffuse *= occlusion;
            #endif

            float4 lightmapUV = 0;
            #if defined(LIGHTMAP_ON)
                // Static lightmaps
                lightmapUV.xy = i.uvs01.zw* unity_LightmapST.xy + unity_LightmapST.zw;
                lightmapUV.zw = 0;

                float3 lightmapColorRaw = DecodeLightmap(UNITY_SAMPLE_TEX2D(unity_Lightmap, lightmapUV.xy));
                lightmapColor = lightmapColorRaw;
                float3 backLightmapColor = lightmapColor;

                #ifdef DIRLIGHTMAP_COMBINED
                    fixed4 bakedDir = UNITY_SAMPLE_TEX2D_SAMPLER(unity_LightmapInd, unity_Lightmap, lightmapUV.xy);
                    lightmapColor = DecodeDirectionalLightmap(lightmapColor, bakedDir, d.normal);

                    // Bakery Mono SH
                    #ifdef _BAKERY_MONOSH
                        float3 dominantDir = bakedDir.xyz;
                        float3 L0 = lightmapColorRaw.xyz;
                        float3 nL1 = bakedDir.xyz * 2 - 1;
                        lightmapColor = max(L0 * (1 + 2 * dot(nL1, d.normal)), 0);
                        //#ifdef _LIGHTMAPSPECULAR
                            float focus = saturate(length(nL1));
                            half3 halfDir = Unity_SafeNormalize(normalize(nL1) - (-d.viewDir));
                            half nh = saturate(dot(d.normal, halfDir));
                            half spec = GGXTerm(nh, roughness*roughness);
                            lightmapSpecular = max(spec * L0 * (1 + 2 * dot(nL1, nL1)), 0) * f0;
                        //#endif
                    #endif
                #endif
                ambientDiffuse += lightmapColor;

            #endif
            
            #ifdef DYNAMICLIGHTMAP_ON
                // Dynamic lightmaps (enlighten?)
                lightmapUV.zw = i.uvs23.xy * unity_DynamicLightmapST.xy + unity_DynamicLightmapST.zw;
                fixed4 realtimeColorTex = UNITY_SAMPLE_TEX2D(unity_DynamicLightmap, lightmapUV.zw);
                realtimeColor = DecodeRealtimeLightmap (realtimeColorTex);

                #ifdef DIRLIGHTMAP_COMBINED
                    half4 realtimeDirTex = UNITY_SAMPLE_TEX2D_SAMPLER(unity_DynamicDirectionality, unity_DynamicLightmap, lightmapUV.zw);
                    ambientDiffuse += DecodeDirectionalLightmap(realtimeColor, realtimeDirTex, d.normal);
                #else
                    ambientDiffuse += realtimeColor;
                #endif
            #endif

            // VRC Light volume
            #if defined(_VRCLV)
                float3 lvL0, lvL1r, lvL1g, lvL1b;
                float3 lvSpecular = 0;
                float smoothness = 1 - roughness;
                #if defined(LIGHTMAP_ON) || defined(DYNAMICLIGHTMAP_ON)
                    LightVolumeAdditiveSHSpecular(d.worldPos, lvL0, lvL1r, lvL1g, lvL1b, lvSpecular, f0, smoothness, d.normal, d.viewDir);
                #else
                    LightVolumeSHSpecular(d.worldPos, lvL0, lvL1r, lvL1g, lvL1b, lvSpecular, f0, smoothness, d.normal, d.viewDir);
                #endif

                float3 lvDiffuse = max(LightVolumeEvaluate(d.normal, lvL0, lvL1r, lvL1g, lvL1b), 0);
                ambientDiffuse += lvDiffuse;
                lightmapForSpecOcclusion += lvDiffuse;
                lightmapSpecular += lvSpecular;
            #endif

            ambientDiffuse *= 1.0 - metallic;
            ambientDiffuse *= substrate_color * occlusion;
            surfaceRadiance += ambientDiffuse;
        #endif

        //  Specular
        float3 specular = ShadeSpecular(dots, roughness, f0) * directLight.color;
        float lightmap_specular_occlusion = 1;
        float3 environmentSpecularLight = 0;
        #ifdef UNITY_PASS_FORWARDBASE
            #if defined(LIGHTMAP_ON)
                lightmapForSpecOcclusion += lightmapColor;
            #endif

            specular += lightmapSpecular * occlusion;

            #ifdef DYNAMICLIGHTMAP_ON
                lightmapForSpecOcclusion += realtimeColor;
            #endif
            
            lightmap_specular_occlusion = SpecularOcclusionMask(lightmapForSpecOcclusion);
            environmentSpecularLight = ShadeEnvironmentSpecular(d, dots, roughness, f0, surfaceRadiance, lightmap_specular_occlusion);
            environmentSpecularLight *= occlusion;
        #endif

        float3 finalColor = diffuseLight + specular;

        #ifdef UNITY_PASS_FORWARDBASE
            float3 originPos = mul(unity_ObjectToWorld, float4(0,0,0,1)).xyz;
            
            //  Emissive Light
            float3 emissiveLight = UNITY_ACCESS_INSTANCED_PROP(Props, _EmissionColor).rgb;

            finalColor += ambientDiffuse + environmentSpecularLight + emissiveLight;
        #endif

        #ifdef UNITY_PASS_FORWARDBASE
            UNITY_BRANCH
            if(_ClearCoat > 0) {
                surfaceData c = d;
                c.normal = i.normal;
                lightingDots dots_c = CalculateLightingDots(c.viewDir, c.normal, directLight.direction);
                float clear_coat_roughness = 0.1;
                float3 clear_coat_spec_light = ShadeSpecular(dots_c, clear_coat_roughness, 0.21) * directLight.color;
                float3 clear_coat_spec_environment = ShadeEnvironmentSpecular(c, dots_c, clear_coat_roughness, 0.21, 0.5, lightmap_specular_occlusion);
                float3 clear_coat = clear_coat_spec_light + clear_coat_spec_environment;
                finalColor = lerp(finalColor, clear_coat, _ClearCoat * 0.5);
            }
        #endif

        UNITY_APPLY_FOG(i.fogCoord, finalColor);
        return float4(finalColor, alpha);
    }
    
    //  Shadow Pass
    struct ShadowVaryings
    {
        V2F_SHADOW_CASTER;
        float2 uv : TEXCOORD0;
        float2 uv7 : TEXCOORD7;
    };

    ShadowVaryings shadowVert(appdata_full_custom v)
    {
        ShadowVaryings o;
        UNITY_SETUP_INSTANCE_ID(v);
        UNITY_INITIALIZE_OUTPUT(ShadowVaryings, o);
        TRANSFER_SHADOW_CASTER_NORMALOFFSET(o)
        o.uv = v.uv;
        o.uv7 = v.uv7;
        return o;
    }

    float4 shadowFrag(ShadowVaryings i) : SV_Target
    {
        SHADOW_CASTER_FRAGMENT(i)
    }
    
    //  Meta Pass
    v2f metaVert(appdata_full_custom v)
    {
        v2f o;
        UNITY_SETUP_INSTANCE_ID(v);
        UNITY_INITIALIZE_OUTPUT(v2f, o);
        UNITY_TRANSFER_INSTANCE_ID(v, o);
        
        o.pos = UnityMetaVertexPosition(v.vertex, v.uv1, v.uv2, unity_LightmapST, unity_DynamicLightmapST);
        o.color = float4(GammaToLinearSpace(v.color.rgb), v.color.a);
        o.normal = UnityObjectToWorldDir(v.normal);
        o.uvs01 = float4(v.uv.xy, v.uv1.xy);
        o.uvs23 = float4(v.uv2.xy, v.uv3.xy);
        o.uvs45 = float4(v.uv4.xy, v.uv5.xy);
        o.uvs67 = float4(v.uv6.xy, v.uv7.xy);
        return o;
    }

    half3 UnityLightmappingAlbedo (half3 diffuse, half3 specular, half smoothness)
    {
        half roughness = SmoothnessToRoughness(smoothness);
        half3 res = diffuse;
        res += specular * roughness * 0.5;
        return res;
    }

    float4 metaFrag(v2f i) : SV_Target
    {
        UnityMetaInput o;
        UNITY_SETUP_INSTANCE_ID(i);
        UNITY_INITIALIZE_OUTPUT(UnityMetaInput, o);

        float3 uvw = GetMainTexCoord(i);
        decalData decalInfo = GetDecalData(i);
        float2 metalRoughOffsets = i.uvs23.zw;

        float4 diffuseColor = SampleDiffuse(uvw, decalInfo, i.color);
        float3 baseColor = saturate(diffuseColor.rgb);

        float metallic, occlusion, roughness;
        SampleMetallicAORoughness(uvw, metalRoughOffsets, metallic, occlusion, roughness);
        float3 specularColor = SpecularColor(baseColor,  metallic);
        specularColor = baseColor;
        o.Albedo = UnityLightmappingAlbedo (baseColor, specularColor, 1 - roughness);
        o.SpecularColor = specularColor;

        return UnityMetaFragment(o);  
    }
#endif
