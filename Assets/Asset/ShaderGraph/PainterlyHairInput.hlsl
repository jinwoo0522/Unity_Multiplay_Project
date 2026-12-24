#ifndef PAINTERLY_HAIR_INPUT_INCLUDED
#define PAINTERLY_HAIR_INPUT_INCLUDED

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/CommonMaterial.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/SurfaceInput.hlsl"
#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/DebugMipmapStreamingMacros.hlsl"

// SRP Batcher가 동작하려면 모든 패스가 같은 버퍼 구성을 써야 한다
CBUFFER_START(UnityPerMaterial)
float4 _BaseMap_ST;
float4 _BaseMap_TexelSize;
half4 _BaseColor;
half4 _GrimeColor;
half4 _ShadowTint;
half4 _LightTint;
half4 _EdgeLightColor;
half _Cutoff;
half _Surface;
half _StrandContrast;
half _LightWrap;
half _HighlightStrength;
half _HighlightSharpness;
half _HighlightShift;
half _ToneSteps;
half _PosterizeStrength;
half _EdgeRoughness;
half _BrushTint;
half _GrimeStrength;
half _Dullness;
half _TintStrength;
half _EdgeLightStrength;
float _PaintThickness;
float _BrushScale;
float _BrushUseUV;
UNITY_TEXTURE_STREAMING_DEBUG_VARS;
CBUFFER_END

// PainterlyLitForward의 조명 계산을 머리카락용으로 바꾼다
#define PAINTERLY_HAIR

inline void InitializeStandardLitSurfaceData(float2 uv, out SurfaceData outSurfaceData)
{
    outSurfaceData = (SurfaceData)0;
    half3 albedo = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uv).rgb * _BaseColor.rgb;
    outSurfaceData.albedo = pow(max(albedo, 1e-4), _StrandContrast);
    outSurfaceData.normalTS = half3(0.0, 0.0, 1.0);
    outSurfaceData.occlusion = 1.0;
    outSurfaceData.alpha = 1.0;
}

#endif
