using System;
using System.Collections.Generic;
using GameKit.Core;
using UnityEngine.Rendering.Universal;

namespace GameKit.Runtime.Universal
{
    // 段階の RP アセットを複製して差し替えると、ゲームやエディターが段階のアセットに後から入れた変更が複製に届かないので、
    // アセットを直に書き換え、元の値を持っておいて Restore で戻す。
    public sealed class UniversalRenderScaleTarget : IRenderScaleTarget
    {
        private readonly Func<UniversalRenderPipelineAsset> _current;
        private readonly Dictionary<UniversalRenderPipelineAsset, Original> _originals = new Dictionary<UniversalRenderPipelineAsset, Original>();

        // current はテストが段階のアセットを渡すため。渡さなければ今の段階の URP アセット。
        public UniversalRenderScaleTarget(Func<UniversalRenderPipelineAsset> current = null)
        {
            _current = current ?? (() => UniversalRenderPipeline.asset);
        }

        public bool Apply(float scale, GraphicsUpscaler upscaler)
        {
            var asset = _current();
            RestoreAllBut(asset);
            if (asset == null)
            {
                return false;
            }

            if (!_originals.TryGetValue(asset, out var original))
            {
                original = new Original(asset.renderScale, asset.upscalingFilter);
                _originals.Add(asset, original);
            }

            asset.renderScale = scale;
            asset.upscalingFilter = upscaler == GraphicsUpscaler.Tier ? original.Filter : FilterFor(upscaler);
            return true;
        }

        public void Restore()
        {
            RestoreAllBut(null);
        }

        public static UpscalingFilterSelection FilterFor(GraphicsUpscaler upscaler)
        {
            switch (upscaler)
            {
                case GraphicsUpscaler.Linear:
                    return UpscalingFilterSelection.Linear;
                case GraphicsUpscaler.Point:
                    return UpscalingFilterSelection.Point;
                case GraphicsUpscaler.Fsr:
                    return UpscalingFilterSelection.FSR;
                default:
                    throw new ArgumentOutOfRangeException(nameof(upscaler), upscaler, "Tier keeps the asset's own filter and has no filter of its own");
            }
        }

        private void RestoreAllBut(UniversalRenderPipelineAsset kept)
        {
            if (_originals.Count == 0)
            {
                return;
            }

            var restored = new List<UniversalRenderPipelineAsset>();
            foreach (var pair in _originals)
            {
                if (pair.Key == kept)
                {
                    continue;
                }

                // 破棄されたアセットは戻す先が無いので、覚えた値だけ捨てる。
                if (pair.Key != null)
                {
                    pair.Key.renderScale = pair.Value.Scale;
                    pair.Key.upscalingFilter = pair.Value.Filter;
                }

                restored.Add(pair.Key);
            }

            foreach (var asset in restored)
            {
                _originals.Remove(asset);
            }
        }

        private readonly struct Original
        {
            public Original(float scale, UpscalingFilterSelection filter)
            {
                Scale = scale;
                Filter = filter;
            }

            public float Scale { get; }

            public UpscalingFilterSelection Filter { get; }
        }
    }
}
