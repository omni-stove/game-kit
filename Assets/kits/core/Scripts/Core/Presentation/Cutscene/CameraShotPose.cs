using System;
using System.Collections.Generic;
using System.Numerics;

namespace GameKit.Core
{
    // 1 つのショットの姿勢を、そのショットの頭からの秒数で求める。JSON の CutscenePlayback と Timeline のミキサーが同じ姿勢を出すよう、両方がこれを呼ぶ。
    public static class CameraShotPose
    {
        // 見る先が撮る位置とほぼ重なると向きが決まらないので、その間は目印の向きを使う。
        private const float _minLookDistanceSquared = 1e-8f;

        private const float _degreesToRadians = (float)(Math.PI / 180.0);

        // 引けなかった目印の Id は missingAnchorIds に足す。引けなければ pose は default のまま false を返す。
        public static bool TryEvaluate(
            CameraShot shot,
            float localSeconds,
            float motionScale,
            CutsceneAnchorLookup anchors,
            out CameraPose pose,
            ICollection<string> missingAnchorIds = null)
        {
            if (shot == null)
            {
                throw new ArgumentNullException(nameof(shot));
            }

            if (anchors == null)
            {
                throw new ArgumentNullException(nameof(anchors));
            }

            if (float.IsNaN(localSeconds) || float.IsInfinity(localSeconds))
            {
                throw new ArgumentOutOfRangeException(nameof(localSeconds), localSeconds, nameof(localSeconds) + " must be finite");
            }

            SpecGuard.Fraction(motionScale, nameof(motionScale));

            pose = default;
            if (!TryAnchor(anchors, shot.FromAnchorId, missingAnchorIds, out var from))
            {
                return false;
            }

            var target = Vector3.Zero;
            if (shot.LooksAtAnchor)
            {
                if (!TryAnchor(anchors, shot.LookAtAnchorId, missingAnchorIds, out var lookAt))
                {
                    return false;
                }

                target = lookAt.Position;
            }

            var progress = Math.Max(0f, Math.Min(1f, localSeconds / shot.Seconds));
            var amount = shot.Motion.Amount * progress * motionScale;
            var position = from.Position;
            switch (shot.Motion.Kind)
            {
                case CameraShotMotionKind.Dolly:
                    position += Vector3.Transform(Vector3.UnitZ, Facing(shot, from, position, target)) * amount;
                    break;
                case CameraShotMotionKind.Orbit:
                    position = target + Vector3.Transform(position - target, Yaw(amount));
                    break;
            }

            var rotation = Facing(shot, from, position, target);
            if (shot.Motion.Kind == CameraShotMotionKind.Pan)
            {
                // 目印の傾きに沿わず世界の上の軸で回し、見回すときに水平線が傾かないようにする。
                rotation = Quaternion.Concatenate(rotation, Yaw(amount));
            }

            pose = new CameraPose(position, Quaternion.Normalize(rotation), shot.Fov);
            return true;
        }

        // System.Numerics の Matrix4x4.CreateLookAt は右手系のビュー行列なので、+Z を前、+Y を上とする向きを自分で組む。
        public static Quaternion LookRotation(Vector3 forward)
        {
            if (!(forward.LengthSquared() > _minLookDistanceSquared) || float.IsInfinity(forward.LengthSquared()))
            {
                throw new ArgumentOutOfRangeException(nameof(forward), forward, nameof(forward) + " must be a finite non-zero direction");
            }

            var z = Vector3.Normalize(forward);
            var x = Vector3.Cross(Vector3.UnitY, z);

            // 真上か真下を見ると上の軸と前が重なって横が決まらないので、世界の +X を横にする。
            x = x.LengthSquared() > _minLookDistanceSquared ? Vector3.Normalize(x) : Vector3.UnitX;
            var y = Vector3.Cross(z, x);
            var basis = new Matrix4x4(
                x.X, x.Y, x.Z, 0f,
                y.X, y.Y, y.Z, 0f,
                z.X, z.Y, z.Z, 0f,
                0f, 0f, 0f, 1f);
            return Quaternion.Normalize(Quaternion.CreateFromRotationMatrix(basis));
        }

        private static bool TryAnchor(CutsceneAnchorLookup anchors, string id, ICollection<string> missingAnchorIds, out CutsceneAnchorPose pose)
        {
            if (anchors(id, out pose))
            {
                return true;
            }

            missingAnchorIds?.Add(id);
            return false;
        }

        private static Quaternion Facing(CameraShot shot, CutsceneAnchorPose from, Vector3 position, Vector3 target)
        {
            if (shot.LooksAtAnchor)
            {
                var direction = target - position;
                if (direction.LengthSquared() > _minLookDistanceSquared)
                {
                    return LookRotation(direction);
                }
            }

            return Quaternion.Normalize(from.Rotation);
        }

        private static Quaternion Yaw(float degrees)
        {
            return Quaternion.CreateFromAxisAngle(Vector3.UnitY, degrees * _degreesToRadians);
        }
    }
}
