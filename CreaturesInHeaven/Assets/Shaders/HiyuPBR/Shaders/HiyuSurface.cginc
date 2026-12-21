#ifndef HIYU_SURFACE_INCLUDED
    #define HIYU_SURFACE_INCLUDED

    UNITY_DECLARE_TEX2DARRAY(_NormalMap0);
    float   _NormalStrength0;

    // Burley diffuse, Disney 2012
    // https://media.disneyanimation.com/uploads/production/publication_asset/48/asset/s2012_pbs_disney_brdf_notes_v3.pdf
    float BurleyScatter(float cosine) {
        float x = 1 - saturate(cosine);
        float x2 = x * x;
        return x2 * x2 * x;
    }

    float3 BurleyDiffuse(float nv, float nl, float vl, float3 color) {
        float grazing = -0.5 + saturate(_Roughness) * (1 + clamp(vl, -1, 1));
        return color * (1 + grazing * BurleyScatter(nl)) * (1 + grazing * BurleyScatter(nv));
    }

    // Tangent basis
    float3x3 CalculateTBN(float3 normal, float3 tangent, float tangentW) {
        normal = SafeNormalize(normal, float3(0, 0, 1));
        float3 axis = abs(normal.z) < 0.999 ? float3(0, 0, 1) : float3(0, 1, 0);
        float3 fallbackTangent = SafeNormalize(cross(axis, normal), float3(1, 0, 0));
        tangent = SafeNormalize(tangent - normal * dot(normal, tangent), fallbackTangent);
        float3 bitangent = cross(normal, tangent) * (tangentW < 0 ? -1 : 1);

        return float3x3(tangent, bitangent, normal);
    }

    float3 SurfaceNormal(float3 uvw, float3 normal, float4 tangent) {
        float3 baseNormal = SafeNormalize(normal, float3(0, 0, 1));

        float3 result = baseNormal;
        UNITY_BRANCH
        // if (_NormalStrength0 != 0 || _NormalStrength1 != 0) {
            if (_NormalStrength0 != 0) {
                float3 n0 = float3(0, 0, 1);
                UNITY_BRANCH
                if (_NormalStrength0 != 0)
                n0 = UnpackNormalWithScale(UNITY_SAMPLE_TEX2DARRAY(_NormalMap0, float3(uvw)), _NormalStrength0);

                float3x3 tangentToWorld = transpose(CalculateTBN(baseNormal, tangent.xyz, tangent.w));
                float3 mappedNormal = SafeNormalize(n0, float3(0, 0, 1));
                result = SafeNormalize(mul(tangentToWorld, mappedNormal), baseNormal);
            }
            return result;
        }
    #endif