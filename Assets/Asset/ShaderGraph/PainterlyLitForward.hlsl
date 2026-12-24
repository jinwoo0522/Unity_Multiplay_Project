#ifndef PAINTERLY_LIT_FORWARD_INCLUDED
#define PAINTERLY_LIT_FORWARD_INCLUDED

// 버텍스 처리와 InputData 구성은 URP Lit 것을 그대로 쓴다
#include "Packages/com.unity.render-pipelines.universal/Shaders/LitForwardPass.hlsl"

TEXTURE2D(_BrushMap);   SAMPLER(sampler_BrushMap);

// 붓 자국 텍스처 한 장이 덮는 무늬 칸 수의 역수
#define BRUSH_TILE 0.13

float Hash(float2 p)
{
    float3 p3 = frac(float3(p.xyx) * 0.1031);
    p3 += dot(p3, p3.yzx + 33.33);
    return frac((p3.x + p3.y) * p3.z);
}

float ValueNoise(float2 p)
{
    float2 cell = floor(p);
    float2 f = frac(p);
    f = f * f * (3.0 - 2.0 * f);
    return lerp(lerp(Hash(cell), Hash(cell + float2(1, 0)), f.x),
                lerp(Hash(cell + float2(0, 1)), Hash(cell + float2(1, 1)), f.x), f.y);
}

// 움직이는 캐릭터는 UV에, 고정된 맵은 월드 위치에 무늬를 붙인다
float2 GetBrushCoord(float3 positionWS, half3 normalWS, float2 uv)
{
    float3 axis = abs(normalWS);
    float2 world = axis.y > max(axis.x, axis.z) ? positionWS.xz
                 : axis.x > axis.z ? positionWS.zy : positionWS.xy;
    return (_BrushUseUV > 0.5 ? uv : world) * _BrushScale;
}

// 붓 자국 (0 중심). 멀어지면 밉맵이 평균값으로 뭉개져 자글거리지 않는다
float BrushStroke(float2 coord, float2 coordDx, float2 coordDy)
{
    return SAMPLE_TEXTURE2D_GRAD(_BrushMap, sampler_BrushMap, coord * BRUSH_TILE, coordDx * BRUSH_TILE, coordDy * BRUSH_TILE).r - 0.5;
}

// 붓 자국의 높낮이만큼 노멀을 기울여, 빛이 물감 결에 걸리게 한다
half3 PaintNormal(half3 normalWS, float3 positionDx, float3 positionDy, float heightDx, float heightDy)
{
    float3 crossX = cross(positionDy, normalWS);
    float3 crossY = cross(normalWS, positionDx);
    float det = dot(positionDx, crossX);
    float3 slope = sign(det) * (heightDx * crossX + heightDy * crossY) * _PaintThickness * 0.001;
    return normalize(abs(det) * normalWS - slope + normalWS * 1e-12);
}

// 조명의 밝기만 단계로 나누고 색은 유지한다. 어두운 쪽 단계를 촘촘히 해 까맣게 뭉개지지 않게 한다
half3 PosterizeLight(half3 light, float brush)
{
    float luma = max(dot(light, half3(0.2126, 0.7152, 0.0722)), 1e-4);
    float tone = sqrt(luma / (1.0 + luma));

    float level = max(tone * _ToneSteps + brush * _EdgeRoughness * 2.0, 0.0);
    float stepped = min((floor(level) + smoothstep(0.35, 0.65, frac(level))) / _ToneSteps, 0.95);
    float squared = stepped * stepped;
    float newLuma = squared / (1.0 - squared);

    float strength = _PosterizeStrength * (1.0 - smoothstep(0.8, 0.95, tone));
    return light * lerp(1.0, newLuma / luma, strength);
}

#ifdef PAINTERLY_HAIR
// 머리카락 UV는 조각마다 방향이 달라서, 표면을 따라 아래로 흐르는 방향을 머릿결로 본다
half HairSpecular(half3 normalWS, half3 lightDirectionWS, half3 viewDirectionWS)
{
    half3 up = half3(0.0, 1.0, 0.0);
    half3 strand = SafeNormalize(up - normalWS * dot(normalWS, up));
    strand = SafeNormalize(strand + normalWS * _HighlightShift);
    half alongStrand = dot(strand, SafeNormalize(lightDirectionWS + viewDirectionWS));
    return pow(saturate(1.0 - alongStrand * alongStrand), _HighlightSharpness) * smoothstep(-1.0, 0.0, alongStrand);
}
#endif

