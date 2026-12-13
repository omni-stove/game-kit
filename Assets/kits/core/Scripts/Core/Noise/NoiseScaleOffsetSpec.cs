using System;

namespace GameKit.Core
{
    public sealed class NoiseScaleOffsetSpec : NoiseNodeSpec
    {
        public const float DefaultScale = 1f;
        public const float DefaultOffset = 0f;

        public NoiseScaleOffsetSpec(NoiseNodeSpec source, float scale = DefaultScale, float offset = DefaultOffset)
        {
            Source = source ?? throw new ArgumentNullException(nameof(source));
            Scale = SpecGuard.Finite(scale, nameof(scale));
            Offset = SpecGuard.Finite(offset, nameof(offset));
        }

        public NoiseNodeSpec Source { get; }

        public float Scale { get; }

        public float Offset { get; }

        public override NoiseNodeKind Kind => NoiseNodeKind.ScaleOffset;
    }
}
