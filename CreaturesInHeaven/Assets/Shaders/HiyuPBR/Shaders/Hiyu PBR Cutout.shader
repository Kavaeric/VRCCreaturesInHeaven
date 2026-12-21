Shader "Hiyu/Hiyu PBR (Cutout)"
{
    Properties
    {
        [Enum(UnityEngine.Rendering.BlendMode)] _SrcBlend ("Src Blend", Float) = 1
        [Enum(UnityEngine.Rendering.BlendMode)] _DstBlend ("Dst Blend", Float) = 0
        _SrcFileNumberOfColumns ("Source Image Columns", Integer) = 8
        _DecalSrcFileNumberOfColumns ("Decal Image Columns", Integer) = 8
        _Cutoff ("Mask Clip Value", Range(0, 1)) = 0.5
        [Space]
        _Color ("Diffuse Tint", Color) = (1, 1, 1, 1)
        [SingleLineTexture] _MainTex ("Diffuse Array", 2DArray) = "" {}
        [SingleLineTexture] _NormalMap0 ("Normal Map Array", 2DArray) = "" {}
        [SingleLineTexture] _MetallicAORoughnessArray ("Metallic AO Roughness Array", 2DArray) = "" {}
        [SingleLineTexture] _DecalArray ("Decal Array", 2DArray) = "" {}
        _IndexBias ("Array Index Bias", Integer) = 0
        [Space]
        _NormalStrength0 ("Normal Strength", Float) = 1
        _Metallic ("Metallic", Range(0, 1)) = 0
        _Roughness ("Roughness", Range(0, 1)) = 0.5
        _OcclusionStrength ("Ambient Occlusion Strength", Range(0, 1)) = 1.0
        _SpecularOcclusion ("Specular Occlusion from Lightmap", Range(0, 1)) = 1.0
        _ClearCoat ("Clear Coat", Range(0, 1)) = 0
    }
    SubShader
    {
        CGINCLUDE
        #include "UnityCG.cginc"
        #include "AutoLight.cginc"
        #include "UnityLightingCommon.cginc"
        #include "UnityMetaPass.cginc"
        #include "UnityStandardBRDF.cginc"
        #include "HiyuIncludes.cginc"
        #include "HiyuSurface.cginc"
        #include "HiyuStandard.cginc"
        #pragma multi_compile_instancing
        #pragma target 3.5

        float _Cutoff;
        fixed4 frag_cutout(v2f i) : SV_Target {
            float4 color = frag(i);
            clip(color.a - _Cutoff);
            return color;
        }
        float4 shadowFrag_cutout(ShadowVaryings i) : SV_Target {
            float2 indexCoord = floor(i.uv7);
            float indexBias = UNITY_ACCESS_INSTANCED_PROP(Props, _IndexBias);
            int index = indexCoord.x + indexCoord.y * 8 + indexBias;
            float3 uvw = float3(i.uv, index);
            RotateUVs(uvw, 120);

            float alpha = UNITY_SAMPLE_TEX2DARRAY(_MainTex, uvw).a;
            clip(alpha - _Cutoff);
            SHADOW_CASTER_FRAGMENT(i)
        }
        ENDCG

        Pass {
            Name "ForwardBase"
            Tags { "RenderType"="TransparentCutout" "Queue"="AlphaTest" "LightMode"="ForwardBase" }
            Blend [_SrcBlend] [_DstBlend]
            Cull Back
            ZWrite On
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag_cutout
            #pragma multi_compile_fwdbase
            #pragma multi_compile_fog
            ENDCG
        }
        Pass {
            Name "ForwardAdd"
            Tags { "RenderType"="TransparentCutout" "Queue"="AlphaTest" "LightMode"="ForwardAdd"}
            Blend [_SrcBlend] One
            Cull Back
            ZWrite Off

            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag_cutout
            #pragma multi_compile_fwdadd_fullshadows
            #pragma multi_compile_fog
            ENDCG
        }
        Pass {
            Name "Shadow"
            Tags { "LightMode" = "ShadowCaster" }
            Cull Back
            ZWrite On
            CGPROGRAM
            #pragma vertex shadowVert
            #pragma fragment shadowFrag_cutout
            #pragma multi_compile_shadowcaster
            ENDCG
        }
        Pass {
            Name "Meta"
            Tags { "LightMode" = "Meta" }
            Cull Off
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex metaVert
            #pragma fragment metaFrag
            ENDCG
        }
    }
}
