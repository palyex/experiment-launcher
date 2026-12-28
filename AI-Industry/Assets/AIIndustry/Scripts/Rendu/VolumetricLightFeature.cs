using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.Universal;

namespace AIIndustry.Rendering
{
    /// <summary>
    /// Lumière volumétrique : le soleil dessine des rayons entre les feuilles et par les fenêtres, les lampes ont un halo.
    /// Calculée en demi-résolution, puis lissée. SkyView règle la densité de l'air ; à zéro, elle ne coûte rien.
    /// </summary>
    [DisallowMultipleRendererFeature("Lumière volumétrique")]
    public sealed class VolumetricLightFeature : ScriptableRendererFeature
    {
        private static readonly int Density = Shader.PropertyToID("_AirDensite");

        [SerializeField] private Shader shader;

        private Material _material;
        private LightPass _pass;

        public override void Create()
        {
            if (shader == null) return;
            _material = CoreUtils.CreateEngineMaterial(shader);
            _pass = new LightPass(_material) { renderPassEvent = RenderPassEvent.BeforeRenderingPostProcessing };
        }

        public override void AddRenderPasses(ScriptableRenderer renderer, ref RenderingData renderingData)
        {
            // Les petites caméras (cabine d'essayage, photos des véhicules, reflets) s'en passent.
            Camera camera = renderingData.cameraData.camera;
            if (_material == null || camera.cameraType != CameraType.Game || camera.targetTexture != null || Shader.GetGlobalFloat(Density) <= 0f) return;
            _pass.ConfigureInput(ScriptableRenderPassInput.Depth);
            renderer.EnqueuePass(_pass);
        }

        protected override void Dispose(bool disposing) => CoreUtils.Destroy(_material);

        private sealed class LightPass : ScriptableRenderPass
        {
            private static readonly Vector4 WholeScreen = new Vector4(1f, 1f, 0f, 0f);
            private readonly Material _material;

            private sealed class Data
            {
                public Material Material;
                public TextureHandle Rays;
            }

            public LightPass(Material material)
            {
                _material = material;
                requiresIntermediateTexture = true;
            }

            public override void RecordRenderGraph(RenderGraph graph, ContextContainer frame)
            {
                var resources = frame.Get<UniversalResourceData>();
                if (resources.isActiveTargetBackBuffer) return;
                RenderTextureDescriptor size = frame.Get<UniversalCameraData>().cameraTargetDescriptor;
                size.width = Mathf.Max(1, size.width / 2);
                size.height = Mathf.Max(1, size.height / 2);
                size.msaaSamples = 1;
                size.depthStencilFormat = UnityEngine.Experimental.Rendering.GraphicsFormat.None;
                TextureHandle rays = UniversalRenderer.CreateRenderGraphTexture(graph, size, "_Rayons", false, FilterMode.Point);

                using (IRasterRenderGraphBuilder builder = graph.AddRasterRenderPass("Lumière volumétrique", out Data data))
                {
                    data.Material = _material;
                    builder.SetRenderAttachment(rays, 0, AccessFlags.WriteAll);
                    builder.UseTexture(resources.cameraDepthTexture);
                    if (resources.mainShadowsTexture.IsValid()) builder.UseTexture(resources.mainShadowsTexture);
                    builder.UseAllGlobalTextures(true);
                    builder.SetRenderFunc((Data pass, RasterGraphContext context) => Blitter.BlitTexture(context.cmd, WholeScreen, pass.Material, 0));
                }
                using (IRasterRenderGraphBuilder builder = graph.AddRasterRenderPass("Lumière volumétrique, lissage", out Data data))
                {
                    data.Material = _material;
                    data.Rays = rays;
                    builder.UseTexture(rays);
                    builder.UseTexture(resources.cameraDepthTexture);
                    builder.SetRenderAttachment(resources.activeColorTexture, 0);
                    builder.UseAllGlobalTextures(true);
                    builder.SetRenderFunc((Data pass, RasterGraphContext context) => Blitter.BlitTexture(context.cmd, pass.Rays, WholeScreen, pass.Material, 1));
                }
            }
        }
    }
}
