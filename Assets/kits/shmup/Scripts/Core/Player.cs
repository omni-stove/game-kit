using System;
using System.Numerics;

namespace Shmup.Core
{
    public sealed class Player
    {
        private const float _degreesPerDirection = 45f;
        private const float _degreesToRadians = MathF.PI / 180f;

        internal Player(Spec spec)
        {
            Spec = spec ?? throw new ArgumentNullException(nameof(spec));
            Position = spec.PlayerStart;
            Lives = spec.Lives;
            Bombs = spec.Bombs;
        }

        public Spec Spec { get; }

        public Vector2 Position { get; internal set; }

        public int Lives { get; internal set; }

        public int Bombs { get; internal set; }

        public bool Focused { get; internal set; }

        public float InvincibleSeconds { get; internal set; }

        public float BombSeconds { get; internal set; }

        public bool IsBombing => BombSeconds > 0f;

        public bool IsInvincible => AlwaysInvincible || InvincibleSeconds > 0f;

        // 練習やデバッグのために被弾しなくする。
        public bool AlwaysInvincible { get; set; }

        // 倒した量に関わらず、スティックを倒した向きを 45 度刻みにそろえ、倒した長さが遊びを超えれば決まった速さで動かす。
        // 弾を避けるのに要る細かい位置合わせを、スティックの倒し具合ではなく低速移動で行わせるため。
        public static Vector2 Direction(Vector2 move, float deadZone)
        {
            var length = move.Length();
            if (!(length > deadZone) || float.IsInfinity(length))
            {
                return Vector2.Zero;
            }

            var degrees = MathF.Atan2(move.Y, move.X) / _degreesToRadians;
            var snapped = MathF.Round(degrees / _degreesPerDirection) * _degreesPerDirection * _degreesToRadians;
            var x = MathF.Cos(snapped);
            var y = MathF.Sin(snapped);

            // cos と sin は 90 度の倍数でも 0 にならず、ごくわずかに斜めへずれるので、小さい値を 0 にそろえる。
            return new Vector2(MathF.Abs(x) < 1e-6f ? 0f : x, MathF.Abs(y) < 1e-6f ? 0f : y);
        }

        internal void Move(InputFrame input, float stepSeconds)
        {
            Focused = input.Focus;
            var speed = Focused ? Spec.FocusSpeed : Spec.MoveSpeed;
            var next = Position + (Direction(input.Move, Spec.StickDeadZone) * (speed * stepSeconds));
            var edge = Spec.PlayerEdge;
            Position = new Vector2(
                Math.Clamp(next.X, edge, Spec.FieldWidth - edge),
                Math.Clamp(next.Y, edge, Spec.FieldHeight - edge));
        }

        internal void Tick(float stepSeconds)
        {
            InvincibleSeconds = Math.Max(0f, InvincibleSeconds - stepSeconds);
            BombSeconds = Math.Max(0f, BombSeconds - stepSeconds);
        }
    }
}
