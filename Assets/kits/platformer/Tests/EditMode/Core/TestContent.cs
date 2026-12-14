using System;
using System.Collections.Generic;
using GameKit.Core;
using NUnit.Framework;

namespace Platformer.Core.Tests
{
    // テストのマップと内容を組み立てる。部屋は絵の行で書き、上の行が格子の上。
    internal static class TestContent
    {
        public const string GoalId = "g";

        // 定数配列を直接渡すと CA1861 になるので params で受ける
        public static T[] Of<T>(params T[] items)
        {
            return items;
        }

        // どこにもつながらない小さなゴール。マップにはゴールが要るが、着かせないテストで使う。
        public static RoomSpec ClosedGoal()
        {
            return new RoomSpec(GoalId, Of("####", "#..#", "#..#", "####"));
        }

        public static MapSpec Map(string startRoom, Spot start, string goal, params RoomSpec[] rooms)
        {
            return new MapSpec(rooms, startRoom, start, goal);
        }

        public static Content With(MapSpec map, Spec spec = null, EnemyCatalog enemies = null, IReadOnlyList<BehaviorTreeSpec> behaviors = null)
        {
            return new Content(spec ?? Spec.Default, AbilityCatalog.Default, enemies ?? EnemyCatalog.Default, behaviors ?? Brain.DefaultTrees, map);
        }

        // 閉じた 20x10 の部屋。床は 1 行目。
        public static RoomSpec Arena(string id, IReadOnlyList<RoomEnemySpec> enemies = null, IReadOnlyList<PickupSpec> pickups = null)
        {
            return new RoomSpec(
                id,
                Of(
                    "####################",
                    "#..................#",
                    "#..................#",
                    "#..................#",
                    "#..................#",
                    "#..................#",
                    "#..................#",
                    "#..................#",
                    "#..................#",
                    "####################"),
                pickups: pickups,
                enemies: enemies);
        }

        // 左の 10 マスの床と右の 11 マスの床の間に、9 マスの底無しの穴がある 30x10 の部屋。右の端の 1 から 4 行目が出口 east。
        public static RoomSpec PitRoom(string id, string to, string toExit, IReadOnlyList<PickupSpec> pickups = null)
        {
            return new RoomSpec(
                id,
                Of(
                    "##############################",
                    "#............................#",
                    "#............................#",
                    "#............................#",
                    "#............................#",
                    "#.............................",
                    "#.............................",
                    "#.............................",
                    "#.............................",
                    "##########.........###########"),
                exits: new[] { new ExitSpec("east", ExitSide.Right, 1, 4, to, toExit) },
                pickups: pickups);
        }

        // 左の端の 1 から 4 行目が出口 west の 8x8 の部屋。
        public static RoomSpec WestDoorRoom(string id, string to, string toExit)
        {
            return new RoomSpec(
                id,
                Of(
                    "########",
                    "#......#",
                    "#......#",
                    ".......#",
                    ".......#",
                    ".......#",
                    ".......#",
                    "########"),
                exits: new[] { new ExitSpec("west", ExitSide.Left, 1, 4, to, toExit) });
        }

        // 刻み 1 つぶんの秒で 1 フレーム進める。
        public static void Frame(Game game, InputFrame input)
        {
            game.Step(input);
        }

        // Bootstrap と同じく、描画の 1 フレームの秒を固定の刻みに直し、刻みの進まなかったフレームの押し始めを次の刻みへ持ち越して進める。
        public static FrameClock<InputFrame> Clock(Game game)
        {
            return new FrameClock<InputFrame>(
                game.Spec.StepsPerSecond,
                game.Spec.MaxStepsPerFrame,
                (input, presses) => input.WithPresses(presses),
                () => game.Outcome == Outcome.None,
                input => game.Step(input));
        }

        public static int Frame(FrameClock<InputFrame> clock, InputFrame input, double deltaSeconds)
        {
            return clock.Advance(input, input.Presses, deltaSeconds);
        }

        public static void Frames(Game game, InputFrame input, int frames)
        {
            for (var i = 0; i < frames && game.Outcome == Outcome.None; i++)
            {
                Frame(game, input);
            }
        }

        // 足場の端まで走って跳び、上がりきったところでダッシュを押す。ダッシュの能力が無ければダッシュは何もしない。
        public static Func<Game, InputFrame> JumpThePit(float jumpAtX)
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

        // decide の入力で、部屋が until になるか勝ち負けが決まるまで進める。
        public static void Drive(Game game, string until, Func<Game, InputFrame> decide, Action<Game> afterEachFrame = null, int maxFrames = 3000)
        {
            for (var i = 0; i < maxFrames; i++)
            {
                if (game.Room.Id == until || game.Outcome != Outcome.None)
                {
                    return;
                }

                Frame(game, decide(game));
                afterEachFrame?.Invoke(game);
            }

            Assert.Fail("did not reach room '" + until + "' within " + maxFrames + " frames; still in '" + game.Room.Id + "' at " + game.Player.Body.Feet);
        }
    }

    internal sealed class MemoryStorage : ISaveStorage
    {
        public Dictionary<string, string> Slots { get; } = new Dictionary<string, string>(StringComparer.Ordinal);

        public bool FailWrites { get; set; }

        public bool TryRead(string slot, out string text)
        {
            return Slots.TryGetValue(slot, out text);
        }

        public void Write(string slot, string text)
        {
            if (FailWrites)
            {
                throw new System.IO.IOException("the disk is full");
            }

            Slots[slot] = text;
        }

        public void Delete(string slot)
        {
            Slots.Remove(slot);
        }
    }
}
