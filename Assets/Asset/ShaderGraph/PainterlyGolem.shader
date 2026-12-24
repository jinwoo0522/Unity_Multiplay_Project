// 골렘 몸체용 회화풍 셰이더 — 무늬는 Stone_Golem_ShaderGraph와 같고 조명은 PainterlyLit과 공유한다
Shader "Custom/PainterlyGolem"
{
    Properties
    {
        [Header(Painterly)]
        _ToneSteps("Tone Steps", Range(3, 16)) = 8
        _PosterizeStrength("Posterize Strength", Range(0, 1)) = 0.75
        [NoScaleOffset] _BrushMap("Brush Stroke", 2D) = "linearGrey" {}
        _ShadowTint("Shadow Tint", Color) = (0.62, 0.5, 0.95, 1)
        _LightTint("Light Tint", Color) = (1, 0.9, 0.74, 1)
        _TintStrength("Tint Strength", Range(0, 1)) = 0.35
        _EdgeLightColor("Edge Light Color", Color) = (0.6, 0.62, 1, 1)
        _EdgeLightStrength("Edge Light Strength", Range(0, 1)) = 0
        _PaintThickness("Paint Thickness (mm)", Range(0, 20)) = 0
        _EdgeRoughness("Edge Roughness", Range(0, 1)) = 0.5
        _BrushTint("Brush Tint", Range(0, 1)) = 0.3
        _BrushScale("Brush Scale", Float) = 3
        [Toggle] _BrushUseUV("Brush Follows UV (Moving Object)", Float) = 0
        _GrimeColor("Grime Color", Color) = (0.45, 0.4, 0.34, 1)
        _GrimeStrength("Grime Strength", Range(0, 1)) = 0.4
        _Dullness("Dullness", Range(0, 1)) = 0.4

        [Header(Stone)]
        [MainTexture][NoScaleOffset] _BaseMap("Base Color", 2D) = "white" {}
        [NoScaleOffset][Normal] _BumpMap("Normal Map", 2D) = "bump" {}
        _BumpScale("Normal Scale", Float) = 1
        [NoScaleOffset] _RoughnessMap("Roughness (G)", 2D) = "white" {}
        [NoScaleOffset] _MaskMap("Cavity, Dirt, Curvature (RGB)", 2D) = "black" {}
        [NoScaleOffset] _LegMaskMap("Lower Leg (G)", 2D) = "black" {}
        _Base("Base", Color) = (0, 0, 0, 0)
        _cavity("Cavity", Float) = 0
        _cavity_C("Cavity Color", Color) = (0, 0, 0, 0)
        _dirt("Dirt", Float) = 0
        _dirt_C("Dirt Color", Color) = (0, 0, 0, 0)
        _Curvature("Curvature", Float) = 0
        _Curvature_C("Curvature Color", Color) = (0, 0, 0, 0)
        _down_leg("Lower Leg", Float) = 0
        _down_leg_C("Lower Leg Color", Color) = (0, 0, 0, 0)
        _Roug("Smoothness", Float) = 0

        [Header(Glow)]
        [NoScaleOffset] _LavaMap("Lava", 2D) = "black" {}
        [NoScaleOffset] _SnowMap("Snow and Lava Flow", 2D) = "black" {}
        [NoScaleOffset] _WebMap("Web", 2D) = "black" {}
        [NoScaleOffset] _EyeMap("Eye", 2D) = "black" {}
        _Color_emisive("Glow Color", Color) = (0, 0, 0, 0)
        _lava("Lava Strength", Float) = 0
        _Snow("Snow Strength", Float) = 0
        _web("Web Strength", Float) = 0
        _eye("Eye Strength", Float) = 0
        _eye_C("Eye Color", Color) = (0, 0, 0, 0)

        // URP 공용 패스가 참조하는 값
        [HideInInspector] _BaseColor("Color", Color) = (1, 1, 1, 1)
        [HideInInspector] _Cutoff("Alpha Cutoff", Float) = 0.5
        [HideInInspector] _Surface("__surface", Float) = 0
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Opaque"
            "RenderPipeline" = "UniversalPipeline"
            "UniversalMaterialType" = "Lit"
            "IgnoreProjector" = "True"
        }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            ZWrite On
            Cull Back

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex LitPassVertex
            #pragma fragment PainterlyFragment

            #define _NORMALMAP 1

            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile _ EVALUATE_SH_MIXED EVALUATE_SH_VERTEX
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BLENDING
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BOX_PROJECTION
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_ATLAS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile _ _LIGHT_LAYERS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP

            #pragma multi_compile _ LIGHTMAP_SHADOW_MIXING
            #pragma multi_compile _ SHADOWS_SHADOWMASK
            #pragma multi_compile _ DIRLIGHTMAP_COMBINED
            #pragma multi_compile _ LIGHTMAP_ON
            #pragma multi_compile_fragment _ LIGHTMAP_BICUBIC_SAMPLING
            #pragma multi_compile _ USE_LEGACY_LIGHTMAPS
            #pragma multi_compile _ LOD_FADE_CROSSFADE
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Fog.hlsl"
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/ProbeVolumeVariants.hlsl"

            #pragma multi_compile_instancing
            #pragma instancing_options renderinglayer

            #include "PainterlyGolemInput.hlsl"
            #include "PainterlyLitForward.hlsl"
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ZWrite On
            ZTest LEqual
            ColorMask 0
            Cull Back

            HLSLPROGRAM
            #pragma vertex ShadowPassVertex
            #pragma fragment ShadowPassFragment
            #pragma multi_compile _ LOD_FADE_CROSSFADE
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #pragma multi_compile_instancing

            #include "PainterlyGolemInput.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/Shaders/ShadowCasterPass.hlsl"
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On
            ColorMask R
            Cull Back

            HLSLPROGRAM
            #pragma vertex DepthOnlyVertex
            #pragma fragment DepthOnlyFragment
            #pragma multi_compile _ LOD_FADE_CROSSFADE
            #pragma multi_compile_instancing

            #include "PainterlyGolemInput.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/Shaders/DepthOnlyPass.hlsl"
            ENDHLSL
        }

        // SSAO가 읽는 노멀 텍스처를 그린다
        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }
            ZWrite On
            Cull Back

            HLSLPROGRAM
            #pragma vertex DepthNormalsVertex
            #pragma fragment DepthNormalsFragment
            #define _NORMALMAP 1
            #pragma multi_compile _ LOD_FADE_CROSSFADE
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/RenderingLayers.hlsl"
            #pragma multi_compile_instancing

            #include "PainterlyGolemInput.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/Shaders/LitDepthNormalsPass.hlsl"
            ENDHLSL
        }

        // 라이트맵을 구울 때만 쓴다
        Pass
        {
            Name "Meta"
            Tags { "LightMode" = "Meta" }
            Cull Off

            HLSLPROGRAM
            #pragma vertex UniversalVertexMeta
            #pragma fragment UniversalFragmentMetaLit
            #pragma shader_feature EDITOR_VISUALIZATION

            #include "PainterlyGolemInput.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/Shaders/LitMetaPass.hlsl"
            ENDHLSL
        }
    }

    FallBack "Hidden/Universal Render Pipeline/FallbackError"
}
