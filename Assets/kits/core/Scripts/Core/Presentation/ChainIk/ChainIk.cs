using System;
using System.Collections.Generic;
using System.Numerics;

namespace GameKit.Core
{
    // 骨が 3 本以上の鎖は TwoBoneIk の解析解では解けないので、FABRIK で反復して解く。
    // CCD は付け根に近い骨ほど動かず先だけが丸まるので使わない。
    public static class ChainIk
    {
        private const int _minJointCount = 3;

        private const float _minBoneLength = 1e-5f;

        // 骨どうしのなす角の sin がこれより小さければ、まっすぐに伸びているか折り返していて曲げる向きが決まらないとみなす。
        private const float _parallelSine = 1e-4f;

        // まっすぐな鎖へ軸の上の目標を与えると、FABRIK は関節を軸の上で往復させるだけで曲げないので、
        // 曲げる向きへ短い方の骨の長さのこの割合だけ先に寄せておく。
        private const float _straightNudge = 0.01f;

        public static ChainIkResult Solve(IReadOnlyList<Vector3> joints, Vector3 target, Vector3? pole = null, ChainIkSpec spec = null)
        {
            if (joints == null)
            {
                throw new ArgumentNullException(nameof(joints));
            }

            if (joints.Count < _minJointCount)
            {
                throw new ArgumentException(
                    nameof(joints) + " must hold at least " + _minJointCount + " joints (2 bones) but holds " + joints.Count,
                    nameof(joints));
            }

            RequireFinite(target, nameof(target));
            if (pole.HasValue)
            {
                RequireFinite(pole.Value, nameof(pole));
            }

            var settings = spec ?? ChainIkSpec.Default;
            var count = joints.Count;
            var original = new Vector3[count];
            for (var i = 0; i < count; i++)
            {
                original[i] = joints[i];
                RequireFinite(original[i], nameof(joints) + "[" + i + "]");
            }

            var lengths = new float[count - 1];
            var restDirections = new Vector3[count - 1];
            var totalLength = 0f;
            for (var i = 0; i < count - 1; i++)
            {
                var bone = original[i + 1] - original[i];
                var length = bone.Length();
                if (!(length > _minBoneLength) || float.IsInfinity(length))
                {
                    throw new ArgumentException(
                        nameof(joints) + "[" + (i + 1) + "] must be a finite non-zero distance from " + nameof(joints) + "[" + i + "]",
                        nameof(joints));
                }

                lengths[i] = length;
                restDirections[i] = bone / length;
                totalLength += length;
            }

            var positions = (Vector3[])original.Clone();
            var toTarget = target - original[0];
            var targetDistance = toTarget.Length();
            if (targetDistance >= totalLength)
            {
                Stretch(positions, lengths, toTarget / targetDistance);
            }
            else
            {
                Iterate(positions, lengths, restDirections, target, pole, settings);
            }

            var reached = Vector3.Distance(positions[count - 1], target) <= settings.Tolerance;
            return new ChainIkResult(Rotations(original, positions), positions, reached);
        }

        private static void Stretch(Vector3[] positions, float[] lengths, Vector3 direction)
        {
            for (var i = 0; i < lengths.Length; i++)
            {
                positions[i + 1] = positions[i] + direction * lengths[i];
            }
        }

        private static void Iterate(Vector3[] positions, float[] lengths, Vector3[] restDirections, Vector3 target, Vector3? pole, ChainIkSpec spec)
        {
            var last = positions.Length - 1;
            if (Vector3.Distance(positions[last], target) <= spec.Tolerance)
            {
                return;
            }

            var root = positions[0];
            BendStraightJoints(positions, pole);
            for (var iteration = 0; iteration < spec.Iterations; iteration++)
            {
                positions[last] = target;
                for (var i = last - 1; i >= 0; i--)
                {
                    positions[i] = positions[i + 1] - Direction(positions[i + 1] - positions[i], restDirections[i]) * lengths[i];
                }

                positions[0] = root;
                for (var i = 0; i < last; i++)
                {
                    positions[i + 1] = positions[i] + Direction(positions[i + 1] - positions[i], restDirections[i]) * lengths[i];
                }

                if (Vector3.Distance(positions[last], target) <= spec.Tolerance)
                {
                    break;
                }
            }

            // 反復ごとに回すと回した分が次の掃き出しへ引き継がれ、効きが反復回数で決まってしまうので、収束のあとに一度だけ回す。
            if (pole.HasValue && spec.PoleWeight > 0f)
            {
                TurnTowardPole(positions, pole.Value, spec.PoleWeight);
            }
        }

        // 骨の長さは次の反復の付け根からの掃き出しで戻るので、ここでは関節を寄せるだけにする。
        private static void BendStraightJoints(Vector3[] positions, Vector3? pole)
        {
            for (var i = 1; i < positions.Length - 1; i++)
            {
                var inner = positions[i] - positions[i - 1];
                var outer = positions[i + 1] - positions[i];
                var innerLength = inner.Length();
                var outerLength = outer.Length();
                if (Vector3.Cross(inner, outer).Length() > _parallelSine * innerLength * outerLength)
                {
                    continue;
                }

                var axis = inner / innerLength;
                var side = pole.HasValue ? Perpendicular(pole.Value - positions[i - 1], axis) : Vector3.Zero;
                side = side.Length() > _minBoneLength ? Vector3.Normalize(side) : AnyPerpendicular(axis);
                positions[i] += side * (_straightNudge * Math.Min(innerLength, outerLength));
            }
        }

        // 両隣を結ぶ線を軸に関節を回すので、両隣との距離すなわち骨の長さと先端の位置は変わらない。
        private static void TurnTowardPole(Vector3[] positions, Vector3 pole, float weight)
        {
            for (var i = 1; i < positions.Length - 1; i++)
            {
                var axis = positions[i + 1] - positions[i - 1];
                var axisLength = axis.Length();
                if (!(axisLength > _minBoneLength))
                {
                    continue;
                }

                var unitAxis = axis / axisLength;
                var jointSide = Perpendicular(positions[i] - positions[i - 1], unitAxis);
                var poleSide = Perpendicular(pole - positions[i - 1], unitAxis);
                if (!(jointSide.Length() > _minBoneLength) || !(poleSide.Length() > _minBoneLength))
                {
                    continue;
                }

                var angle = (float)Math.Atan2(Vector3.Dot(Vector3.Cross(jointSide, poleSide), unitAxis), Vector3.Dot(jointSide, poleSide));
                var turn = Quaternion.CreateFromAxisAngle(unitAxis, angle * weight);
                positions[i] = positions[i - 1] + Vector3.Transform(positions[i] - positions[i - 1], turn);
            }
        }

        private static Quaternion[] Rotations(Vector3[] original, Vector3[] solved)
        {
            var rotations = new Quaternion[original.Length - 1];
            var parents = Quaternion.Identity;
            for (var i = 0; i < rotations.Length; i++)
            {
                var current = Vector3.Transform(original[i + 1] - original[i], parents);
                var rotation = TwoBoneIk.FromTo(current, solved[i + 1] - solved[i]);
                rotations[i] = rotation;
                parents = Quaternion.Normalize(rotation * parents);
            }

            return rotations;
        }

        // 二つの関節が重なると向きが決まらないので、元の骨の向きを使う。
        private static Vector3 Direction(Vector3 value, Vector3 fallback)
        {
            var length = value.Length();
            return length > _minBoneLength ? value / length : fallback;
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