// 어두운 곳은 그림자 색, 밝은 곳은 빛 색으로 기울인다. 밝기는 그대로 유지한다
half3 TintLight(half3 light)
{
    const half3 lumaWeight = half3(0.2126, 0.7152, 0.0722);
    float luma = dot(light, lumaWeight);
    float tone = sqrt(luma / (1.0 + luma));

    half3 tint = lerp(_ShadowTint.rgb, _LightTint.rgb, smoothstep(0.15, 0.65, tone));
    tint = lerp(half3(1.0, 1.0, 1.0), tint, _TintStrength);
    return light * tint / max(dot(tint, lumaWeight), 1e-3);
}

#ifdef PAINTERLY_BANDS
// 가장 어두운 단계와 가장 밝은 단계의 톤. 완전한 검정이나 흰색으로 날아가지 않게 한다
#define BAND_MIN_TONE 0.2
#define BAND_MAX_TONE 0.9
// 붓 자국 좌표 대비 경계를 휘는 얼룩의 크기
#define BAND_WARP_SCALE 0.7
// 잔 붓 자국이 경계에 주는 영향
#define BAND_BRUSH_INFLUENCE 0.4
// 여러 조명이 겹쳐 옅어진 캐릭터 그림자를 진하게 하는 배율과, 가장 어두울 때 남기는 밝기
#define MOVING_SHADOW_BOOST 3.0
#define MOVING_SHADOW_MIN 0.35

// 빛을 큰 색 덩어리로 나눈다. 밝은 단계는 조명 고유색을 살리고, 어두운 단계는 보라·남색으로 바꾼다
half3 PaintBandLight(half3 light, float2 brushCoord, float brush)
{
    const float3 lumaWeight = float3(0.2126, 0.7152, 0.0722);
    float luma = max(dot(light, lumaWeight), 1e-4);
    float tone = sqrt(luma / (1.0 + luma));

    // 큰 얼룩으로 경계를 휘고, 붓 자국으로 끝을 거칠게 한다
    float2 warpCoord = brushCoord * BAND_WARP_SCALE;
    float warp = ValueNoise(warpCoord) * 0.7 + ValueNoise(warpCoord * 2.7) * 0.3 - 0.5;
    // 어두운 곳은 밝기가 고르게 퍼져 있어, 흔들면 경계 대신 얼룩이 생기므로 빛이 약할수록 줄인다
    float wobble = (warp * _BandWarp + brush * _EdgeRoughness * BAND_BRUSH_INFLUENCE) * smoothstep(0.2, 0.6, tone);
    float level = tone * _BandSteps + wobble;

    // 경계는 한두 픽셀만 섞어 또렷하면서도 계단 현상이 없게 한다
    float blend = clamp(fwidth(level), 0.02, 0.5);
    float stepped = floor(level) + smoothstep(0.5 - blend, 0.5 + blend, frac(level));
    float bandTone = clamp(stepped / _BandSteps, BAND_MIN_TONE, BAND_MAX_TONE);

    // 중간 단계는 조명색을 진하게(주황 → 적갈), 밝은 단계는 옅게(주황 → 노랑) 한다
    float3 lightHue = light / max(max(light.r, max(light.g, light.b)), 1e-4);
    float3 warm = pow(max(lightHue, 1e-4), lerp(1.6, 0.7, smoothstep(0.3, 0.9, bandTone)));
    float3 cold = lerp(_BandDeepColor.rgb, _BandShadowColor.rgb, smoothstep(BAND_MIN_TONE, 0.4, bandTone));
    float3 bandHue = lerp(warm / dot(warm, lumaWeight), cold / max(dot(cold, lumaWeight), 1e-3),
        (1.0 - smoothstep(0.2, 0.5, bandTone)) * _BandColorStrength);

    float bandLuma = bandTone * bandTone / (1.0 - bandTone * bandTone);
    return bandHue * bandLuma;
}

// 맵에 구워진 그림자만 적용한 밝기. 실제 그림자와의 차이가 움직이는 물체의 그림자다
half StaticShadow(uint index, half4 shadowMask)
{
#ifdef CALCULATE_BAKED_SHADOWS
    #if USE_CLUSTER_LIGHT_LOOP
    int lightIndex = index;
    #else
    int lightIndex = GetPerObjectLightIndex(index);
    #endif

    #if USE_STRUCTURED_BUFFER_FOR_LIGHT_DATA
    half4 channels = _AdditionalLightsBuffer[lightIndex].occlusionProbeChannels;
    #else
    half4 channels = _AdditionalLightsOcclusionProbes[lightIndex];
    #endif
    return BakedShadow(shadowMask, channels, half4(GetAdditionalLightShadowStrenth(lightIndex), 0.0, 0.0, 0.0));
#else
    return 1.0;
#endif
}

