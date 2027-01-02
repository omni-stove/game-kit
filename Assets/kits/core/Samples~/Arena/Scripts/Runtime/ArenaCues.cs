using System.Collections.Generic;
using GameKit.Core;
using GameKit.Samples.Arena.Core;

namespace GameKit.Samples.Arena.Runtime
{
    // 試合の出来事のキー。sounds.json と feedback.json の key に書き、同じキーの行があれば鳴らす・揺らす。
    // 手元の機体から見た出来事にするのは、相手の機体の発射や、手元の機体に関わらない当たりまで鳴らすとうるさいため。
    public static class ArenaCues
    {
        // 手元の機体が弾を出した。
        public const string Fire = "fire";

        // 手元の機体の弾が相手に当たった。
        public const string Hit = "hit";

        // 相手の弾が手元の機体に当たった。
        public const string Hurt = "hurt";

        // どれかの機体が転んだ。転んだ被弾では Hit と Hurt の代わりに出す。
        public const string KnockedDown = "knockedDown";

        // 弾が壁や障害物に当たって消えた。
        public const string Blocked = "blocked";

        public const string Won = "won";

        public const string Lost = "lost";

        public const string Draw = "draw";

        public static IReadOnlyList<string> All { get; } = new[] { Fire, Hit, Hurt, KnockedDown, Blocked, Won, Lost, Draw };

        // 出さない当たりは null。
        public static string OfShot(ShotHit hit, DownHit down, int localRobotId)
        {
            switch (down)
            {
                case DownHit.Missed:
                    return null;
                case DownHit.KnockedDown:
                    return KnockedDown;
            }

            if (hit.OwnerId == localRobotId)
            {
                return Hit;
            }

            return hit.TargetId == localRobotId ? Hurt : null;
        }

        // winner が null なら引き分け。
        public static string OfEnd(Side? winner, Side localSide)
        {
            if (!winner.HasValue)
            {
                return Draw;
            }

            return winner.Value == localSide ? Won : Lost;
        }
    }
}
