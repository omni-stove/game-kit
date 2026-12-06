using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.Universal;

namespace GameKit.Runtime.Universal
{
    public sealed class RadialBlurFeature : ScriptableRendererFeature
    {
        public const string ShaderName = "GameKit/RadialBlur";
        public const float DefaultMaxLength = 0.25f;

        [SerializeField]
        private Shader _shader;

        [SerializeField]
        [Range(0f, 1f)]
        private float _maxLength = DefaultMaxLength;

        private Material _material;
        private RadialBlurPass _pass;
        private bool _warnedMissingShader;

        public Shader Shader => _shader;

        public float MaxLength => _maxLength;

        public override void Create()
        {
            var shader = _shader != null ? _shader : Shader.Find(ShaderName);
            if (_material != null && _material.shader != shader)
            {
                CoreUtils.Destroy(_material);
                _material = null;
            }

            if (_material == null && shader != null)
            {
                _material = CoreUtils.CreateEngineMaterial(shader);
            }

            _pass ??= new RadialBlurPass();
            _pass.Setup(_material, _maxLength);
        }

        public override void AddRenderPasses(ScriptableRenderer renderer, ref RenderingData renderingData)
        {
            if (!IsActive(CurrentVolume()))
            {
                return;
            }

            if (_material == null)
            {
                if (!_warnedMissingShader)
                {
                    _warnedMissingShader = true;
                    Debug.LogWarning($"[RadialBlur] Shader '{ShaderName}' is not found; assign it to the RadialBlurFeature or include it in the build");
                }

                return;
            }

            renderer.EnqueuePass(_pass);
        }

        protected override void Dispose(bool disposing)
        {
            CoreUtils.Destroy(_material);
            _material = null;
        }

        public static bool IsActive(RadialBlurVolume volume)
        {
            return volume != null && volume.IsActive();
        }

        // xy: 中心、z: ぼかす長さ、w: サンプル数。Volume の値は保存されたものを直に読むと範囲の外もあり得るので、ここでも範囲に収める。
        public static Vector4 Parameters(RadialBlurVolume volume, float maxLength)
        {
            var center = volume.center.value;
            var intensity = Mathf.Clamp01(volume.intensity.value);
            var samples = Mathf.Clamp(volume.sampleCount.value, RadialBlurVolume.MinSampleCount, RadialBlurVolume.MaxSampleCount);
            return new Vector4(Mathf.Clamp01(center.x), Mathf.Clamp01(center.y), intensity * Mathf.Max(0f, maxLength), samples);
        }

        internal static RadialBlurVolume CurrentVolume()
        {
            return VolumeManager.instance.stack?.GetComponent<RadialBlurVolume>();
        }

        private sealed class RadialBlurPass : ScriptableRenderPass
        {
            private const string PassName = "RadialBlur";

            private static readonly int BlitTextureId = Shader.PropertyToID("_BlitTexture");
            private static readonly int BlitScaleBiasId = Shader.PropertyToID("_BlitScaleBias");
            private static readonly int ParamsId = Shader.PropertyToID("_RadialBlurParams");

            private Material _material;
            private float _maxLength;

            public RadialBlurPass()
            {
                profilingSampler = new ProfilingSampler(PassName);
                renderPassEvent = RenderPassEvent.AfterRenderingPostProcessing;
                // 後処理の後はバックバッファに直に描くことがあり、そこは読み返せないので、中間の色テクスチャを URP に用意させる。
                requiresIntermediateTexture = true;
            }

            public void Setup(Material material, float maxLength)
            {
                _material = material;
                _maxLength = maxLength;
            }

            public override void RecordRenderGraph(RenderGraph renderGraph, ContextContainer frameData)
            {
                var volume = CurrentVolume();
                if (!IsActive(volume) || _material == null)
                {
                    return;
                }

                var resourceData = frameData.Get<UniversalResourceData>();
                if (resourceData.isActiveTargetBackBuffer)
                {
                    return;
                }

                var source = resourceData.activeColorTexture;
                var description = renderGraph.GetTextureDesc(source);
                description.name = "_GameKitRadialBlur";
                description.clearBuffer = false;
                var destination = renderGraph.CreateTexture(description);

                using (var builder = renderGraph.AddRasterRenderPass<PassData>(PassName, out var data, profilingSampler))
                {
                    data.Source = source;
                    data.Material = _material;
                    data.Parameters = Parameters(volume, _maxLength);
                    data.Properties ??= new MaterialPropertyBlock();

                    builder.UseTexture(source, AccessFlags.Read);
                    builder.SetRenderAttachment(destination, 0, AccessFlags.Write);
                    builder.SetRenderFunc((PassData passData, RasterGraphContext context) => Execute(passData, context));
                }

                resourceData.cameraColor = destination;
            }

            // Blitter は Material の値を描く時に読むので、カメラごとに違う Volume の値が共有の Material で上書きし合う。値を記録時に写す MaterialPropertyBlock で渡すため、自分で描く。
            private static void Execute(PassData data, RasterGraphContext context)
            {
                RTHandle source = data.Source;
                Texture texture = source;
                data.Properties.Clear();
                data.Properties.SetTexture(BlitTextureId, texture);
                data.Properties.SetVector(BlitScaleBiasId, new Vector4(1f, 1f, 0f, 0f));
                data.Properties.SetVector(ParamsId, data.Parameters);
                context.cmd.DrawProcedural(Matrix4x4.identity, data.Material, 0, MeshTopology.Triangles, 3, 1, data.Properties);
            }

            private sealed class PassData
            {
                public TextureHandle Source;
                public Material Material;
                public Vector4 Parameters;
                public MaterialPropertyBlock Properties;
            }
        }
    }
}
