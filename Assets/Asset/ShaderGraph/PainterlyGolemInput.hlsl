#ifndef PAINTERLY_GOLEM_INPUT_INCLUDED
#define PAINTERLY_GOLEM_INPUT_INCLUDED

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/CommonMaterial.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/SurfaceInput.hlsl"
#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/DebugMipmapStreamingMacros.hlsl"

// SRP Batcher가 동작하려면 모든 패스가 같은 버퍼 구성을 써야 한다
CBUFFER_START(UnityPerMaterial)
float4 _BaseMap_ST;
float4 _BaseMap_TexelSize;
half4 _BaseColor;
half4 _Base;
half4 _cavity_C;
half4 _dirt_C;
half4 _Curvature_C;
half4 _down_leg_C;
half4 _Color_emisive;
half4 _eye_C;
half4 _GrimeColor;
half4 _ShadowTint;
half4 _LightTint;
half4 _EdgeLightColor;
float _cavity;
float _dirt;
float _Curvature;
float _down_leg;
float _Roug;
float _lava;
float _Snow;
float _web;
float _eye;
half _BumpScale;
half _Cutoff;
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

TEXTURE2D(_MaskMap);
TEXTURE2D(_LegMaskMap);
TEXTURE2D(_RoughnessMap);
TEXTURE2D(_LavaMap);
TEXTURE2D(_SnowMap);
TEXTURE2D(_WebMap);
TEXTURE2D(_EyeMap);

#define SAMPLE_GOLEM(map, uv) SAMPLE_TEXTURE2D(map, sampler_BaseMap, uv)

// Stone_Golem_ShaderGraph의 무늬 계산을 그대로 옮긴 것
inline void InitializeStandardLitSurfaceData(float2 uv, out SurfaceData outSurfaceData)
{
    outSurfaceData = (SurfaceData)0;

    half3 mask = SAMPLE_GOLEM(_MaskMap, uv).rgb;
    half3 tint = lerp(_Base.rgb, _cavity_C.rgb, mask.r * _cavity);
    tint = lerp(tint, _dirt_C.rgb, mask.g * _dirt);
    tint = lerp(tint, _Curvature_C.rgb, mask.b * _Curvature);
    tint = lerp(tint, _down_leg_C.rgb, SAMPLE_GOLEM(_LegMaskMap, uv).g * _down_leg);

    half3 lavaMask = SAMPLE_GOLEM(_LavaMap, uv).rgb;
    half3 lavaFlow = SAMPLE_GOLEM(_SnowMap, uv * (0.05 * _Time.y)).rgb;
    half3 lava = (lavaMask + lavaFlow * lavaMask.r) * _lava;
    half3 snow = SAMPLE_GOLEM(_SnowMap, uv).rgb * _Snow;
    half3 web = SAMPLE_GOLEM(_WebMap, uv).rgb * _web;
    half3 eye = SAMPLE_GOLEM(_EyeMap, uv).rgb * _eye * _eye_C.rgb;

    outSurfaceData.albedo = tint * SAMPLE_GOLEM(_BaseMap, uv).rgb;
    outSurfaceData.smoothness = SAMPLE_GOLEM(_RoughnessMap, uv).g * _Roug;
    outSurfaceData.normalTS = SampleNormal(uv, TEXTURE2D_ARGS(_BumpMap, sampler_BumpMap), _BumpScale);
    outSurfaceData.emission = (lava + snow + web) * _Color_emisive.rgb + eye;
    outSurfaceData.occlusion = 1.0;
    outSurfaceData.alpha = 1.0;
}

#endif
