using System;
using System.Collections.Generic;
using System.Numerics;
using GameKit.Core;
using GameKit.World;

namespace Platformer.Core
{
    // 自機と敵の見た目の状態のキー。Spec.FlipbookStates の stateKey に書く。
    // ゲームの流れを読むだけにし、見た目の側から流れを変えさせない。
    public static class ActorStates
    {
        public const string Idle = "idle";
        public const string Run = "run";
        public const string Jump = "jump";
        public const string Fall = "fall";
        public const string Attack = "attack";
        public const string Defeated = "defeated";

        public static IReadOnlyList<string> All { get; } = new[] { Idle, Run, Jump, Fall, Attack, Defeated };

        // 重なったときは、やられ・攻撃・空中・地上の順に先のものを取る。
        public static string Of(bool defeated, bool attacking, bool grounded, Vector2 velocity)
        {
            if (defeated)
            {
                return Defeated;
            }

            if (attacking)
            {
                return Attack;
            }

            if (!grounded)
            {
                return velocity.Y > 0f ? Jump : Fall;
            }

            return velocity.X != 0f ? Run : Idle;
        }

        public static string Of(Game game)
        {
            if (game == null)
            {
                throw new ArgumentNullException(nameof(game));
            }

            var player = game.Player;
            return Of(game.Health.IsDead, game.IsAttacking, player.Grounded, player.Body.Velocity);
        }

        // 敵は攻撃の構えを持たないので、攻撃にはならない。
        public static string Of(Enemy enemy)
        {
            if (enemy == null)
            {
                throw new ArgumentNullException(nameof(enemy));
            }

            return Of(enemy.IsDead, false, enemy.Body.Touches(BoxContacts.Below), enemy.Body.Velocity);
        }

        // 空なら流すクリップを替えさせない。
        public static string ClipFor(FlipbookStateMap map, string state)
        {
            if (map == null)
            {
                throw new ArgumentNullException(nameof(map));
            }

            return map.ClipFor(state);
        }
    }
}
