using System;
using System.Collections.Generic;
using System.Globalization;
using System.Numerics;
using GameKit.World;

namespace GameKit.Core
{
    // 自分の後ろ、対象の真ん中と結んだ線の延長にカメラを置き、自分と対象をまとめた箱の真ん中を見る。Spec の Distance と Height を最も近い置き場所とし、
    // 自分と対象の足元と頭が画面の端から FitMargin の内側に入りきらなければ、同じ見下ろしの角度のまま引く。
    public sealed class CameraFramingModel
    {
        public const float DefaultAspect = 16f / 9f;

        private const float _minLookDistanceSquared = 1e-8f;

        private const float _degreesToRadians = (float)(Math.PI / 180.0);

        public CameraFramingModel(CameraFramingSpec spec)
        {
            Spec = spec ?? throw new ArgumentNullException(nameof(spec));
        }

        public CameraFramingSpec Spec { get; }

        // own と targets は足元の点。ownFacing は自分と対象の真ん中が重なって後ろが決まらないときと、対象が無いときに使う。
        // aspect が正の有限の値でなければ DefaultAspect で収める。areaHalfWidth・areaHalfDepth は原点を真ん中にした床の半分の広さで、カメラをその内側に留める。
        public CameraPose Frame(
            Vector3 own,
            Vector3 ownFacing,
            IReadOnlyList<Vector3> targets,
            float verticalFovDegrees,
            float aspect,
            float areaHalfWidth = float.PositiveInfinity,
            float areaHalfDepth = float.PositiveInfinity)
        {
            if (targets == null)
            {
                throw new ArgumentNullException(nameof(targets));
            }

            SpecGuard.Finite(own, nameof(own));
            for (var i = 0; i < targets.Count; i++)
            {
                if (!SpecGuard.IsFinite(targets[i]))
                {
                    throw new ArgumentOutOfRangeException(
                        nameof(targets), targets[i], "target " + i.ToString(CultureInfo.InvariantCulture) + " must have finite components");
                }
            }

            if (!(verticalFovDegrees > 0f && verticalFovDegrees < 180f))
            {
                throw new ArgumentOutOfRangeException(nameof(verticalFovDegrees), verticalFovDegrees, "the field of view must be between 0 and 180 degrees");
            }

            if (!(areaHalfWidth >= 0f))
            {
                throw new ArgumentOutOfRangeException(nameof(areaHalfWidth), areaHalfWidth, nameof(areaHalfWidth) + " must be 0 or more");
            }

            if (!(areaHalfDepth >= 0f))
            {
                throw new ArgumentOutOfRangeException(nameof(areaHalfDepth), areaHalfDepth, nameof(areaHalfDepth) + " must be 0 or more");
            }

            if (!(aspect > 0f) || float.IsInfinity(aspect))
            {
                aspect = DefaultAspect;
            }

            var min = own;
            var max = own;
            var sum = Vector3.Zero;
            for (var i = 0; i < targets.Count; i++)
            {
                min = Vector3.Min(min, targets[i]);
                max = Vector3.Max(max, targets[i]);
                sum += targets[i];
            }

            Vector3 back;
            if (targets.Count == 0 || !WorldGeometry.TryHorizontalDirection(own - (sum / targets.Count), out back))
            {
                if (!WorldGeometry.TryHorizontalDirection(-ownFacing, out back))
                {
                    back = -Vector3.UnitZ;
                }
            }

            var up = Vector3.UnitY * Spec.TargetHeight;
            var focus = (min + max + up) * 0.5f;
            var tanY = TanHalfAngle(verticalFovDegrees) * Spec.FitMargin;
            var tanX = tanY * aspect;

            var pose = default(CameraPose);
            for (var step = 0; step <= Spec.MaxPullSteps; step++)
            {
                var scale = 1f + (step * Spec.PullStep);
                var position = own + (back * (Spec.Distance * scale)) + (Vector3.UnitY * (Spec.Height * scale));

                // 壁の外に出ると壁の外側の面が自分と対象を隠すので、床の内側に押し戻す。足りない分は引く段が高さで補う。
                position.X = Math.Max(-areaHalfWidth, Math.Min(areaHalfWidth, position.X));
                position.Z = Math.Max(-areaHalfDepth, Math.Min(areaHalfDepth, position.Z));
                var look = focus - position;
                var rotation = CameraShotPose.LookRotation(look.LengthSquared() > _minLookDistanceSquared ? look : -back);
                pose = new CameraPose(position, rotation, verticalFovDegrees);
                if (SeesAll(pose, own, up, targets, tanX, tanY) || Spec.PullStep == 0f)
                {
                    return pose;
                }
            }

            return pose;
        }

        // 点が pose の画角と Spec の FitMargin の内側に見えるか。aspect の扱いは Frame と同じ。
        public bool Sees(CameraPose pose, Vector3 point, float aspect)
        {
            if (!(pose.Fov > 0f && pose.Fov < 180f))
            {
                throw new ArgumentOutOfRangeException(nameof(pose), pose.Fov, "the pose's field of view must be between 0 and 180 degrees");
            }

            if (!(aspect > 0f) || float.IsInfinity(aspect))
            {
                aspect = DefaultAspect;
            }

            var tanY = TanHalfAngle(pose.Fov) * Spec.FitMargin;
            return Sees(pose, point, tanY * aspect, tanY);
        }

        // 点がカメラの前にあり、上下左右とも見える角度の内側にあるか。端の上は見えるとする。
        public static bool Sees(CameraPose pose, Vector3 point, float tanX, float tanY)
        {
            var local = Vector3.Transform(point - pose.Position, Quaternion.Inverse(pose.Rotation));
            return local.Z > 0f && Math.Abs(local.X) <= local.Z * tanX && Math.Abs(local.Y) <= local.Z * tanY;
        }

        private static float TanHalfAngle(float degrees)
        {
            return (float)Math.Tan(degrees * 0.5f * _degreesToRadians);
        }

        private static bool SeesAll(CameraPose pose, Vector3 own, Vector3 up, IReadOnlyList<Vector3> targets, float tanX, float tanY)
        {
            if (!Sees(pose, own, tanX, tanY) || !Sees(pose, own + up, tanX, tanY))
            {
                return false;
            }

            for (var i = 0; i < targets.Count; i++)
            {
                if (!Sees(pose, targets[i], tanX, tanY) || !Sees(pose, targets[i] + up, tanX, tanY))
                {
                    return false;
                }
            }

            return true;
        }
    }
}
