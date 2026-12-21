#ifndef HIYU_COMMON
    #define HIYU_COMMON

    #include "UnityStandardConfig.cginc"
    #include "UnityCG.cginc"
    
    UNITY_DECLARE_TEX2DARRAY(_MainTex);
    UNITY_DECLARE_TEX2DARRAY(_MetallicAORoughnessArray);
    UNITY_DECLARE_TEX2DARRAY(_DecalArray);
    
    UNITY_INSTANCING_BUFFER_START(Props)
    UNITY_DEFINE_INSTANCED_PROP(float4, _Color)
    UNITY_DEFINE_INSTANCED_PROP(float4, _EmissionColor)
    UNITY_DEFINE_INSTANCED_PROP(float, _AlwaysEmissive)
    UNITY_DEFINE_INSTANCED_PROP(float, _IndexBias)
    UNITY_DEFINE_INSTANCED_PROP(float, _MetallicOffset)
    UNITY_DEFINE_INSTANCED_PROP(float, _RoughnessOffset)
    UNITY_INSTANCING_BUFFER_END(Props)

    float   _Metallic;
    float   _SpecularOcclusion;
    float   _ClearCoat;

    // Surface data
    struct surfaceData {
        float3 worldPos;
        float3 normal;
        float3 viewDir;
        float4 tangent;
    };

    struct light {
        float3 direction;
        float3 color;
    };

    // Spherical lights
    float GetRadiusTan(float distance, float radius) {
        if (radius <= 0)
        return 0;

        float radiusSin = radius / max(distance, radius);
        return radiusSin * rsqrt(max(1 - radiusSin * radiusSin, 1e-8));
    }

    // Angle from the light center to its edge
    float GetRadiusTan(float maxViewingAngleRadians) {
        float radiusSin, radiusCos;
        sincos(clamp(maxViewingAngleRadians, 0, UNITY_PI * 0.5), radiusSin, radiusCos);
        return radiusSin / max(radiusCos, 1e-4);
    }

    // Giliam de Carpentier, Decima Engine: Advances in Lighting and AA, SIGGRAPH 2017
    float GetNdotHSquared(float radiusTan, float NdotL, float NdotV, float VdotL) {
        // radiusCos can be precalculated if radiusTan is a directional light
        float radiusCos = rsqrt(1.0 + radiusTan * radiusTan);

        // Early out if R falls within the disc
        float RdotL = 2.0 * NdotL * NdotV - VdotL;
        if (RdotL >= radiusCos)
        return 1.0;

        float rOverLengthT = radiusCos * radiusTan * rsqrt(1.0 - RdotL * RdotL);
        float NdotTr = rOverLengthT * (NdotV - RdotL * NdotL);
        float VdotTr = rOverLengthT * (2.0 * NdotV * NdotV - 1.0 - RdotL * VdotL);

        // Calculate dot(cross(N, L), V). This could already be calculated and available.
        float triple = sqrt(saturate(1.0 - NdotL * NdotL - NdotV * NdotV - VdotL * VdotL + 2.0 * NdotL * NdotV * VdotL));

        // Do one Newton iteration to improve the bent light vector
        float NdotBr = rOverLengthT * triple, VdotBr = rOverLengthT * (2.0 * triple * NdotV);
        float NdotLVTr = NdotL * radiusCos + NdotV + NdotTr, VdotLVTr = VdotL * radiusCos + 1.0 + VdotTr;
        float p = NdotBr * VdotLVTr, q = NdotLVTr * VdotLVTr, s = VdotBr * NdotLVTr;
        float xNum = q * (-0.5 * p + 0.25 * VdotBr * NdotLVTr);
        float xDenom = p * p + s * ((s - 2.0 * p)) + NdotLVTr * ((NdotL * radiusCos + NdotV) * VdotLVTr * VdotLVTr +
        q * (-0.5 * (VdotLVTr + VdotL * radiusCos) - 0.5));
        float twoX1 = 2.0 * xNum / (xDenom * xDenom + xNum * xNum);
        float sinTheta = twoX1 * xDenom;
        float cosTheta = 1.0 - twoX1 * xNum;
        NdotTr = cosTheta * NdotTr + sinTheta * NdotBr; // use new T to update NoTr
        VdotTr = cosTheta * VdotTr + sinTheta * VdotBr; // use new T to update VoTr

        // Calculate (N.H)^2 based on the bent light vector
        float newNdotL = NdotL * radiusCos + NdotTr;
        float newVdotL = VdotL * radiusCos + VdotTr;
        float NdotH = NdotV + newNdotL;
        float HdotH = 2.0 * newVdotL + 2.0;
        return max(0.0, NdotH * NdotH / HdotH);
    }

    // Lighting angles
    struct lightingDots {
        float NdotL;
        float NdotV;
        float NdotH;
        float VdotH;
        float LdotH;
        float VdotL;
    };

    lightingDots CalculateLightingDots(float3 viewDirection, float3 normal, float3 lightDirection, float lightAngle = 0.005) {
        lightingDots dots;
        float3 halfVector = viewDirection + lightDirection;
        float3 h = halfVector * rsqrt(max(dot(halfVector, halfVector), 0.00000001));
        float NdotL = dot(normal, lightDirection);
        float NdotV = dot(normal, viewDirection);

        dots.NdotL = saturate(NdotL);
        dots.NdotV = saturate(NdotV);
        dots.NdotH = saturate(dot(normal, h));
        dots.VdotH = saturate(dot(viewDirection, h));
        dots.LdotH = saturate(dot(lightDirection, h));
        dots.VdotL = dot(viewDirection, lightDirection);

        if (lightAngle > 0)
        dots.NdotH = sqrt(GetNdotHSquared(GetRadiusTan(lightAngle), NdotL, NdotV, dots.VdotL));

        return dots;
    }

    // Fresnel
    float FresnelSchlick(float cosTheta) {
        float x = 1 - saturate(cosTheta);
        float x2 = x * x;
        return x2 * x2 * x;
    }

    float3 FresnelSchlick(float cosTheta, float3 f0) {
        return f0 + (1 - f0) * FresnelSchlick(cosTheta);
    }

    // GGX distribution
    // Isotropic Trowbridge-Reitz D with positive slope alpha
    float DistributionGGX(float NdotH, float alpha) {
        float normalCosine = saturate(NdotH);
        float alphaSquared = alpha * alpha;
        float denominator = (1 - normalCosine * normalCosine) + normalCosine * normalCosine * alphaSquared;

        return alphaSquared / (UNITY_PI * denominator * denominator);
    }

    // PBRT correlated Smith visibility G / (4 NdotV NdotL), with positive slope alpha
    float GSFSmithGGXCorrelatedFast(float alpha, float NdotV, float NdotL) {
        if (NdotV <= 0 || NdotL <= 0) return 0;
        float alphaSquared = alpha * alpha;
        float viewCosine = saturate(NdotV);
        float lightCosine = saturate(NdotL);
        float lambdaV = lightCosine * sqrt(viewCosine * viewCosine * (1 - alphaSquared) + alphaSquared);
        float lambdaL = viewCosine * sqrt(lightCosine * lightCosine * (1 - alphaSquared) + alphaSquared);

        return 0.5 / (lambdaV + lambdaL);
    }

    // Fast GGX and Schlick lighting adapter
    // Square roughness for GGX and multiply by pi for Unity light units
    float3 ShadeSpecular(lightingDots dots, float roughness, float3 f0) {
        if (dots.NdotL <= 0 || dots.NdotV <= 0)
        return 0;

        float alpha = max(saturate(roughness) * saturate(roughness), 0.0025);
        float distribution = DistributionGGX(dots.NdotH, alpha);
        float visibility = GSFSmithGGXCorrelatedFast(alpha, dots.NdotV, dots.NdotL);
        float3 fresnel = FresnelSchlick(dots.LdotH, saturate(f0));

        return distribution * visibility * fresnel * (UNITY_PI * dots.NdotL);
    }

    // Normalization
    float3 SafeNormalize(float3 value, float3 fallback) {
        float lengthSquared = dot(value, value);
        if (!(lengthSquared > 1e-12 && lengthSquared < 1e30))
        return fallback;

        return value * rsqrt(lengthSquared);
    }

    // Reflection probes
    float3 BoxProjection(float3 direction, float3 position,
    float4 cubemapPosition, float4 boxMin, float4 boxMax) {
        direction = SafeNormalize(direction, float3(0, 0, 1));
        #if defined(UNITY_SPECCUBE_BOX_PROJECTION)
            UNITY_BRANCH
            if (cubemapPosition.w > 0) {
                float3 safeDirection = (direction < 0 ? -1 : 1) * max(abs(direction), 1e-6);
                float3 factors = ((direction > 0 ? boxMax.xyz : boxMin.xyz) - position) / safeDirection;
                factors = abs(direction) > 1e-6 ? factors : 1e20;
                float scalar = min(min(factors.x, factors.y), factors.z);
                if (scalar >= 0 && scalar < 1e19)
                direction = SafeNormalize(direction * scalar + (position - cubemapPosition.xyz), direction);
            }
        #endif

        return direction;
    }

    float3 SampleEnvironment(float3 worldPos, float3 normal, float mip) {
        float3 uvw = BoxProjection(
        normal, worldPos, unity_SpecCube0_ProbePosition,
        unity_SpecCube0_BoxMin, unity_SpecCube0_BoxMax);
        float4 encodedColor = UNITY_SAMPLE_TEXCUBE_LOD(
        unity_SpecCube0, uvw, mip);

        float3 color = DecodeHDR(encodedColor, unity_SpecCube0_HDR);

        #if defined(UNITY_SPECCUBE_BLENDING)
            float blend = unity_SpecCube0_BoxMin.w;

            if (blend < 0.99999) {
                uvw = BoxProjection(
                normal, worldPos,
                unity_SpecCube1_ProbePosition,
                unity_SpecCube1_BoxMin, unity_SpecCube1_BoxMax);
                float4 encodedSample = UNITY_SAMPLE_TEXCUBE_SAMPLER_LOD(
                unity_SpecCube1, unity_SpecCube0, uvw, mip);
                float3 sample = DecodeHDR(encodedSample, unity_SpecCube1_HDR);
                color = lerp(sample, color, blend);
            }
        #endif

        return color;
    }

    // Environment BRDF
    half3 EnvBRDFApprox(half3 specularColor, half roughness, half NdotV) {
        const half4 c0 = {-1, -0.0275, -0.572, 0.022};
        const half4 c1 = {1, 0.0425, 1.04, -0.04};
        half4 r = roughness * c0 + c1;
        half a004 = min(r.x * r.x, exp2(-9.28 * saturate(NdotV))) * r.x + r.y;
        half2 AB = half2(-1.04, 1.04) * a004 + r.zw;

        return saturate(specularColor * AB.x + AB.y);
    }

    // Environment specular
    float3 ShadeEnvironmentSpecular(surfaceData d, lightingDots dots, float roughness, float3 f0,
    float3 surfaceRadiance, float probeVisibility = 1,
    float3 brdfWeight = float3(-1, -1, -1)) {
        float perceptualRoughness = saturate(roughness);
        float environmentLodLevel = perceptualRoughness * (1.7 - 0.7 * perceptualRoughness) * UNITY_SPECCUBE_LOD_STEPS;
        float3 reflections = SampleEnvironment(d.worldPos, reflect(-d.viewDir, d.normal), environmentLodLevel) * probeVisibility;

        if (brdfWeight.x < 0)
        brdfWeight = EnvBRDFApprox(saturate(f0), perceptualRoughness, dots.NdotV);
        return reflections * brdfWeight;
    }

    sampler2D _OcclusionTex;
    float   _OcclusionStrength;
    float   _Roughness;

    //  Get metallic, ao, and roughness from textures & offsets
    void SampleMetallicAORoughness(float3 uvw, float2 offsets, out float metallic, out float occlusion, out float roughness) {
        float3 tex = UNITY_SAMPLE_TEX2DARRAY(_MetallicAORoughnessArray, uvw);
        float metallicOffset2 = UNITY_ACCESS_INSTANCED_PROP(Props, _MetallicOffset);
        float roughnessOffset2 = UNITY_ACCESS_INSTANCED_PROP(Props, _RoughnessOffset);

        metallic = saturate((tex.r + offsets.x + metallicOffset2) * _Metallic);
        roughness = lerp(saturate((tex.b + offsets.y + roughnessOffset2) * _Roughness), 1, 0.05);
        occlusion = lerp(1, tex.g, _OcclusionStrength);
    }

    float3 SpecularColor(float3 substrate_color, float metallic) {
        return lerp(0.21, substrate_color, saturate(metallic));
    }

    float Desaturate(float3 image) {
        return saturate(dot(image, float3(0.2126, 0.7152, 0.0722)));
    }

    float SpecularOcclusionMask(float3 lightmap) {
        float mask = Desaturate(lightmap) * 9.0;
        return lerp(1, saturate(mask * mask), _SpecularOcclusion);
    }

#endif