// 움직이는 물체에 가려져 사라진 빛
half3 BlockedLight(Light light, uint index, half4 shadowMask, half3 normalWS)
{
    half blocked = max(StaticShadow(index, shadowMask) - light.shadowAttenuation, 0.0);
    return light.color * (light.distanceAttenuation * blocked * saturate(dot(normalWS, light.direction)));
}
#endif

void AccumulateLight(Light light, BRDFData brdfData, InputData inputData, half3 diffuseNormalWS, inout half3 diffuse, inout half3 specular)
{
    half NdotL = saturate(dot(diffuseNormalWS, light.direction));
#ifdef PAINTERLY_HAIR
    NdotL = saturate((dot(diffuseNormalWS, light.direction) + _LightWrap) / (1.0 + _LightWrap));
#endif
    half3 radiance = light.color * (light.distanceAttenuation * light.shadowAttenuation * NdotL);

    diffuse += radiance;
#ifdef PAINTERLY_HAIR
    specular += brdfData.diffuse * _HighlightStrength * radiance
        * HairSpecular(inputData.normalWS, light.direction, inputData.viewDirectionWS);
#elif !defined(_SPECULARHIGHLIGHTS_OFF)
    specular += brdfData.specular * radiance
        * DirectBRDFSpecular(brdfData, inputData.normalWS, light.direction, inputData.viewDirectionWS);
#endif
}

half4 PainterlyFragment(Varyings input) : SV_Target
{
    UNITY_SETUP_INSTANCE_ID(input);
    UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);

    SurfaceData surfaceData;
    InitializeStandardLitSurfaceData(input.uv, surfaceData);

#ifdef LOD_FADE_CROSSFADE
    LODFadeCrossFade(input.positionCS);
#endif

    float2 brushCoord = GetBrushCoord(input.positionWS, input.normalWS, input.uv);
    // 바닥과 벽의 경계에서도 이음새가 생기지 않게, 같은 투영면에서 옆 픽셀의 좌표를 구한다
    float3 positionDx = ddx(input.positionWS);
    float3 positionDy = ddy(input.positionWS);
    float2 brushDx = GetBrushCoord(input.positionWS + positionDx, input.normalWS, input.uv + ddx(input.uv)) - brushCoord;
    float2 brushDy = GetBrushCoord(input.positionWS + positionDy, input.normalWS, input.uv + ddy(input.uv)) - brushCoord;
    float brush = BrushStroke(brushCoord, brushDx, brushDy);
    float grime = smoothstep(0.45, 0.8, ValueNoise(brushCoord * 0.35) + brush * 0.5) * _GrimeStrength;

    surfaceData.albedo = saturate(surfaceData.albedo * (1.0 + brush * _BrushTint));
    surfaceData.albedo = lerp(surfaceData.albedo, surfaceData.albedo * _GrimeColor.rgb, grime);
    surfaceData.smoothness *= (1.0 - _Dullness) * (1.0 - grime);

    InputData inputData;
    InitializeInputData(input, surfaceData.normalTS, inputData);
    inputData.normalWS = PaintNormal(inputData.normalWS, positionDx, positionDy,
        BrushStroke(brushCoord + brushDx, brushDx, brushDy) - brush,
        BrushStroke(brushCoord + brushDy, brushDx, brushDy) - brush);

    half3 diffuseNormalWS = inputData.normalWS;
#ifdef PAINTERLY_BANDS
    // 노멀맵이 색 덩어리를 잘게 부수지 않게, 확산광에는 완만한 노멀을 쓴다
    if (_PaintBands > 0.5)
        diffuseNormalWS = normalize(lerp(normalize(input.normalWS), inputData.normalWS, _BandDetail));
#endif
    InputData bakedInput = inputData;
    bakedInput.normalWS = diffuseNormalWS;
    InitializeBakedGIData(input, bakedInput);
    inputData.bakedGI = bakedInput.bakedGI;
    inputData.shadowMask = bakedInput.shadowMask;

    // 캐릭터가 어두운 배경에 묻히지 않게 위쪽 윤곽에 빛을 두른다
    half3 surfaceNormal = normalize(input.normalWS);
    half outline = smoothstep(0.5, 0.95, 1.0 - saturate(dot(surfaceNormal, inputData.viewDirectionWS)));
    surfaceData.emission += _EdgeLightColor.rgb * (outline * (surfaceNormal.y * 0.35 + 0.65) * _EdgeLightStrength);

#ifdef PAINTERLY_RIM_EMISSION
    half fresnel = pow(1.0 - saturate(dot(inputData.normalWS, inputData.viewDirectionWS)), _RimPower);
    surfaceData.emission += _RimColor.rgb * fresnel;
