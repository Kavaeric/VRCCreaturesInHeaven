Shader "Hiyu/Hiyu PBR"
{
    Properties
    {
        [Enum(UnityEngine.Rendering.BlendMode)] _SrcBlend ("Src Blend", Float) = 1
        [Enum(UnityEngine.Rendering.BlendMode)] _DstBlend ("Dst Blend", Float) = 0
        _SrcFileNumberOfColumns ("Source Image Columns", Integer) = 8
        _DecalSrcFileNumberOfColumns ("Decal Image Columns", Integer) = 8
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
        
        [Toggle(_BAKERY_MONOSH)] _BAKERY_MONOSH ("_BAKERY_MONOSH", Range(0, 1)) = 0
        [Toggle(_VRCLV)] _VRCLV ("VRC Light Volumes", Int) = 0
    }
    SubShader
    {
        CGINCLUDE

        #pragma shader_feature_local _BAKERY_MONOSH
        #pragma shader_feature_local _VRCLV

        #include "UnityCG.cginc"
        #include "AutoLight.cginc"
        #include "UnityLightingCommon.cginc"
        #include "UnityMetaPass.cginc"
        #include "UnityStandardBRDF.cginc"
#if defined(_VRCLV)
        #include "Packages/red.sim.lightvolumes/Shaders/LightVolumes.cginc"
#endif
        #include "HiyuIncludes.cginc"
        #include "HiyuSurface.cginc"
        #include "HiyuStandard.cginc"

        #pragma multi_compile_instancing
        
        #pragma target 3.5
        ENDCG

        Pass {
            Name "ForwardBase"
            Tags { "RenderType"="TransparentCutout" "Queue"="AlphaTest" "LightMode"="ForwardBase" }
            Blend [_SrcBlend] [_DstBlend]
            Cull Back
            ZWrite On
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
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
            #pragma fragment frag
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
            #pragma fragment shadowFrag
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
