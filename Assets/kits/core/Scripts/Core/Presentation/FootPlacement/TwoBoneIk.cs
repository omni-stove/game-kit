using System;
using System.Numerics;

namespace GameKit.Core
{
    // 既定のリグは Generic で OnAnimatorIK が使えないので、Animator のあとに当てる 2 ボーン IK を自前で解く。
    public static class TwoBoneIk
    {
        private const float _minBoneLength = 1e-5f;

        // 骨どうしのなす角の sin がこれより小さければ、まっすぐに伸びていて曲げる軸が決まらないとみなす。
        private const float _parallelSine = 1e-4f;

        private const float _reachTolerance = 1e-4f;

        public static TwoBoneIkResult Solve(Vector3 root, Vector3 mid, Vector3 tip, Vector3 pole, Vector3 target)
        {
            RequireFinite(root, nameof(root));
            RequireFinite(mid, nameof(mid));
            RequireFinite(tip, nameof(tip));
            RequireFinite(pole, nameof(pole));
            RequireFinite(target, nameof(target));

            var upper = mid - root;
            var lower = tip - mid;
            var upperLength = upper.Length();
            var lowerLength = lower.Length();
            if (!(upperLength > _minBoneLength))
            {
                throw new ArgumentException(nameof(mid) + " must not overlap " + nameof(root), nameof(mid));
            }

            if (!(lowerLength > _minBoneLength))
            {
                throw new ArgumentException(nameof(tip) + " must not overlap " + nameof(mid), nameof(tip));
            }

            var toTarget = target - root;
            var targetDistance = toTarget.Length();
            var minReach = Math.Abs(upperLength - lowerLength);
            var maxReach = upperLength + lowerLength;
            var reached = targetDistance >= minReach - _reachTolerance && targetDistance <= maxReach + _reachTolerance;
            var reach = Math.Max(minReach, Math.Min(maxReach, targetDistance));

            var bend = BendAtMid(upper, lower, upperLength, lowerLength, reach, pole - root);
            var bentReach = upper + Vector3.Transform(lower, bend);

            Vector3 aimDirection;
            if (targetDistance > _minBoneLength)
            {
                aimDirection = toTarget / targetDistance;
            }
            else if (bentReach.Length() > _minBoneLength)
            {
                // 目標が付け根に重なると向きが決まらないので、今の先の向きのまま縮める。
                aimDirection = Vector3.Normalize(bentReach);
            }
            else
            {
                aimDirection = upper / upperLength;
            }

            var aim = FromTo(bentReach, aimDirection);
            var twist = TwistTowardPole(Vector3.Transform(upper, aim), pole - root, aimDirection);
            var rootRotation = Quaternion.Normalize(twist * aim);
            var midRotation = Quaternion.Normalize(rootRotation * bend * Quaternion.Conjugate(rootRotation));

            var midPosition = root + Vector3.Transform(upper, rootRotation);
            var tipPosition = midPosition + Vector3.Transform(lower, Quaternion.Normalize(rootRotation * bend));
            return new TwoBoneIkResult(rootRotation, midRotation, midPosition, tipPosition, reached);
        }

        public static Quaternion FromTo(Vector3 from, Vector3 to)
        {
            var fromLength = from.Length();
            var toLength = to.Length();
            if (!(fromLength > _minBoneLength) || !(toLength > _minBoneLength))
            {
                return Quaternion.Identity;
            }

            var u = from / fromLength;
            var v = to / toLength;
            var dot = Vector3.Dot(u, v);

            // 正反対の向きでは外積が 0 になり軸が決まらないので、直交する軸で半回転させる。
            if (dot < -1f + 1e-6f)
            {
                return Quaternion.CreateFromAxisAngle(AnyPerpendicular(u), (float)Math.PI);
            }

            var axis = Vector3.Cross(u, v);
            return Quaternion.Normalize(new Quaternion(axis.X, axis.Y, axis.Z, 1f + dot));
        }

        private static Quaternion BendAtMid(Vector3 upper, Vector3 lower, float upperLength, float lowerLength, float reach, Vector3 toPole)
        {
            var currentInterior = AngleBetween(-upper, lower);
            var cosine = (upperLength * upperLength + lowerLength * lowerLength - reach * reach) / (2f * upperLength * lowerLength);
            var desiredInterior = (float)Math.Acos(Math.Max(-1f, Math.Min(1f, cosine)));

            var hinge = Vector3.Cross(upper, lower);
            if (hinge.Length() <= _parallelSine * upperLength * lowerLength)
            {
                // 伸びきった脚は今の曲がりから軸が取れないので、膝が pole の側へ出る向きの軸を pole から作る。
                var polePerpendicular = Perpendicular(toPole, upper / upperLength);
                hinge = polePerpendicular.Length() > _minBoneLength
                    ? Vector3.Cross(polePerpendicular, upper)
                    : AnyPerpendicular(upper);
            }

            return Quaternion.CreateFromAxisAngle(Vector3.Normalize(hinge), currentInterior - desiredInterior);
        }

        private static Quaternion TwistTowardPole(Vector3 aimedUpper, Vector3 toPole, Vector3 axis)
        {
            var midSide = Perpendicular(aimedUpper, axis);
            var poleSide = Perpendicular(toPole, axis);
            if (!(midSide.Length() > _minBoneLength) || !(poleSide.Length() > _minBoneLength))
            {
                return Quaternion.Identity;
            }

            var angle = (float)Math.Atan2(Vector3.Dot(Vector3.Cross(midSide, poleSide), axis), Vector3.Dot(midSide, poleSide));
            return Quaternion.CreateFromAxisAngle(axis, angle);
        }

        // acos は 0 度と 180 度の近くで桁が落ちるので、外積と内積の atan2 で角度を取る。
        private static float AngleBetween(Vector3 a, Vector3 b)
        {
            return (float)Math.Atan2(Vector3.Cross(a, b).Length(), Vector3.Dot(a, b));
        }

        private static Vector3 Perpendicular(Vector3 value, Vector3 unitAxis)
        {
            return value - unitAxis * Vector3.Dot(value, unitAxis);
        }

        private static Vector3 AnyPerpendicular(Vector3 value)
        {
            var axis = Math.Abs(value.X) < 0.9f * value.Length() ? Vector3.UnitX : Vector3.UnitZ;
            return Vector3.Normalize(Vector3.Cross(value, axis));
        }

        private static void RequireFinite(Vector3 value, string paramName)
        {
            if (!IsFinite(value.X) || !IsFinite(value.Y) || !IsFinite(value.Z))
            {
                throw new ArgumentOutOfRangeException(paramName, value, paramName + " must be finite");
            }
        }

        private static bool IsFinite(float value)
        {
            return !float.IsNaN(value) && !float.IsInfinity(value);
        }
    }
}
