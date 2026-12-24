using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.RenderGraphModule.Util;
using UnityEngine.Rendering.Universal;

// 화면 전체에 회화 필터를 씌우되, 지정한 렌더링 레이어(캐릭터)가 보이는 영역은 제외한다
public class PainterlyRendererFeature : ScriptableRendererFeature
{
    [SerializeField] private Material _material;
    [SerializeField] private RenderingLayerMask _excludeLayers;

    private ExcludeMaskPass _maskPass;
    private PainterlyPass _painterlyPass;

    public override void Create()
    {
        _maskPass = new ExcludeMaskPass { renderPassEvent = RenderPassEvent.BeforeRenderingPostProcessing };
        _painterlyPass = new PainterlyPass { renderPassEvent = RenderPassEvent.AfterRenderingPostProcessing };
    }

    public override void AddRenderPasses(ScriptableRenderer renderer, ref RenderingData renderingData)
    {
        CameraType cameraType = renderingData.cameraData.cameraType;
        if (cameraType == CameraType.Preview || cameraType == CameraType.Reflection) return;

        _maskPass.Setup(_material, _excludeLayers);
        _painterlyPass.Setup(_material);
        renderer.EnqueuePass(_maskPass);
        renderer.EnqueuePass(_painterlyPass);
    }

    private class ExcludeMaskPass : ScriptableRenderPass
    {
        public static readonly int iMaskId = Shader.PropertyToID("_PainterlyExcludeMask");

        private const int MASK_SHADER_PASS = 1;

        private static readonly List<ShaderTagId> _shaderTags = new()
        {
            new ShaderTagId("UniversalForward"),
            new ShaderTagId("UniversalForwardOnly"),
            new ShaderTagId("SRPDefaultUnlit"),
        };

        private Material _material;
        private uint _excludeLayers;

        private class PassData
        {
            public RendererListHandle rendererList;
        }

        public void Setup(Material material, uint excludeLayers)
        {
            _material = material;
            _excludeLayers = excludeLayers;
            ConfigureInput(ScriptableRenderPassInput.Depth);
        }

        public override void RecordRenderGraph(RenderGraph renderGraph, ContextContainer frameData)
        {
            UniversalResourceData resourceData = frameData.Get<UniversalResourceData>();
            UniversalRenderingData renderingData = frameData.Get<UniversalRenderingData>();
            UniversalCameraData cameraData = frameData.Get<UniversalCameraData>();
            UniversalLightData lightData = frameData.Get<UniversalLightData>();

            RenderTextureDescriptor descriptor = cameraData.cameraTargetDescriptor;
            descriptor.graphicsFormat = UnityEngine.Experimental.Rendering.GraphicsFormat.R8_UNorm;
            descriptor.depthStencilFormat = UnityEngine.Experimental.Rendering.GraphicsFormat.None;
            descriptor.msaaSamples = 1;
            TextureHandle mask = UniversalRenderer.CreateRenderGraphTexture(renderGraph, descriptor, "_PainterlyExcludeMask", true);

            DrawingSettings drawingSettings = RenderingUtils.CreateDrawingSettings(
                _shaderTags, renderingData, cameraData, lightData, SortingCriteria.CommonOpaque);
            drawingSettings.overrideMaterial = _material;
            drawingSettings.overrideMaterialPassIndex = MASK_SHADER_PASS;
            FilteringSettings filteringSettings = new(RenderQueueRange.opaque, -1, _excludeLayers);

            using IRasterRenderGraphBuilder builder = renderGraph.AddRasterRenderPass("Painterly Exclude Mask", out PassData passData);
            passData.rendererList = renderGraph.CreateRendererList(
                new RendererListParams(renderingData.cullResults, drawingSettings, filteringSettings));

            builder.UseRendererList(passData.rendererList);
            builder.UseTexture(resourceData.cameraDepthTexture);
            builder.SetRenderAttachment(mask, 0);
            builder.SetGlobalTextureAfterPass(mask, iMaskId);
            builder.SetRenderFunc(static (PassData data, RasterGraphContext context) =>
                context.cmd.DrawRendererList(data.rendererList));
        }
    }

    private class PainterlyPass : ScriptableRenderPass
    {
        private const int PAINTERLY_SHADER_PASS = 0;

        private Material _material;

        private class PassData
        {
            public TextureHandle source;
            public Material material;
        }

        public void Setup(Material material)
        {
            _material = material;
            requiresIntermediateTexture = true;
            ConfigureInput(ScriptableRenderPassInput.Depth);
        }

        public override void RecordRenderGraph(RenderGraph renderGraph, ContextContainer frameData)
        {
            UniversalResourceData resourceData = frameData.Get<UniversalResourceData>();

            TextureDesc descriptor = renderGraph.GetTextureDesc(resourceData.cameraColor);
            descriptor.name = "_PainterlySource";
            descriptor.clearBuffer = false;
            TextureHandle source = renderGraph.CreateTexture(descriptor);
            renderGraph.AddBlitPass(resourceData.activeColorTexture, source, Vector2.one, Vector2.zero, passName: "Painterly Copy Color");

            using IRasterRenderGraphBuilder builder = renderGraph.AddRasterRenderPass("Painterly", out PassData passData);
            passData.source = source;
            passData.material = _material;

            builder.UseTexture(source);
            builder.UseTexture(resourceData.cameraDepthTexture);
            builder.UseGlobalTexture(ExcludeMaskPass.iMaskId);
            builder.SetRenderAttachment(resourceData.activeColorTexture, 0);
            builder.SetRenderFunc(static (PassData data, RasterGraphContext context) =>
                Blitter.BlitTexture(context.cmd, data.source, new Vector4(1f, 1f, 0f, 0f), data.material, PAINTERLY_SHADER_PASS));
        }
    }
}
