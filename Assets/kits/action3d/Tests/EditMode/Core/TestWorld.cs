using System;
using System.Collections.Generic;
using System.IO;
using System.Numerics;
using GameKit.Core;
using GameKit.World;
using NUnit.Framework;

namespace Action3D.Core.Tests
{
    // Game のテストで使うステージと内容。床の上面は y = 0 に置き、どのステージも足元 (0, 0, 0) から始める。
    internal static class TestWorld
    {
        public const string HubId = "hub";

        // 敵の Step を見たいテストで使う、動かない敵の種類。
        public const string DummyId = "dummy";
        public const string SpikyId = "spiky";

        public static readonly Aabb3 Floor = Stages.Box(-30f, -1f, -30f, 30f, 0f, 30f);

        // 扉はハブの奥 (+Z) に横へ並べ、i 番目の扉は x = 4i から 2 の幅で置く。
        public static Aabb3 DoorArea(int index)
        {
            return Stages.Box(index * 4f, 0f, 10f, (index * 4f) + 2f, 3f, 11f);
        }

        // 扉の中に足元を置く位置。
        public static Vector3 InsideDoor(int index)
        {
            return new Vector3((index * 4f) + 1f, 0f, 10.5f);
        }

        public static StageSpec Hub(params DoorSpec[] doors)
        {
            return new StageSpec(HubId, Vector3.Zero, blocks: new[] { Floor }, doors: doors);
        }

        public static StageSpec Level(string id, PickupSpec[] stars, PickupSpec[] coins = null, PlacedEnemySpec[] enemies = null, Checkpoint[] checkpoints = null)
        {
            return new StageSpec(id, Vector3.Zero, blocks: new[] { Floor }, stars: stars, coins: coins, enemies: enemies, checkpoints: checkpoints);
        }

        public static PickupSpec Star(string id, float x, float z)
        {
            return new PickupSpec(id, new Vector3(x, 1f, z));
        }

        public static EnemyCatalog Enemies()
        {
            return new EnemyCatalog(new[]
            {
                new EnemySpec(DummyId, patrolSpeed: 0f, chaseSpeed: 0f, sightRange: 0f, stompable: true, damage: 1),
                new EnemySpec(SpikyId, patrolSpeed: 0f, chaseSpeed: 0f, sightRange: 0f, stompable: false, damage: 1),
            });
        }

        public static Content With(Spec spec, params StageSpec[] stages)
        {
            return new Content(spec ?? Spec.Default, Enemies(), new WorldSpec(HubId, stages));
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

        // 足元を置いて 1 フレーム進める。扉・星・コインに体を重ねるのに使う。
        public static void PlaceAndStep(Game game, Vector3 feet)
        {
            game.Player.Place(feet);
            Frame(game, InputFrame.None);
        }

        // ハブの index 番目の扉から入り、星の位置に体を置いて取る。取るとハブへ戻る。
        public static void FetchStar(Game game, int door, PickupSpec star)
        {
            Assert.That(game.Current.Id, Is.EqualTo(HubId));
            PlaceAndStep(game, InsideDoor(door));
            Assert.That(game.Current.Id, Is.Not.EqualTo(HubId), "went through door " + door);
            PlaceAndStep(game, new Vector3(star.At.X, 0f, star.At.Z));
            Assert.That(game.IsStarTaken(star.Id), Is.True, star.Id);
        }

        // 同じ入力で、until が true になるか勝ち負けが決まるまで進める。
        public static void Until(Game game, Func<Game, bool> until, InputFrame input, int maxFrames = 1200)
        {
            for (var i = 0; i < maxFrames; i++)
            {
                if (until(game) || game.Outcome != Outcome.None)
                {
                    return;
                }

                Frame(game, input);
            }

            Assert.Fail("the condition was not met within " + maxFrames + " frames; the player is at " + game.Player.Feet + " in '" + game.Current.Id + "'");
        }
    }

    internal sealed class MemoryStorage : ISaveStorage
    {
        public Dictionary<string, string> Slots { get; } = new Dictionary<string, string>(StringComparer.Ordinal);

        public bool FailWrites { get; set; }

        public bool FailReads { get; set; }

        public bool TryRead(string slot, out string text)
        {
            if (FailReads)
            {
                throw new IOException("the disk is unreadable");
            }

            return Slots.TryGetValue(slot, out text);
        }

        public void Write(string slot, string text)
        {
            if (FailWrites)
            {
                throw new IOException("the disk is full");
            }

            Slots[slot] = text;
        }

        public void Delete(string slot)
        {
            Slots.Remove(slot);
        }
    }
}
