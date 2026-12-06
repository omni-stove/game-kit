using System;
using System.Numerics;

namespace GameKit.Core
{
    public readonly struct CameraFeelSample : IEquatable<CameraFeelSample>
    {
        public static CameraFeelSample Zero => default;

        public CameraFeelSample(float fovBoost, float roll, Vector3 positionOffset, Vector3 rotationOffset)
        {
            FovBoost = fovBoost;
            Roll = roll;
            PositionOffset = positionOffset;
            RotationOffset = rotationOffset;
        }

        public float FovBoost { get; }

        public float Roll { get; }

        public Vector3 PositionOffset { get; }

        public Vector3 RotationOffset { get; }

        public bool IsZero => FovBoost == 0f && Roll == 0f && PositionOffset == Vector3.Zero && RotationOffset == Vector3.Zero;

        public bool Equals(CameraFeelSample other)
        {
            return FovBoost.Equals(other.FovBoost)
                && Roll.Equals(other.Roll)
                && PositionOffset.Equals(other.PositionOffset)
                && RotationOffset.Equals(other.RotationOffset);
        }

        public override bool Equals(object obj)
        {
            return obj is CameraFeelSample other && Equals(other);
        }

        public static bool operator ==(CameraFeelSample left, CameraFeelSample right)
        {
            return left.Equals(right);
        }

        public static bool operator !=(CameraFeelSample left, CameraFeelSample right)
        {
            return !left.Equals(right);
        }

        public override int GetHashCode()
        {
            unchecked
            {
                var hash = FovBoost.GetHashCode();
                hash = (hash * 397) ^ Roll.GetHashCode();
                hash = (hash * 397) ^ PositionOffset.GetHashCode();
                return (hash * 397) ^ RotationOffset.GetHashCode();
            }
        }
    }
}
