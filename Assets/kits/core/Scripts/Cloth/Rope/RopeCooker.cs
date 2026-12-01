using System;
using UnityEngine;

namespace GameKit.Cloth
{
    public static class RopeCooker
    {
        public const string DefaultPartId = "rope";

        // 縄は描画用のメッシュを持たず、粒子をそのまま線の頂点にする。
        public const int SourceVertexCount = 0;

        public static ClothCookedData Cook(RopeSpec spec, float endDistance, string partId = DefaultPartId)
        {
            if (spec == null)
            {
                throw new ArgumentNullException(nameof(spec));
            }

            if (!(endDistance > 0f) || float.IsInfinity(endDistance))
            {
                throw new ArgumentOutOfRangeException(nameof(endDistance), endDistance, "must be finite and above 0");
            }

            if (string.IsNullOrEmpty(partId))
            {
                throw new ArgumentException("a rope needs a part id", nameof(partId));
            }

            spec.Validate();

            var segments = spec.Segments;
            var particles = segments + 1;
            var spacing = endDistance / segments;
            var restLength = endDistance * spec.Slack / segments;

            var positions = new Vector3[particles];
            var pins = new float[particles];
            for (var i = 0; i < particles; i++)
            {
                positions[i] = Vector3.forward * (spacing * i);
                pins[i] = i == 0 || i == segments ? ClothPart.FixedWeight : ClothPart.FreeWeight;
            }

            var stretch = new ClothStretchConstraint[segments];
            for (var i = 0; i < segments; i++)
            {
                stretch[i] = new ClothStretchConstraint(i, i + 1, restLength);
            }

            return new ClothCookedData(
                partId,
                SourceVertexCount,
                positions,
                new BoneWeight[particles],
                pins,
                stretch,
                Array.Empty<ClothBendConstraint>(),
                Array.Empty<int>(),
                Array.Empty<ClothVertexBinding>());
        }
    }
}
