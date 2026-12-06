using System.Numerics;

namespace RailShooter.Core
{
    // 道筋の上の 1 点と、そこでの前・上・右の向き (どれも長さ 1)。
    public readonly struct RailPose
    {
        public RailPose(Vector3 position, Vector3 forward, Vector3 up, Vector3 right)
        {
            Position = position;
            Forward = forward;
            Up = up;
            Right = right;
        }

        public Vector3 Position { get; }

        public Vector3 Forward { get; }

        public Vector3 Up { get; }

        public Vector3 Right { get; }

        // 横 (右が +x)・縦 (上が +y) と、前へ depth 進んだ所の位置。
        public Vector3 ToWorld(Vector2 offset, float depth)
        {
            return Position + (Right * offset.X) + (Up * offset.Y) + (Forward * depth);
        }

        public Vector2 ToOffset(Vector3 world)
        {
            var d = world - Position;
            return new Vector2(Vector3.Dot(d, Right), Vector3.Dot(d, Up));
        }
    }
}
