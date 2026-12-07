using System;
using System.Collections.Generic;
using GameKit.World;
using NUnit.Framework;
using Platformer.Core;
using Platformer.Samples.Demo.Editor;

namespace Platformer.Samples.Demo.Tests
{
    // サンプルのマップを、能力を取る順に進めばゴールに着くかを確かめる。JSON の書き換えだけで遊べるマップになっているかは、通して進めないと分からないため。
    // 敵は部屋に入るたびに倒しておき、能力で越える所だけを確かめる。
    public sealed class DemoRouteTests
    {
        private const int _maxFramesPerRoom = 3000;

        [Test]
        public void TakingTheAbilitiesInOrderReachesTheGoal()
        {
            var content = DemoSceneBuilder.LoadContent();
            var lines = new List<string>();
            var game = new Game(content, log: lines.Add);
            var gained = new List<string>();
            game.AbilityGained += (ability, pickup) => gained.Add(ability.Id);
            Quiet(game);

            // 跳ぶ位置 (8.5・9.8) は、サンプルの動きの調整値をキットと同じにし、段差・穴・縦穴の形もキットの塔・穴・縦穴と同じにしているので、
            // キットの ShippedContentTests と同じ値で越えられる。動きの値や段差の形を変えたら、ここも合わせて直す。
            Drive(game, "bluff", g => new InputFrame(1f, false, false, false));
            Assert.That(gained, Is.EqualTo(Of(AbilityCatalog.DoubleJumpId)));

            Drive(game, "chasm", ClimbTheLedge(8.5f));
            Assert.That(gained, Is.EqualTo(Of(AbilityCatalog.DoubleJumpId, AbilityCatalog.DashId)));

            Drive(game, "chimney", JumpThePit(9.8f));
            Assert.That(gained, Is.EqualTo(DemoDataTests.AbilityOrder));

            Drive(game, DemoDataTests.GoalRoomId, ClimbTheShaft());

            Assert.That(game.Room.Id, Is.EqualTo(DemoDataTests.GoalRoomId));
            Assert.That(game.Outcome, Is.EqualTo(Outcome.Won));
            Assert.That(game.LastSave, Is.Not.Null);
            Assert.That(game.LastSave.Room, Is.EqualTo("chasm"));
            // chasm-save (23 列) は壁ジャンプの取得物 (27 列) より手前なので、セーブには壁ジャンプが入らない。
            Assert.That(game.LastSave.Abilities, Is.EquivalentTo(Of(AbilityCatalog.DoubleJumpId, AbilityCatalog.DashId)));
            Assert.That(lines[lines.Count - 1], Does.StartWith(Log.Tag + " Won in "));
        }

        private static void Drive(Game game, string until, Func<Game, InputFrame> decide)
        {
            for (var i = 0; i < _maxFramesPerRoom; i++)
            {
                if (game.Room.Id == until || game.Outcome != Outcome.None)
                {
                    Assert.That(game.Outcome, Is.Not.EqualTo(Outcome.Lost), "lost in '" + game.Room.Id + "' at " + game.Player.Body.Feet);
                    return;
                }

                game.Step(decide(game), game.Spec.StepSeconds);
                Quiet(game);
            }

            Assert.Fail("did not reach room '" + until + "' within " + _maxFramesPerRoom + " frames; still in '" + game.Room.Id + "' at " + game.Player.Body.Feet);
        }

        private static Func<Game, InputFrame> ClimbTheLedge(float jumpAtX)
        {
            var jumped = false;
            var doubled = false;
            return game =>
            {
                var player = game.Player;
                var press = false;
                if (!jumped && player.Grounded && player.Body.Feet.X >= jumpAtX)
                {
                    press = true;
                    jumped = true;
                }
                else if (jumped && !doubled && !player.Grounded && player.Body.Velocity.Y <= 0f)
                {
                    press = true;
                    doubled = true;
                }

                return new InputFrame(1f, press, true, false);
            };
        }

        private static Func<Game, InputFrame> JumpThePit(float jumpAtX)
        {
            var jumped = false;
            var dashed = false;
            return game =>
            {
                var player = game.Player;
                var press = false;
                var dash = false;
                if (!jumped && player.Grounded && player.Body.Feet.X >= jumpAtX)
                {
                    press = true;
                    jumped = true;
                }
                else if (jumped && !dashed && !player.Grounded && player.Body.Velocity.Y <= 0f)
                {
                    dash = true;
                    dashed = true;
                }

                return new InputFrame(1f, press, true, dash);
            };
        }

        private static Func<Game, InputFrame> ClimbTheShaft()
        {
            var phase = 0;
            var toward = 1;
            return game =>
            {
                var player = game.Player;
                var press = false;
                if (phase == 0)
                {
                    if (player.Grounded && player.Body.Touches(BoxContacts.Right))
                    {
                        press = true;
                        phase = 1;
                    }
                }
                else if (phase == 1)
                {
                    if (!player.Grounded && player.Body.Velocity.Y <= 0f)
                    {
                        press = true;
                        toward = -1;
                        phase = 2;
                    }
                }
                else if (player.Body.Touches(toward > 0 ? BoxContacts.Right : BoxContacts.Left))
                {
                    press = true;
                    toward = -toward;
                }

                return new InputFrame(toward, press, true, false);
            };
        }

        private static void Quiet(Game game)
        {
            foreach (var enemy in game.Enemies)
            {
                enemy.Health.TakeDamage(enemy.Health.Current);
            }
        }

        // 定数配列を直接渡すと CA1861 になるので params で受ける
        private static T[] Of<T>(params T[] items)
        {
            return items;
        }
    }
}
