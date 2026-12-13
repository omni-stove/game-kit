using System;
using GameKit.Core;

namespace Brawler.Core
{
    // 状態キーは絵を作る人が view.json に書く名前なので、FighterState の列挙名ではなく決めた文字列にする。
    // 表に無い状態を近い状態のキーで引き直すのは、止まる・歩く・攻撃・のけぞり・ダウンの絵だけでも全ての状態を見せられるようにするため。
    public static class FighterClips
    {
        public const string IdleKey = "idle";
        public const string WalkKey = "walk";
        public const string RunKey = "run";
        public const string JumpKey = "jump";
        public const string AttackKey = "attack";
        public const string HeldKey = "held";
        public const string HurtKey = "hurt";
        public const string LaunchedKey = "launched";
        public const string DownKey = "down";
        public const string GetUpKey = "getUp";
        public const string DefeatedKey = "defeated";

        public const string MoveSeparator = ".";

        // 技ごとのクリップを引くキー (attack.jab1 など)。
        public static string AttackKeyFor(string moveId)
        {
            var id = SpecGuard.ReferenceId(moveId);
            return id.Length == 0 ? AttackKey : AttackKey + MoveSeparator + id;
        }

        // 状態そのもののキー、近い状態のキー、表の FallbackClipId の順に引く。どれも無ければ空を返し、今のクリップのままにさせる。
        // moveId は攻撃のときだけ見る。
        public static string ClipFor(FlipbookStateMap map, FighterState state, string moveId)
        {
            if (map == null)
            {
                throw new ArgumentNullException(nameof(map));
            }

            string clipId;
            if (state == FighterState.Attacking)
            {
                var key = AttackKeyFor(moveId);
                if (!string.Equals(key, AttackKey, StringComparison.Ordinal) && map.TryGet(key, out clipId))
                {
                    return clipId;
                }
            }

            if (map.TryGet(KeyOf(state), out clipId))
            {
                return clipId;
            }

            var broader = BroaderKeyOf(state);
            if (broader != null && map.TryGet(broader, out clipId))
            {
                return clipId;
            }

            return map.FallbackClipId;
        }

        public static string ClipFor(FlipbookStateMap map, Fighter fighter)
        {
            if (fighter == null)
            {
                throw new ArgumentNullException(nameof(fighter));
            }

            return ClipFor(map, fighter.State, fighter.State == FighterState.Attacking ? fighter.Move?.Id : null);
        }

        public static string KeyOf(FighterState state)
        {
            switch (state)
            {
                case FighterState.Idle:
                    return IdleKey;
                case FighterState.Walking:
                    return WalkKey;
                case FighterState.Running:
                    return RunKey;
                case FighterState.Jumping:
                    return JumpKey;
                case FighterState.Attacking:
                    return AttackKey;
                case FighterState.Held:
                    return HeldKey;
                case FighterState.Hitstun:
                    return HurtKey;
                case FighterState.Launched:
                    return LaunchedKey;
                case FighterState.Down:
                    return DownKey;
                case FighterState.GettingUp:
                    return GetUpKey;
                case FighterState.Defeated:
                    return DefeatedKey;
                default:
                    throw new ArgumentOutOfRangeException(nameof(state), state, "unknown fighter state");
            }
        }

        // 引き直す先が無い状態は null。
        public static string BroaderKeyOf(FighterState state)
        {
            switch (state)
            {
                case FighterState.Running:
                    return WalkKey;
                case FighterState.Held:
                case FighterState.Launched:
                    return HurtKey;
                case FighterState.GettingUp:
                case FighterState.Defeated:
                    return DownKey;
                default:
                    return null;
            }
        }
    }
}
