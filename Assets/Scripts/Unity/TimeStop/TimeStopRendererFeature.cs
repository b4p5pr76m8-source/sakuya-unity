#nullable enable
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.RenderGraphModule.Util;
using UnityEngine.Rendering.Universal;
namespace Sakuya.Unity
{
    public sealed class TimeStopRendererFeature : ScriptableRendererFeature
    {
        [SerializeField] private Shader shader = null!;
        private Material? material;
        private StopPass pass = null!;
        public void Configure(Shader value) { shader = value; Create(); }
        public override void Create()
        {
            CoreUtils.Destroy(material);
            material = shader == null ? null : CoreUtils.CreateEngineMaterial(shader);
            // スタック間で一時 color を差し替えると次カメラに引き継がれないため、
            // 最後の Overlay の透明描画直前に「Base のみの絵」を加工する。
            // この時点の Overlay は不透明物なし。Fixable の板/UI はすべてこの後に描く。
            pass = new StopPass { renderPassEvent = RenderPassEvent.BeforeRenderingTransparents };
        }
        public override void AddRenderPasses(ScriptableRenderer renderer, ref RenderingData data)
        {
            var fx = TimeStopFx.Active;
            if (material == null || fx == null || !fx.Visible || data.cameraData.camera != fx.CompositeCamera
                || !data.cameraData.resolveFinalTarget) return;
            pass.Setup(material, fx); renderer.EnqueuePass(pass);
        }
        protected override void Dispose(bool disposing) { CoreUtils.Destroy(material); }
        private sealed class StopPass : ScriptableRenderPass
        {
            private Material material = null!;
            public void Setup(Material value, TimeStopFx fx)
            {
                material = value; fx.SetMaterial(material);
                requiresIntermediateTexture = true;
                // activeColorTexture を明示的に読む。OpaqueTexture のコピーは不要。
                ConfigureInput(ScriptableRenderPassInput.None);
            }
            public override void RecordRenderGraph(RenderGraph graph, ContextContainer frame)
            {
                var resources = frame.Get<UniversalResourceData>();
                if (resources.isActiveTargetBackBuffer) return;
                var source = resources.activeColorTexture;
                var desc = source.GetDescriptor(graph);
                desc.name = "Time stop base image"; desc.clearBuffer = false;
                desc.depthBufferBits = DepthBits.None;
                var destination = graph.CreateTexture(desc);
                // Blit helper が source を _BlitTexture に明示バインドする。加工は1パス、戻すコピーなし。
                graph.AddBlitPass(new RenderGraphUtils.BlitMaterialParameters(source, destination, material, 0),
                    passName: "Time stop / base image only");
                resources.cameraColor = destination;
            }
        }
    }
}
