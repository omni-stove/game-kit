using System;
using GameKit.Core;

namespace Shmup.Core
{
    // 見た目のコマ送りに渡す状態のキー。どのクリップを流すかは Spec の FlipbookStateMap に任せ、ここは進行の値から状態を選ぶだけにする。
    public static class FlipbookStates
    {
        public const string Idle = "idle";
        public const string BankLeft = "bankLeft";
        public const string BankRight = "bankRight";
        public const string Hit = "hit";
        public const string Down = "down";

        // 状態のキーと同じ Id のクリップを流し、表に無い状態では通常のクリップに戻す。
        public static FlipbookStateMap DefaultMap { get; } = new FlipbookStateMap(
            new[]
            {
                new FlipbookStateClip(Idle, Idle),
                new FlipbookStateClip(BankLeft, BankLeft),
                new FlipbookStateClip(BankRight, BankRight),
                new FlipbookStateClip(Hit, Hit),
                new FlipbookStateClip(Down, Down),
            },
            Idle);

        // やられを被弾より、被弾を傾きより先に見る。続けて起きたときに、後の重い出来事の絵を隠さないため。
        // 傾きは横に動く向きの符号だけで決める。自機の向きは 45 度刻みで、敵の道筋の速さは敵ごとに違い、どちらも傾きの深さを決める量にならないため。
        public static string State(float headingX, bool hit, bool down)
        {
            if (down)
            {
                return Down;
            }

            if (hit)
            {
                return Hit;
            }

            if (headingX < 0f)
            {
                return BankLeft;
            }

            return headingX > 0f ? BankRight : Idle;
        }

        // 被弾は、弾が当たった後の無敵の間とする。点滅と同じ間だけ被弾の絵を見せるため。
        public static string State(Player player)
        {
            if (player == null)
            {
                throw new ArgumentNullException(nameof(player));
            }

            return State(player.Heading.X, player.HitInvulnerability.IsActive, player.Lives == 0);
        }

        // 倒れた敵は進行の一覧から抜けるので、やられは見た目の側が倒れた知らせを受けてから選ぶ。
        public static string State(Enemy enemy, float hitSeconds, bool down)
        {
            if (enemy == null)
            {
                throw new ArgumentNullException(nameof(enemy));
            }

            return State(enemy.Moved.X, enemy.SinceHit < hitSeconds, down);
        }

        // 空を返したら、呼ぶ側は今のクリップのまま流し続ける。
        public static string ClipFor(FlipbookStateMap map, float headingX, bool hit, bool down)
        {
            return ClipFor(map, State(headingX, hit, down));
        }

        public static string ClipFor(FlipbookStateMap map, string stateKey)
        {
            if (map == null)
            {
                throw new ArgumentNullException(nameof(map));
            }

            return map.ClipFor(stateKey) ?? string.Empty;
        }
    }
}
