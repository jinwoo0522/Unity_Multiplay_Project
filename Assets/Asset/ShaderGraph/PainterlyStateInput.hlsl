#ifndef PAINTERLY_STATE_INPUT_INCLUDED
#define PAINTERLY_STATE_INPUT_INCLUDED

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/CommonMaterial.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/SurfaceInput.hlsl"
#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/DebugMipmapStreamingMacros.hlsl"

// SRP Batcher가 동작하려면 모든 패스가 같은 버퍼 구성을 써야 한다
CBUFFER_START(UnityPerMaterial)
float4 _BaseMap_ST;
float4 _BaseMap_TexelSize;
half4 _BaseColor;
half4 _CenterColor;
half4 _RimColor;
half4 _EdgeColor;
half4 _GrimeColor;
half4 _ShadowTint;
half4 _LightTint;
half4 _EdgeLightColor;
float _RimPower;
float _NoiseScale;
float _DissolveHeight;
float _EdgeWidth;
half _Surface;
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

TEXTURE2D(_DissolveTexture);    SAMPLER(sampler_DissolveTexture);

half4 SampleDissolve(float2 uv)
{
    return half4(1.0, 1.0, 1.0, SAMPLE_TEXTURE2D(_DissolveTexture, sampler_DissolveTexture, uv).r * _NoiseScale);
}

// URP의 그림자·깊이 패스도 같은 모양으로 녹도록, 알파와 기준값을 디졸브 값으로 바꿔치기한다
#define SampleAlbedoAlpha(uv, map) SampleDissolve(uv)
#define _Cutoff _DissolveHeight

// PainterlyLitForward가 노멀을 구한 뒤 가장자리 빛을 더한다
#define PAINTERLY_RIM_EMISSION

inline void InitializeStandardLitSurfaceData(float2 uv, out SurfaceData outSurfaceData)
{
    outSurfaceData = (SurfaceData)0;
    outSurfaceData.albedo = _CenterColor.rgb;
    outSurfaceData.smoothness = 0.5;
    outSurfaceData.normalTS = half3(0.0, 0.0, 1.0);
    outSurfaceData.occlusion = 1.0;
    outSurfaceData.alpha = 1.0;

#ifdef _ALPHATEST_ON
    float dissolve = SampleDissolve(uv).a;
    clip(dissolve - _DissolveHeight);
    outSurfaceData.emission = saturate(1.0 - (dissolve - _DissolveHeight) / _EdgeWidth) * _EdgeColor.rgb;
#endif
}

#endif
