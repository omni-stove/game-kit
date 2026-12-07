using System;
using System.Numerics;

namespace RailShooter.Core
{
    // 1 歩の入力。ボタンは押しているかどうかと、押した・離した瞬間のビット (Presses) を持つ。
    // Presses が空でも、押しているかどうかが前の歩と変われば Game が押した・離したと読む。
    public readonly struct InputFrame
    {
        public const int ShotPress = 1;
        public const int ShotRelease = 2;
        public const int RollPress = 4;

        public InputFrame(Vector2 move, Vector2 aim, bool shot, bool roll, bool boost, bool brake, int presses = 0)
        {
            Move = ClampLength(move);
            Aim = ClampLength(aim);
            Shot = shot;
            Roll = roll;
            Boost = boost;
            Brake = brake;
            Presses = presses & (ShotPress | ShotRelease | RollPress);
        }

        public static InputFrame None => default;

        // 長さ 1 までに収める。斜めの入力で速くならないようにするため。
        public Vector2 Move { get; }

        public Vector2 Aim { get; }

        public bool Shot { get; }

        public bool Roll { get; }

        public bool Boost { get; }

        public bool Brake { get; }

        // 押した・離した瞬間をビットにするのは、刻みが進まなかったフレームの押下を core の ButtonLatch で次の刻みまで預けるため。
        // 押しているかどうかだけでは、刻みの間に押して離したボタンが残らない。
        public int Presses { get; }

        public bool ShotPressed => (Presses & ShotPress) != 0;

        public bool ShotReleased => (Presses & ShotRelease) != 0;

        public bool RollPressed => (Presses & RollPress) != 0;

        public InputFrame WithPresses(int presses)
        {
            return new InputFrame(Move, Aim, Shot, Roll, Boost, Brake, presses);
        }

        public InputFrame WithAim(Vector2 aim)
        {
            return new InputFrame(Move, aim, Shot, Roll, Boost, Brake, Presses);
        }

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
