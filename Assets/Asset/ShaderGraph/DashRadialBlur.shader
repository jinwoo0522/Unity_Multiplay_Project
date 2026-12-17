// 대쉬 화면 연출 — 화면 중심에서 멀수록 중심 방향으로 늘어나는 방사형 블러
// 세기는 전역값 _DashBlurIntensity(CameraManager)로 제어해 머티리얼 에셋을 건드리지 않는다
Shader "Hidden/DashRadialBlur"
{
    Properties
    {
        _BlurStrength("Blur Strength", Range(0, 1)) = 0.2
        _Center("Center", Vector) = (0.5, 0.5, 0, 0)
        _InnerRadius("Inner Radius", Range(0, 1.5)) = 0.35
        _OuterRadius("Outer Radius", Range(0, 1.5)) = 1.0
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" }
        ZWrite Off ZTest Always Blend Off Cull Off

        Pass
        {
            Name "DashRadialBlur"

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Random.hlsl"

            #define SAMPLE_COUNT 16

            float _DashBlurIntensity;
            float _BlurStrength;
            float4 _Center;
            float _InnerRadius;
            float _OuterRadius;

            half4 Frag(Varyings input) : SV_Target
            {
                float2 uv = input.texcoord;
                float2 toCenter = _Center.xy - uv;

                // 화면비 보정 — 마스크가 타원이 아닌 원형이 되도록
                float aspect = _ScreenParams.x / _ScreenParams.y;
                float dist = length(toCenter * float2(aspect, 1.0));
                float mask = smoothstep(_InnerRadius, _OuterRadius, dist) * _DashBlurIntensity;

                float2 stepUV = toCenter * _BlurStrength * mask / SAMPLE_COUNT;

                // 픽셀마다 샘플 시작점을 흔들어 겹친 잔상(계단 무늬)을 노이즈로 바꾼다
                float jitter = InterleavedGradientNoise(input.positionCS.xy, 0);

                half4 sum = 0;
                for (int i = 0; i < SAMPLE_COUNT; i++)
                    sum += SAMPLE_TEXTURE2D(_BlitTexture, sampler_LinearClamp, uv + stepUV * (i + jitter));

                return sum / SAMPLE_COUNT;
            }
            ENDHLSL
        }
    }
}
