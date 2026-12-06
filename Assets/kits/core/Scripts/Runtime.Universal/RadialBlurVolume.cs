using System;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace GameKit.Runtime.Universal
{
    [Serializable]
    [VolumeComponentMenu("Game Kit/Radial Blur")]
    [SupportedOnRenderPipeline(typeof(UniversalRenderPipelineAsset))]
    public sealed class RadialBlurVolume : VolumeComponent, IPostProcessComponent
    {
        public const int MinSampleCount = 2;
        public const int MaxSampleCount = 64;

        public ClampedFloatParameter intensity = new ClampedFloatParameter(0f, 0f, 1f);

        public ClampedVector2Parameter center = new ClampedVector2Parameter(new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.one);

        public ClampedIntParameter sampleCount = new ClampedIntParameter(12, MinSampleCount, MaxSampleCount);

        public bool IsActive()
        {
            return active && intensity.value > 0f;
        }
    }
}
