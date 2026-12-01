using System;
using System.Numerics;

namespace GameKit.Core
{
    // 使う側の Unity は世界の +Y が上なので、上の軸は引数に取らない。
    public sealed class FootGroundSolver
    {
        private const float _degreesToRadians = (float)(Math.PI / 180.0);

        // 法線がこれより寝ていると、斜面を足の位置まで延ばした高さが当たった点から大きくずれるので、当たった点の高さを使う。
        private const float _minPlaneNormalY = 0.05f;

        private const float _minTiltSine = 1e-6f;

        private readonly FootPlacementSpec _spec;

        public FootGroundSolver(FootPlacementSpec spec)
        {
            _spec = spec ?? throw new ArgumentNullException(nameof(spec));
        }

        public float RayLength => _spec.RaycastLength;

        // 足首の高さから下へ撃つと、振り上げた足の下の段が届かない長さになるので、床からの高さで撃ち始める。
        public Vector3 RayOrigin(Vector3 animatedFoot, float floorHeight)
        {
            RequireFinite(animatedFoot, nameof(animatedFoot));
            RequireFinite(floorHeight, nameof(floorHeight));
            return new Vector3(animatedFoot.X, floorHeight + _spec.RaycastUp, animatedFoot.Z);
        }

        public float StepWeight(float current, float goal, float deltaSeconds)
        {
            SpecGuard.Fraction(current, nameof(current));
            SpecGuard.Fraction(goal, nameof(goal));
            SpecGuard.NonNegativeFinite(deltaSeconds, nameof(deltaSeconds));

            var step = _spec.WeightBlendSpeed * deltaSeconds;
            return current < goal ? Math.Min(goal, current + step) : Math.Max(goal, current - step);
        }

        public FootGroundPose Solve(
            float floorHeight,
            Vector3 leftFoot,
            FootGroundHit leftHit,
            Vector3 rightFoot,
            FootGroundHit rightHit,
            float weight)
        {
            RequireFinite(floorHeight, nameof(floorHeight));
            RequireFinite(leftFoot, nameof(leftFoot));
            RequireFinite(rightFoot, nameof(rightFoot));
            SpecGuard.Fraction(weight, nameof(weight));

            var left = Place(floorHeight, leftFoot, leftHit);
            var right = Place(floorHeight, rightFoot, rightHit);

            var need = 0f;
            if (left.Grounded)
            {
                need = Math.Max(need, leftFoot.Y - left.Position.Y);
            }

            if (right.Grounded)
            {
                need = Math.Max(need, rightFoot.Y - right.Position.Y);
            }

            var drop = Math.Min(need, _spec.MaxPelvisDrop);
            return new FootGroundPose(
                Blend(leftFoot, left, drop, weight),
                Blend(rightFoot, right, drop, weight),
                drop * weight);
        }

        private FootGroundTarget Place(float floorHeight, Vector3 foot, FootGroundHit hit)
        {
            if (!hit.HasHit)
            {
                return new FootGroundTarget(foot, Quaternion.Identity, false);
            }

            var normal = hit.Normal;
            var groundHeight = hit.Point.Y;
            if (normal.Y > _minPlaneNormalY)
            {
                groundHeight -= (normal.X * (foot.X - hit.Point.X) + normal.Z * (foot.Z - hit.Point.Z)) / normal.Y;
            }

            if (groundHeight > floorHeight + _spec.RaycastUp || groundHeight < floorHeight - _spec.RaycastDown)
            {
                return new FootGroundTarget(foot, Quaternion.Identity, false);
            }

            var tiltAngle = Math.Min(
                (float)Math.Atan2(new Vector2(normal.X, normal.Z).Length(), normal.Y),
                _spec.MaxFootTiltDegrees * _degreesToRadians);
            var tiltAxis = Vector3.Cross(Vector3.UnitY, normal);
            var tilt = tiltAxis.Length() > _minTiltSine
                ? Quaternion.CreateFromAxisAngle(Vector3.Normalize(tiltAxis), tiltAngle)
                : Quaternion.Identity;

            // 傾けた足の裏から足首までの厚みは、真上へ測ると 1/cos ぶん長くなる。
            var soleRise = _spec.FootHeight * (1f / (float)Math.Cos(tiltAngle) - 1f);
            var height = foot.Y + (groundHeight - floorHeight) + soleRise;
            return new FootGroundTarget(new Vector3(foot.X, height, foot.Z), tilt, true);
        }

        private static FootGroundTarget Blend(Vector3 animated, FootGroundTarget placed, float drop, float weight)
        {
            // 当たりの無い足は脚をアニメーションのまま腰と一緒に下ろすので、足首も下げた腰に付いていく位置を目標にする。
            var full = placed.Grounded ? placed.Position : placed.Position - Vector3.UnitY * drop;
            return new FootGroundTarget(
                Vector3.Lerp(animated, full, weight),
                Quaternion.Normalize(Quaternion.Slerp(Quaternion.Identity, placed.Tilt, weight)),
                placed.Grounded);
        }

        private static void RequireFinite(float value, string paramName)
        {
            if (float.IsNaN(value) || float.IsInfinity(value))
            {
                throw new ArgumentOutOfRangeException(paramName, value, paramName + " must be finite");
            }
        }

        private static void RequireFinite(Vector3 value, string paramName)
        {
            if (float.IsNaN(value.X) || float.IsInfinity(value.X)
                || float.IsNaN(value.Y) || float.IsInfinity(value.Y)
                || float.IsNaN(value.Z) || float.IsInfinity(value.Z))
            {
                throw new ArgumentOutOfRangeException(paramName, value, paramName + " must be finite");
            }
        }
    }
}
