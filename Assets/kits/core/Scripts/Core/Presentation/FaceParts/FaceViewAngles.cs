using System;
using System.Numerics;

namespace GameKit.Core
{
    // 顔から見たカメラの向き (度)。Yaw はキャラ自身の右にカメラがあると正、真後ろで ±180。Pitch は顔より上にあると正。
    public readonly struct FaceViewAngles : IEquatable<FaceViewAngles>
    {
        public const float MaxYaw = 180f;
        public const float MaxPitch = 90f;

        private const float _radiansToDegrees = (float)(180.0 / Math.PI);

        public FaceViewAngles(float yaw, float pitch)
        {
            if (!(yaw >= -MaxYaw && yaw <= MaxYaw))
            {
                throw new ArgumentOutOfRangeException(nameof(yaw), yaw, nameof(yaw) + " must be between -180 and 180");
            }

            if (!(pitch >= -MaxPitch && pitch <= MaxPitch))
            {
                throw new ArgumentOutOfRangeException(nameof(pitch), pitch, nameof(pitch) + " must be between -90 and 90");
            }

            Yaw = yaw;
            Pitch = pitch;
        }

        public static FaceViewAngles Front => default;

        public float Yaw { get; }

        public float Pitch { get; }

        // 右は Cross(up, forward) で求める。Unity の左手系でもこの式で +X が右になり、System.Numerics の Cross も同じ式なので、どちらの座標から渡しても右が合う。
        public static FaceViewAngles Of(Vector3 facePosition, Vector3 faceForward, Vector3 faceUp, Vector3 cameraPosition)
        {
            var forward = Normalized(faceForward, nameof(faceForward));
            var right = Vector3.Cross(faceUp, forward);
            if (!(right.LengthSquared() > 1e-12f))
            {
                throw new ArgumentException(nameof(faceUp) + " must not be zero or parallel to " + nameof(faceForward), nameof(faceUp));
            }

            right = Vector3.Normalize(right);
            var up = Vector3.Cross(forward, right);

            var toCamera = cameraPosition - facePosition;
            if (!IsFinite(toCamera))
            {
                throw new ArgumentException("positions must be finite", nameof(cameraPosition));
            }

            // 顔とカメラが重なると向きが決まらない。どの絵も出せるが、正面の絵がいちばん破綻が少ない。
            if (!(toCamera.LengthSquared() > 1e-12f))
            {
                return Front;
            }

            var x = Vector3.Dot(toCamera, right);
            var y = Vector3.Dot(toCamera, up);
            var z = Vector3.Dot(toCamera, forward);
            var yaw = (float)Math.Atan2(x, z) * _radiansToDegrees;
            var pitch = (float)Math.Atan2(y, Math.Sqrt((x * x) + (z * z))) * _radiansToDegrees;
            return new FaceViewAngles(Clamp(yaw, MaxYaw), Clamp(pitch, MaxPitch));
        }

        public static bool operator ==(FaceViewAngles left, FaceViewAngles right)
        {
            return left.Equals(right);
        }

        public static bool operator !=(FaceViewAngles left, FaceViewAngles right)
        {
            return !left.Equals(right);
        }

        public bool Equals(FaceViewAngles other)
        {
            return Yaw.Equals(other.Yaw) && Pitch.Equals(other.Pitch);
        }

        public override bool Equals(object obj)
        {
            return obj is FaceViewAngles other && Equals(other);
        }

        public override int GetHashCode()
        {
            return (Yaw.GetHashCode() * 397) ^ Pitch.GetHashCode();
        }

        public override string ToString()
        {
            return "yaw=" + Yaw.ToString("0.#", System.Globalization.CultureInfo.InvariantCulture)
                + " pitch=" + Pitch.ToString("0.#", System.Globalization.CultureInfo.InvariantCulture);
        }

        private static Vector3 Normalized(Vector3 value, string paramName)
        {
            if (!IsFinite(value) || !(value.LengthSquared() > 1e-12f))
            {
                throw new ArgumentException(paramName + " must be a finite non-zero direction", paramName);
            }

            return Vector3.Normalize(value);
        }

        // 丸めの誤差で 180 をわずかに超えても範囲外として断らない。
        private static float Clamp(float degrees, float limit)
        {
            return Math.Max(-limit, Math.Min(limit, degrees));
        }

        private static bool IsFinite(Vector3 value)
        {
            return !float.IsNaN(value.X) && !float.IsInfinity(value.X)
                && !float.IsNaN(value.Y) && !float.IsInfinity(value.Y)
                && !float.IsNaN(value.Z) && !float.IsInfinity(value.Z);
        }
    }
}