#endif

    BRDFData brdfData;
    InitializeBRDFData(surfaceData, brdfData);
    BRDFData noClearCoat = (BRDFData)0;

    half4 shadowMask = CalculateShadowMask(inputData);
    AmbientOcclusionFactor aoFactor = CreateAmbientOcclusionFactor(inputData, surfaceData);
#ifdef PAINTERLY_BANDS
    // 틈새 음영이 단계 경계를 깨지 않게, 조명에서 빼 두었다가 단계를 나눈 뒤 곱한다
    half bandOcclusion = aoFactor.indirectAmbientOcclusion;
    if (_PaintBands > 0.5)
    {
        aoFactor.directAmbientOcclusion = 1.0;
        aoFactor.indirectAmbientOcclusion = 1.0;
    }
#endif
    uint meshRenderingLayers = GetMeshRenderingLayer();
    Light mainLight = GetMainLight(inputData, shadowMask, aoFactor);
    MixRealtimeAndBakedGI(mainLight, inputData.normalWS, inputData.bakedGI);

    half3 diffuse = inputData.bakedGI * aoFactor.indirectAmbientOcclusion;
    half3 specular = GlobalIllumination(brdfData, noClearCoat, 0.0, half3(0, 0, 0),
        aoFactor.indirectAmbientOcclusion, inputData.positionWS, inputData.normalWS,
        inputData.viewDirectionWS, inputData.normalizedScreenSpaceUV);

#ifdef _LIGHT_LAYERS
    if (IsMatchingLightLayer(mainLight.layerMask, meshRenderingLayers))
#endif
        AccumulateLight(mainLight, brdfData, inputData, diffuseNormalWS, diffuse, specular);

    half3 blockedLight = 0.0;
#if defined(_ADDITIONAL_LIGHTS)
    uint pixelLightCount = GetAdditionalLightsCount();

    #if USE_CLUSTER_LIGHT_LOOP
    [loop] for (uint lightIndex = 0; lightIndex < min(URP_FP_DIRECTIONAL_LIGHTS_COUNT, MAX_VISIBLE_LIGHTS); lightIndex++)
    {
        CLUSTER_LIGHT_LOOP_SUBTRACTIVE_LIGHT_CHECK

        Light light = GetAdditionalLight(lightIndex, inputData, shadowMask, aoFactor);
        #ifdef _LIGHT_LAYERS
        if (IsMatchingLightLayer(light.layerMask, meshRenderingLayers))
        #endif
        {
            AccumulateLight(light, brdfData, inputData, diffuseNormalWS, diffuse, specular);
        #ifdef PAINTERLY_BANDS
            blockedLight += BlockedLight(light, lightIndex, shadowMask, diffuseNormalWS);
        #endif
        }
    }
    #endif

    LIGHT_LOOP_BEGIN(pixelLightCount)
        Light light = GetAdditionalLight(lightIndex, inputData, shadowMask, aoFactor);
        #ifdef _LIGHT_LAYERS
        if (IsMatchingLightLayer(light.layerMask, meshRenderingLayers))
        #endif
        {
            AccumulateLight(light, brdfData, inputData, diffuseNormalWS, diffuse, specular);
        #ifdef PAINTERLY_BANDS
            blockedLight += BlockedLight(light, lightIndex, shadowMask, diffuseNormalWS);
        #endif
        }
    LIGHT_LOOP_END
#endif

    half3 paintedLight = TintLight(PosterizeLight(diffuse, brush));
#ifdef PAINTERLY_BANDS
    if (_PaintBands > 0.5)
    {
        // 그림자까지 단계로 나누면 얼룩으로 부서지므로, 그림자 없는 빛을 나눈 뒤 따로 덮는다
        const half3 lumaWeight = half3(0.2126, 0.7152, 0.0722);
        // 방향광은 혼자서도 그림자가 뚜렷하고 벽 그림자까지 포함하므로 진하게 하지 않는다
        half3 blockedMainLight = mainLight.color * (mainLight.distanceAttenuation * (1.0 - mainLight.shadowAttenuation)
            * saturate(dot(diffuseNormalWS, mainLight.direction)));
        half3 unblockedLight = diffuse + blockedLight + blockedMainLight;
        half blockedLuma = dot(blockedLight, lumaWeight) * MOVING_SHADOW_BOOST + dot(blockedMainLight, lumaWeight);
        half movingShadow = max(1.0 - blockedLuma / max(dot(unblockedLight, lumaWeight), 1e-3), MOVING_SHADOW_MIN);

        paintedLight = PaintBandLight(unblockedLight, brushCoord, brush) * (bandOcclusion * movingShadow);
        specular *= bandOcclusion;
    }
#endif

    half3 color = brdfData.diffuse * paintedLight + specular + surfaceData.emission;
    return half4(MixFog(color, inputData.fogCoord), 1.0);
}

#endif
