using System;
using System.Numerics;

namespace GameKit.Core
{
    // カメラの向きから、置いた物に持たせる回転を求める。エンジンの部品はこれを呼んで結果を当てるだけにする。
    public static class CameraFacingRotation
    {
        private const float _minFlatLengthSquared = 1e-8f;

        // current は向けないときにそのまま返す今の回転。
        public static Quaternion Rotation(CameraFacing facing, Quaternion camera, Quaternion current)
        {
            switch (facing)
            {
                case CameraFacing.None:
                    return current;
                case CameraFacing.MatchCamera:
                    return Quaternion.Normalize(Checked(camera, nameof(camera)));
                case CameraFacing.YAxis:
                    return Upright(Quaternion.Normalize(Checked(camera, nameof(camera))));
                default:
                    throw new ArgumentOutOfRangeException(nameof(facing), facing, "unknown camera facing");
            }
        }

        // カメラの前を床に落とした向きへ Y 軸だけで回し、カメラが傾いていても物は傾けない。
        private static Quaternion Upright(Quaternion camera)
        {
            var flat = Flatten(Vector3.Transform(Vector3.UnitZ, camera));

            // 真上か真下を見ると前が床に落ちないので、画面の上の向きを床に落として前にする。
            if (flat.LengthSquared() <= _minFlatLengthSquared)
            {
                flat = Flatten(Vector3.Transform(Vector3.UnitY, camera));
            }

            return CameraShotPose.LookRotation(flat);
        }

        private static Vector3 Flatten(Vector3 direction)
        {
            return new Vector3(direction.X, 0f, direction.Z);
        }

        private static Quaternion Checked(Quaternion rotation, string name)
        {
            var length = rotation.LengthSquared();
            if (!(length > 0f) || float.IsInfinity(length))
            {
                throw new ArgumentOutOfRangeException(name, rotation, name + " must be a finite non-zero rotation");
            }

            return rotation;
        }
    }
}
