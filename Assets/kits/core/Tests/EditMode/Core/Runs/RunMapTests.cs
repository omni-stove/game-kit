using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class RunMapTests
    {
        private static readonly int[] _twoSlots = { 0, 1 };

        private static readonly RunRoomKind[] _fightThenRest =
        {
            new RunRoomKind("fight", 1.0, 1, 1),
            new RunRoomKind("rest", 1.0, 2, 2),
        };

        [TestCase(1)]
        [TestCase(7)]
        [TestCase(-3)]
        public void ASpecWithOneWayToBuildMakesTheMapWrittenHere(int seed)
        {
            var spec = new RunMapSpec(layerCount: 4, minRooms: 2, maxRooms: 2, maxLinks: 1, kinds: _fightThenRest);

            var map = RunMap.Generate(spec, seed, RunUnlockSet.Empty);

            Assert.That(RunFixture.Describe(map), Is.EqualTo("0:start->[1,2] 1:fight->[3] 2:fight->[4] 3:rest->[5] 4:rest->[5] 5:end->[]"));
            Assert.That(map.LayerCount, Is.EqualTo(4));
            Assert.That(map.RoomsIn(2).Select(room => room.Slot), Is.EqualTo(_twoSlots));
        }

        [Test]
        public void TwoLayersLeadFromTheStartStraightToTheEnd()
        {
            var map = RunMap.Generate(new RunMapSpec(layerCount: 2), 11, RunUnlockSet.Empty);

            Assert.That(RunFixture.Describe(map), Is.EqualTo("0:start->[1] 1:end->[]"));
        }

        [Test]
        public void TheSameSeedAndSpecMakeTheSameMap()
        {
            var unlocked = RunFixture.Unlocked(RunFixture.Merchant);
            for (var seed = -20; seed < 80; seed++)
            {
                var first = RunMap.Generate(RunFixture.Spec().Map, seed, unlocked);
                var second = RunMap.Generate(RunFixture.Spec().Map, seed, RunFixture.Unlocked(RunFixture.Merchant));

                Assert.That(RunFixture.Describe(second), Is.EqualTo(RunFixture.Describe(first)), "seed " + seed);
            }
        }

        [Test]
        public void DifferentSeedsMakeDifferentMaps()
        {
            var spec = RunFixture.Spec().Map;
            var maps = Enumerable.Range(0, 20).Select(seed => RunFixture.Describe(RunMap.Generate(spec, seed, RunUnlockSet.Empty))).Distinct().Count();

            Assert.That(maps, Is.GreaterThan(1));
        }

        [TestCase("fixture")]
        [TestCase("default")]
        [TestCase("wide branches")]
        [TestCase("one link each")]
        [TestCase("three links")]
        [TestCase("one middle layer")]
        public void OnManySeedsEveryRoomIsReachedFromTheStartAndLeadsToTheEnd(string name)
        {
            var spec = SpecNamed(name);
            var unlocked = RunFixture.Unlocked(RunFixture.Merchant);
            for (var seed = 0; seed < 1000; seed++)
            {
                var map = RunMap.Generate(spec, seed, spec.Kinds.Any(kind => kind.Unlock.Length > 0) ? unlocked : RunUnlockSet.Empty);
                var at = "seed " + seed + ": " + RunFixture.Describe(map);

                Assert.That(map.LayerCount, Is.EqualTo(spec.LayerCount), at);
                Assert.That(map.Start.Kind, Is.EqualTo(spec.StartKind), at);
                Assert.That(map.End.Kind, Is.EqualTo(spec.EndKind), at);
                Assert.That(map.End.Next, Is.Empty, at);
                Assert.That(Reached(map).Count, Is.EqualTo(map.Rooms.Count), at);
                Assert.That(LeadingToTheEnd(map).Count, Is.EqualTo(map.Rooms.Count), at);
                CheckLayers(spec, map, at);
            }
        }

        [Test]
        public void ARoomKindThatNeedsAnUnlockAppearsOnlyOnceItIsOpen()
        {
            var spec = RunFixture.Spec().Map;
            var lockedShops = 0;
            var openShops = 0;
            for (var seed = 0; seed < 200; seed++)
            {
                lockedShops += RunMap.Generate(spec, seed, RunUnlockSet.Empty).Rooms.Count(room => room.Kind == "shop");
                openShops += RunMap.Generate(spec, seed, RunFixture.Unlocked(RunFixture.Merchant)).Rooms.Count(room => room.Kind == "shop");
            }

            Assert.That(lockedShops, Is.Zero);
            Assert.That(openShops, Is.GreaterThan(0));
        }

        [Test]
        public void DrawingRewardsDoesNotChangeTheMap()
        {
            var spec = RunFixture.Spec();
            var unlocked = RunFixture.Unlocked(RunFixture.Merchant);
            var drawn = RunState.Start(spec, 99, unlocked);
            for (var i = 0; i < 6; i++)
            {
                var offer = drawn.DrawOffer();
                if (offer.Count > 0)
                {
                    drawn.Take(offer[0]);
                }
            }

            var untouched = RunState.Start(spec, 99, unlocked);

            Assert.That(drawn.OffersDrawn, Is.EqualTo(6));
            Assert.That(RunFixture.Describe(drawn.Map), Is.EqualTo(RunFixture.Describe(untouched.Map)));
            Assert.That(RunFixture.Describe(drawn.Map), Is.EqualTo(RunFixture.Describe(RunMap.Generate(spec.Map, 99, unlocked))));
        }

        [Test]
        public void ANarrowLayerBeforeAWideOneIsRefused()
        {
            var e = Assert.Throws<ArgumentOutOfRangeException>(() => new RunMapSpec(minRooms: 2, maxRooms: 5, maxLinks: 2));

            Assert.That(e.ParamName, Is.EqualTo("maxRooms"));
        }

        [Test]
        public void ALayerWithNoKindThatIsAlwaysOpenIsRefused()
        {
            var kinds = new[] { new RunRoomKind("fight", 1.0, 1, 2), new RunRoomKind("shop", 1.0, 3, 3, "merchant") };

            var e = Assert.Throws<ArgumentException>(() => new RunMapSpec(layerCount: 5, kinds: kinds));

            Assert.That(e.ParamName, Is.EqualTo("kinds"));
            Assert.That(e.Message, Does.Contain("layer 3"));
        }

        [Test]
        public void GenerateRefusesMissingArguments()
        {
            Assert.Throws<ArgumentNullException>(() => RunMap.Generate(null, 0, RunUnlockSet.Empty));
            Assert.Throws<ArgumentNullException>(() => RunMap.Generate(RunMapSpec.Default, 0, null));
        }

        private static RunMapSpec SpecNamed(string name)
        {
            switch (name)
            {
                case "fixture":
                    return RunFixture.Spec().Map;
                case "default":
                    return RunMapSpec.Default;
                case "wide branches":
                    return new RunMapSpec(layerCount: 10, minRooms: 1, maxRooms: 5, maxLinks: 5);
                case "one link each":
                    return new RunMapSpec(layerCount: 9, minRooms: 3, maxRooms: 3, maxLinks: 1);
                case "three links":
                    return new RunMapSpec(layerCount: 12, minRooms: 2, maxRooms: 6, maxLinks: 3);
                case "one middle layer":
                    return new RunMapSpec(layerCount: 3, minRooms: 1, maxRooms: 7, maxLinks: 7);
                default:
                    throw new ArgumentException("no spec is named " + name, nameof(name));
            }
        }

        private static HashSet<int> Reached(RunMap map)
        {
            var reached = new HashSet<int> { map.Start.Id };
            var queue = new Queue<int>();
            queue.Enqueue(map.Start.Id);
            while (queue.Count > 0)
            {
                foreach (var next in map.Room(queue.Dequeue()).Next)
                {
                    if (reached.Add(next))
                    {
                        queue.Enqueue(next);
                    }
                }
            }

            return reached;
        }

        // 後ろの部屋から順に、終わりへ進める部屋を集める。道を 1 本ずつ辿ると、層が深いほど数が膨らむため。
        private static HashSet<int> LeadingToTheEnd(RunMap map)
        {
            var leading = new HashSet<int> { map.End.Id };
            for (var id = map.Rooms.Count - 1; id >= 0; id--)
            {
                if (map.Room(id).Next.Any(leading.Contains))
                {
                    leading.Add(id);
                }
            }

            return leading;
        }

        private static void CheckLayers(RunMapSpec spec, RunMap map, string at)
        {
            Assert.That(map.RoomsIn(0).Count, Is.EqualTo(1), at);
            Assert.That(map.RoomsIn(spec.LayerCount - 1).Count, Is.EqualTo(1), at);
            for (var layer = 0; layer < spec.LayerCount; layer++)
            {
                var rooms = map.RoomsIn(layer);
                if (layer > 0 && layer < spec.LayerCount - 1)
                {
                    Assert.That(rooms.Count, Is.InRange(spec.MinRooms, spec.MaxRooms), at);
                }

                var previousLast = 0;
                for (var slot = 0; slot < rooms.Count; slot++)
                {
                    var room = rooms[slot];
                    Assert.That(room.Layer, Is.EqualTo(layer), at);
                    Assert.That(room.Slot, Is.EqualTo(slot), at);
                    if (layer > 0 && layer < spec.LayerCount - 1)
                    {
                        var kind = spec.FindKind(room.Kind);
                        Assert.That(kind, Is.Not.Null, at);
                        Assert.That(kind.CoversLayer(layer), Is.True, at);
                        Assert.That(room.Next.Count, Is.InRange(1, spec.MaxLinks), at);
                    }

                    if (layer == spec.LayerCount - 1)
                    {
                        continue;
                    }

                    // 次の部屋は次の層の続いた並びで、隣の部屋の道と交わらない。
                    Assert.That(room.Next, Is.Not.Empty, at);
                    for (var i = 0; i < room.Next.Count; i++)
                    {
                        var next = map.Room(room.Next[i]);
                        Assert.That(next.Layer, Is.EqualTo(layer + 1), at);
                        Assert.That(next.Slot, Is.EqualTo(map.Room(room.Next[0]).Slot + i), at);
                    }

                    Assert.That(map.Room(room.Next[0]).Slot, Is.GreaterThanOrEqualTo(previousLast), at);
                    previousLast = map.Room(room.Next[room.Next.Count - 1]).Slot;
                }
            }
        }
    }
}
