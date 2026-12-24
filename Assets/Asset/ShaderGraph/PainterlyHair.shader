// 머리카락용 회화풍 셰이더 — UV 붓 결 대신 머릿결 하이라이트를 쓰고 나머지 조명은 PainterlyLit과 공유한다
Shader "Custom/PainterlyHair"
{
    Properties
    {
        [Header(Hair)]
        [MainTexture] _BaseMap("Base Map", 2D) = "white" {}
        [MainColor] _BaseColor("Color", Color) = (1, 1, 1, 1)
        _StrandContrast("Strand Contrast", Range(1, 3)) = 1.4
        _LightWrap("Light Softness", Range(0, 1)) = 0.35
        _HighlightStrength("Highlight Strength", Range(0, 2)) = 0.35
        _HighlightSharpness("Highlight Sharpness", Range(4, 128)) = 40
        _HighlightShift("Highlight Shift", Range(-0.5, 0.5)) = 0.1

        [Header(Painterly)]
        _ToneSteps("Tone Steps", Range(3, 16)) = 8
        _PosterizeStrength("Posterize Strength", Range(0, 1)) = 0.35
        [HideInInspector] [NoScaleOffset] _BrushMap("Brush Stroke", 2D) = "linearGrey" {}
        _ShadowTint("Shadow Tint", Color) = (0.62, 0.5, 0.95, 1)
        _LightTint("Light Tint", Color) = (1, 0.9, 0.74, 1)
        _TintStrength("Tint Strength", Range(0, 1)) = 0.35
        _EdgeLightColor("Edge Light Color", Color) = (0.6, 0.62, 1, 1)
        _EdgeLightStrength("Edge Light Strength", Range(0, 1)) = 0
        [HideInInspector] _PaintThickness("Paint Thickness (mm)", Range(0, 20)) = 0

        // 공용 조명 코드가 참조하지만 UV 붓 결을 쓰지 않으므로 0으로 둔다
        [HideInInspector] _EdgeRoughness("Edge Roughness", Float) = 0
        [HideInInspector] _BrushTint("Brush Tint", Float) = 0
        [HideInInspector] _BrushScale("Brush Scale", Float) = 1
        [HideInInspector] _BrushUseUV("Brush Follows UV", Float) = 1
        [HideInInspector] _GrimeColor("Grime Color", Color) = (1, 1, 1, 1)
        [HideInInspector] _GrimeStrength("Grime Strength", Float) = 0
        [HideInInspector] _Dullness("Dullness", Float) = 0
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

            #include "PainterlyHairInput.hlsl"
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

            #include "PainterlyHairInput.hlsl"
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

            #include "PainterlyHairInput.hlsl"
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
            #pragma multi_compile _ LOD_FADE_CROSSFADE
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/RenderingLayers.hlsl"
            #pragma multi_compile_instancing

            #include "PainterlyHairInput.hlsl"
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

            #include "PainterlyHairInput.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/Shaders/LitMetaPass.hlsl"
            ENDHLSL
        }
    }

    FallBack "Hidden/Universal Render Pipeline/FallbackError"
}
