using System;
using System.Numerics;
using GameKit.Core;

namespace GameKit.Samples.Minimal
{
    // MinimalGame は速さを持たないので、1 歩ごとの位置と向きの差から CameraRig に渡す速さを求める。
    public sealed class MinimalCameraMotion
    {
        private static readonly CameraFeelInput _still = new CameraFeelInput(0f, 0f, 0f, false, 0f);

        private Vector3 _lastPosition;
        private Vector3 _lastFacing;
        private bool _placed;

        public MinimalCameraMotion(Vector3 cameraOffset)
        {
            CameraRight = RightOf(cameraOffset);
        }

        // 横の速さはカメラから見た右を正にする。カメラは向きを変えずに追うので、オフセットから一度だけ決める。
        public Vector3 CameraRight { get; }

        public CameraFeelInput Input { get; private set; } = _still;

        public static Vector3 RightOf(Vector3 cameraOffset)
        {
            var forward = new Vector3(-cameraOffset.X, 0f, -cameraOffset.Z);

            // 真上から見下ろすオフセットでは前が決まらないので、ワールドの +X を右とみなす。
            if (forward.LengthSquared() < 1e-8f)
            {
                return Vector3.UnitX;
            }

            forward = Vector3.Normalize(forward);
            return new Vector3(forward.Z, 0f, -forward.X);
        }

        // 飛んだり落ちて戻ったりした後は、その差を速さと読まないよう置き直す。
        public void Reset(Vector3 position, Vector3 facing)
        {
            Require(position, nameof(position));
            Require(facing, nameof(facing));
            _lastPosition = position;
            _lastFacing = facing;
            _placed = true;
            Input = _still;
        }

        public CameraFeelInput Step(Vector3 position, Vector3 facing, float deltaSeconds)
        {
            Require(position, nameof(position));
            Require(facing, nameof(facing));
            if (!(deltaSeconds >= 0f) || float.IsInfinity(deltaSeconds))
            {
                throw new ArgumentOutOfRangeException(nameof(deltaSeconds), deltaSeconds, "deltaSeconds must be finite and not negative");
            }

            if (!_placed)
            {
                Reset(position, facing);
                return Input;
            }

            // 時間が進まない歩では差を割れないので、前の入力のまま置き直す。
            if (deltaSeconds <= 0f)
            {
                _lastPosition = position;
                _lastFacing = facing;
                return Input;
            }

            var moved = position - _lastPosition;
            var horizontal = new Vector3(moved.X, 0f, moved.Z) / deltaSeconds;
            var turnRate = SignedYawDegrees(_lastFacing, facing) / deltaSeconds;
            _lastPosition = position;
            _lastFacing = facing;

            // サンプルは足の運びの位相 (FootstepCadence) を持たないので、接地していないものとして歩きの揺れを出さない。
            Input = new CameraFeelInput(horizontal.Length(), Vector3.Dot(horizontal, CameraRight), turnRate, false, 0f);
            return Input;
        }

        // 上から見て時計回り (右へ曲がる) を正にする。
        private static float SignedYawDegrees(Vector3 from, Vector3 to)
        {
            var a = new Vector2(from.X, from.Z);
            var b = new Vector2(to.X, to.Z);
            if (a.LengthSquared() < 1e-8f || b.LengthSquared() < 1e-8f)
            {
                return 0f;
            }

            var cross = (a.X * b.Y) - (a.Y * b.X);
            var dot = Vector2.Dot(a, b);
            return (float)(-Math.Atan2(cross, dot) * 180.0 / Math.PI);
        }

        private static void Require(Vector3 value, string paramName)
        {
            if (!(IsFinite(value.X) && IsFinite(value.Y) && IsFinite(value.Z)))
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
