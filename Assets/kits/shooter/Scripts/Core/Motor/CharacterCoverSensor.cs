using System;
using System.Numerics;
using GameKit.World;

namespace Shooter.Core
{
    public sealed class CharacterCoverSensor
    {
        private static readonly Vector3 _down = new Vector3(0f, -1f, 0f);

        private readonly CharacterBody _body;

        public CharacterCoverSensor(CharacterBody body)
        {
            _body = body ?? throw new ArgumentNullException(nameof(body));
        }

        public CoverProbeResult Probe(Vector3 position, Vector3 direction, Vector3 facing, MotorSpec spec, out float topY)
        {
            if (spec == null)
            {
                throw new ArgumentNullException(nameof(spec));
            }

            topY = 0f;
            direction = new Vector3(direction.X, 0f, direction.Z);
            var length = MathF.Sqrt((direction.X * direction.X) + (direction.Z * direction.Z));
            if (!(length * length >= 1e-12f))
            {
                return CoverProbeResult.None;
            }

            direction = new Vector3(direction.X / length, 0f, direction.Z / length);
            var feetY = _body.FeetY(position);
            var origin = new Vector3(position.X, feetY + spec.CoverProbeHeight, position.Z);
            var world = _body.World;
            var mask = _body.LayerMask;
            if (!world.Raycast(origin, direction, spec.CoverMaxEnterDistance, mask, out var hit))
            {
                origin = new Vector3(position.X, feetY + spec.CoverUpperProbeHeight, position.Z);
                if (!world.Raycast(origin, direction, spec.CoverMaxEnterDistance, mask, out hit))
                {
                    return CoverProbeResult.None;
                }
            }

            var normal = hit.Normal;
            var topHeight = MeasureTopHeight(hit, feetY, spec.CoverTopProbeHeight, spec.CoverTopProbeInset);
            var flatNormal = new Vector3(normal.X, 0f, normal.Z);
            var wallOnLeft = true;
            var wallOnRight = true;
            var flatLength = MathF.Sqrt((flatNormal.X * flatNormal.X) + (flatNormal.Z * flatNormal.Z));
            if (flatLength * flatLength > 1e-12f)
            {
                flatNormal = new Vector3(flatNormal.X / flatLength, 0f, flatNormal.Z / flatLength);
                var right = CoverProbe.RightAlong(flatNormal);
                var reach = hit.Distance + spec.CoverEdgeProbeSlack;
                wallOnLeft = world.Raycast(origin - (right * CoverProbe.EdgeProbeDistance), -flatNormal, reach, mask, out _);
                wallOnRight = world.Raycast(origin + (right * CoverProbe.EdgeProbeDistance), -flatNormal, reach, mask, out _);
            }

            var sample = new CoverWallSample(hit.Distance, normal, topHeight, wallOnLeft, wallOnRight);
            var result = CoverProbe.Evaluate(sample, facing, spec);
            if (result.IsWall)
            {
                topY = feetY + topHeight;
            }

            return result;
        }

        // 当たった壁の形だけに、上から下ろした Ray を当てて上端を測る。始点が壁の中 (それより高い壁) なら当たらないので上限の高さとする
        private float MeasureTopHeight(WorldHit hit, float feetY, float topProbeHeight, float topProbeInset)
        {
            var flat = new Vector3(hit.Normal.X, 0f, hit.Normal.Z);
            var flatLength = MathF.Sqrt((flat.X * flat.X) + (flat.Z * flat.Z));
            var inset = flatLength * flatLength > 1e-12f ? hit.Point - (flat / flatLength * topProbeInset) : hit.Point;
            var start = new Vector3(inset.X, feetY + topProbeHeight, inset.Z);
            return _body.World.RaycastCollider(hit.ColliderId, start, _down, topProbeHeight, out var top)
                ? top.Point.Y - feetY
                : topProbeHeight;
        }
    }
}
