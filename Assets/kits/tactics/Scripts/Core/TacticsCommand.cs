using System;
using System.Globalization;

namespace Tactics.Core
{
    // キーやボタンの型ではなくこの操作を受けるのは、キーボードとパッドとテストのどれからでも同じ手順で TacticsCommander を進めるため。
    // 入力からこれへ写すのは Runtime の役目にする。
    public readonly struct TacticsCommand
    {
        public static readonly TacticsCommand Confirm = new TacticsCommand(TacticsCommandKind.Confirm, 0, 0);

        public static readonly TacticsCommand Cancel = new TacticsCommand(TacticsCommandKind.Cancel, 0, 0);

        public static readonly TacticsCommand EndTurn = new TacticsCommand(TacticsCommandKind.EndTurn, 0, 0);

        private TacticsCommand(TacticsCommandKind kind, int dx, int dy)
        {
            Kind = kind;
            Dx = dx;
            Dy = dy;
        }

        public TacticsCommandKind Kind { get; }

        public int Dx { get; }

        public int Dy { get; }

        // 1 回で 1 マスより先へ飛ばさないのは、押しっぱなしの繰り返しを数える Runtime の側で速さを決めるため。
        public static TacticsCommand Move(int dx, int dy)
        {
            if (dx < -1 || dx > 1)
            {
                throw new ArgumentOutOfRangeException(nameof(dx), dx, "dx must be -1, 0 or 1");
            }

            if (dy < -1 || dy > 1)
            {
                throw new ArgumentOutOfRangeException(nameof(dy), dy, "dy must be -1, 0 or 1");
            }

            return new TacticsCommand(TacticsCommandKind.Move, dx, dy);
        }

        public override string ToString()
        {
            return Kind == TacticsCommandKind.Move
                ? "Move(" + Dx.ToString(CultureInfo.InvariantCulture) + ", " + Dy.ToString(CultureInfo.InvariantCulture) + ")"
                : Kind.ToString();
        }
    }
}
