using System;
using System.Numerics;

namespace RailShooter.Core
{
    // 1 歩の入力。ボタンは押しているかどうかだけを持ち、押した・離した瞬間は Game が前の歩と比べて決める。
    public readonly struct InputFrame
    {
        public InputFrame(Vector2 move, Vector2 aim, bool shot, bool roll, bool boost, bool brake)
        {
            Move = ClampLength(move);
            Aim = ClampLength(aim);
            Shot = shot;
            Roll = roll;
            Boost = boost;
            Brake = brake;
        }

        public static InputFrame None => default;

        // 長さ 1 までに収める。斜めの入力で速くならないようにするため。
        public Vector2 Move { get; }

        public Vector2 Aim { get; }

        public bool Shot { get; }

        public bool Roll { get; }

        public bool Boost { get; }

        public bool Brake { get; }

        private static Vector2 ClampLength(Vector2 value)
        {
            if (float.IsNaN(value.X) || float.IsNaN(value.Y) || float.IsInfinity(value.X) || float.IsInfinity(value.Y))
            {
                throw new ArgumentException("an input direction must be finite", nameof(value));
            }

            var length = value.Length();
            return length > 1f ? value / length : value;
        }
    }
}
