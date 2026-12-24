// 회화풍 화면 연출 — 붓터치로 면을 뭉개고, 밝기만 단계로 나눈 뒤, 거친 경계와 윤곽선을 더한다
Shader "Hidden/Painterly"
{
    Properties
    {
        [Header(Brush)]
        _BrushSize("Brush Size", Range(1, 8)) = 3
        _BrushStrength("Brush Strength", Range(0, 1)) = 1

        [Header(Posterize)]
        _ToneSteps("Tone Steps", Range(3, 16)) = 7
        _PosterizeStrength("Posterize Strength", Range(0, 1)) = 0.7
        _EdgeRoughness("Edge Roughness", Range(0, 1)) = 0.5

        [Header(Outline)]
        _OutlineStrength("Outline Strength", Range(0, 1)) = 0.5
        _OutlineWidth("Outline Width", Range(0.5, 3)) = 1
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" }
        ZWrite Off ZTest Always Blend Off Cull Off

        Pass
        {
            Name "Painterly"

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"

            #define BRUSH_RADIUS 3
            #define REFERENCE_HEIGHT 1080.0
            // 어두운 영역의 단계를 더 촘촘하게 나누기 위한 지수
            #define TONE_CURVE 0.6

            TEXTURE2D_X(_PainterlyExcludeMask);

            float _BrushSize;
            float _BrushStrength;
            float _ToneSteps;
            float _PosterizeStrength;
            float _EdgeRoughness;
            float _OutlineStrength;
            float _OutlineWidth;

            float3 SampleColor(float2 uv)
            {
                float3 color = SAMPLE_TEXTURE2D_X_LOD(_BlitTexture, sampler_LinearClamp, uv, 0).rgb;
                return LinearToSRGB(saturate(color));
            }

            // Kuwahara 필터 — 주변 네 구역 중 색이 고른 쪽을 따라가 윤곽은 남기고 면만 뭉갠다
            float3 BrushFilter(float2 uv, float2 texel)
            {
                float2 stepUV = texel * _BrushSize / BRUSH_RADIUS;
                float3 mean[4] = { (float3)0, (float3)0, (float3)0, (float3)0 };
                float3 square[4] = { (float3)0, (float3)0, (float3)0, (float3)0 };

                [unroll]
                for (int y = -BRUSH_RADIUS; y <= BRUSH_RADIUS; y++)
                {
                    [unroll]
                    for (int x = -BRUSH_RADIUS; x <= BRUSH_RADIUS; x++)
                    {
                        float3 c = SampleColor(uv + float2(x, y) * stepUV);
                        float3 cc = c * c;

                        if (x <= 0 && y <= 0) { mean[0] += c; square[0] += cc; }
                        if (x >= 0 && y <= 0) { mean[1] += c; square[1] += cc; }
                        if (x <= 0 && y >= 0) { mean[2] += c; square[2] += cc; }
                        if (x >= 0 && y >= 0) { mean[3] += c; square[3] += cc; }
                    }
                }

                float sampleCount = (BRUSH_RADIUS + 1) * (BRUSH_RADIUS + 1);
                float3 result = 0;
                float weightSum = 0;

                [unroll]
                for (int i = 0; i < 4; i++)
                {
                    float3 m = mean[i] / sampleCount;
                    float3 variance = abs(square[i] / sampleCount - m * m);
                    float deviation = sqrt(variance.r + variance.g + variance.b);

                    // 한 구역만 고르면 각진 무늬가 생겨 편차가 작을수록 크게 섞는다
                    float weight = 1.0 / (1.0 + pow(deviation * 50.0, 4.0));
                    weight = max(weight, 1e-5);
                    result += m * weight;
                    weightSum += weight;
                }

                return result / weightSum;
            }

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

            // 비스듬히 늘어난 노이즈를 겹쳐 마른 붓 결을 만든다 (0 중심)
            float DryBrushNoise(float2 pixel)
            {
                float2 dir = float2(pixel.x * 0.8 + pixel.y * 0.6, pixel.y * 0.8 - pixel.x * 0.6);
                float broad = ValueNoise(dir * float2(0.06, 0.3));
                float fine = ValueNoise(dir * float2(0.2, 0.8));
                return broad * 0.6 + fine * 0.4 - 0.5;
            }

            float3 Posterize(float3 color, float2 pixel)
            {
                float luma = dot(color, float3(0.299, 0.587, 0.114));
                float level = pow(max(luma, 1e-4), TONE_CURVE) * _ToneSteps;
                level = max(level + DryBrushNoise(pixel) * _EdgeRoughness, 0.0);

                float stepped = floor(level) + smoothstep(0.4, 0.6, frac(level));
                float newLuma = pow(max(stepped / _ToneSteps, 1e-4), 1.0 / TONE_CURVE);

                // 스킬·횃불처럼 밝은 부분은 단계를 덜 나눠 화려함을 남긴다
                float peak = max(color.r, max(color.g, color.b));
                float strength = _PosterizeStrength * (1.0 - 0.7 * smoothstep(0.7, 0.95, peak));

                return saturate(color * lerp(1.0, newLuma / max(luma, 1e-3), strength));
            }

            float InverseDepth(float2 uv)
            {
                return 1.0 / LinearEyeDepth(SampleSceneDepth(uv), _ZBufferParams);
            }

            // 깊이의 역수는 평면 위에서 선형이라 2차 차분을 쓰면 비스듬한 바닥에 가짜 선이 생기지 않는다
            float Outline(float2 uv, float2 texel)
            {
                float2 offset = texel * _OutlineWidth;
                float center = InverseDepth(uv);
                float horizontal = InverseDepth(uv + float2(offset.x, 0)) + InverseDepth(uv - float2(offset.x, 0)) - 2.0 * center;
                float vertical = InverseDepth(uv + float2(0, offset.y)) + InverseDepth(uv - float2(0, offset.y)) - 2.0 * center;
                float edge = (abs(horizontal) + abs(vertical)) / center;
                return smoothstep(0.05, 0.25, edge);
            }

            half4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);

                float2 uv = input.texcoord;
                // 해상도가 달라도 붓 크기와 선 굵기가 같아 보이도록 1080p 기준 픽셀을 쓴다
                float pixelScale = _ScreenParams.y / REFERENCE_HEIGHT;
                float2 texel = pixelScale / _ScreenParams.xy;

                float3 original = SampleColor(uv);
                float3 color = lerp(original, BrushFilter(uv, texel), _BrushStrength);
                color = Posterize(color, uv / texel);
                color *= 1.0 - Outline(uv, texel) * _OutlineStrength;

                float exclude = SAMPLE_TEXTURE2D_X_LOD(_PainterlyExcludeMask, sampler_LinearClamp, uv, 0).r;
                color = lerp(color, original, exclude);

                return half4(SRGBToLinear(color), 1.0);
            }
            ENDHLSL
        }

        // 필터에서 뺄 캐릭터의 보이는 영역만 1로 그린다
        Pass
        {
            Name "PainterlyExcludeMask"

            HLSLPROGRAM
            #pragma vertex MaskVert
            #pragma fragment MaskFrag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"

            // 화면 깊이와 이 비율 안으로 같으면 가려지지 않은 것으로 본다
            #define DEPTH_TOLERANCE 0.01

            float4 MaskVert(float3 positionOS : POSITION) : SV_POSITION
            {
                return TransformObjectToHClip(positionOS);
            }

            half4 MaskFrag(float4 positionCS : SV_POSITION) : SV_Target
            {
                float sceneDepth = LinearEyeDepth(LoadSceneDepth(uint2(positionCS.xy)), _ZBufferParams);
                float ownDepth = LinearEyeDepth(positionCS.z, _ZBufferParams);
                clip(ownDepth * DEPTH_TOLERANCE - abs(ownDepth - sceneDepth));
                return 1;
            }
            ENDHLSL
        }
    }
}
