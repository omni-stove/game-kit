using System;
using System.Collections.Generic;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class TurnOrderTests
    {
        private const int _seed = 42;

        private static readonly TurnOrderSpec _listed = new TurnOrderSpec(tieBreak: TurnOrderTieBreak.Listed);

        private static readonly string[] _fastestFirst = { "hero", "mage", "slime" };
        private static readonly string[] _joinOrder = { "a", "b", "c" };
        private static readonly string[] _withoutMage = { "hero", "slime" };
        private static readonly string[] _slimeOnly = { "slime" };
        private static readonly string[] _joinerBetween = { "mage", "bat", "slime" };
        private static readonly string[] _fastJoinerFirst = { "dragon", "mage", "bat", "slime" };
        private static readonly string[] _seedZeroOrder = { "c", "b", "a", "d" };

        [Test]
        public void ParticipantsActFromTheFastest()
        {
            var order = new TurnOrder(_listed, _seed);
            order.Join("slime", Sheet(3f));
            order.Join("hero", Sheet(12f));
            order.Join("mage", Sheet(8f));

            order.StartRound();

            Assert.That(order.Round, Is.EqualTo(1));
            Assert.That(order.Upcoming, Is.EqualTo(_fastestFirst));
            Assert.That(Drain(order), Is.EqualTo(_fastestFirst));
            Assert.That(order.InRound, Is.False);
            Assert.That(order.Current, Is.Null);
        }

        [Test]
        public void ListedTiesKeepTheJoinOrder()
        {
            var order = new TurnOrder(_listed, _seed);
            order.Join("a", Sheet(5f));
            order.Join("b", Sheet(5f));
            order.Join("c", Sheet(5f));

            for (var round = 0; round < 5; round++)
            {
                order.StartRound();
                Assert.That(Drain(order), Is.EqualTo(_joinOrder));
            }
        }

        [Test]
        public void TheSameSeedGivesTheSameRandomOrder()
        {
            var spec = new TurnOrderSpec(tieBreak: TurnOrderTieBreak.RandomSpread, randomSpread: 4f);
            var first = new TurnOrder(spec, _seed);
            var second = new TurnOrder(spec, _seed);
            foreach (var order in new[] { first, second })
            {
                for (var i = 0; i < 6; i++)
                {
                    order.Join("p" + i, Sheet(10f));
                }
            }

            for (var round = 0; round < 10; round++)
            {
                first.StartRound();
                second.StartRound();
                Assert.That(Drain(first), Is.EqualTo(Drain(second)));
            }
        }

        [Test]
        public void ASeedGivesTheSameOrderOnEveryRuntime()
        {
            // 種 0 の SplitMix64 の列は e220a839…, 6e789e6a…, 06c45d18…, f88bb8a8… なので、小さい順に c, b, a, d。
            var order = new TurnOrder(new TurnOrderSpec(tieBreak: TurnOrderTieBreak.RandomSpread, randomSpread: 0f), 0);
            order.Join("a", Sheet(5f));
            order.Join("b", Sheet(5f));
            order.Join("c", Sheet(5f));
            order.Join("d", Sheet(5f));

            order.StartRound();

            Assert.That(Drain(order), Is.EqualTo(_seedZeroOrder));
        }

        [Test]
        public void TiesWithoutASpreadAreStillShuffledInRandomMode()
        {
            var order = new TurnOrder(new TurnOrderSpec(tieBreak: TurnOrderTieBreak.RandomSpread, randomSpread: 0f), _seed);
            order.Join("a", Sheet(5f));
            order.Join("b", Sheet(5f));

            var firsts = new HashSet<string>(StringComparer.Ordinal);
            for (var round = 0; round < 64; round++)
            {
                order.StartRound();
                firsts.Add(Drain(order)[0]);
            }

            Assert.That(firsts.Count, Is.EqualTo(2));
        }

        [Test]
        public void TheSpreadOnlyReordersParticipantsCloserThanIt()
        {
            var order = new TurnOrder(new TurnOrderSpec(tieBreak: TurnOrderTieBreak.RandomSpread, randomSpread: 5f), _seed);
            order.Join("slow", Sheet(10f));
            order.Join("close", Sheet(12f));
            order.Join("fast", Sheet(20f));

            var closeFirst = 0;
            var slowFirst = 0;
            for (var round = 0; round < 200; round++)
            {
                order.StartRound();
                var acted = Drain(order);

                // 20 と 12 の差は幅 5 より大きいので、いつも fast が先に動く。
                Assert.That(acted[0], Is.EqualTo("fast"));
                if (acted[1] == "close")
                {
                    closeFirst++;
                }
                else
                {
                    slowFirst++;
                }
            }

            Assert.That(closeFirst, Is.GreaterThan(slowFirst));
            Assert.That(slowFirst, Is.GreaterThan(0));
        }

        [Test]
        public void AParticipantDefeatedMidRoundIsSkipped()
        {
            var order = new TurnOrder(_listed, _seed);
            order.Join("hero", Sheet(12f));
            order.Join("mage", Sheet(8f));
            order.Join("slime", Sheet(3f));
            order.StartRound();

            Assert.That(order.TryNext(out var first), Is.True);
            Assert.That(first, Is.EqualTo("hero"));
            Assert.That(order.Remove("mage"), Is.True);

            Assert.That(order.Upcoming, Is.EqualTo(_slimeOnly));
            Assert.That(order.Participants, Is.EqualTo(_withoutMage));
            Assert.That(Drain(order), Is.EqualTo(_slimeOnly));

            order.StartRound();
            Assert.That(Drain(order), Is.EqualTo(_withoutMage));
        }

        [Test]
        public void RemovingTheActingParticipantClearsCurrent()
        {
            var order = new TurnOrder(_listed, _seed);
            order.Join("hero", Sheet(12f));
            order.Join("slime", Sheet(3f));
            order.StartRound();
            order.TryNext(out _);

            Assert.That(order.Current, Is.EqualTo("hero"));
            Assert.That(order.Remove("hero"), Is.True);
            Assert.That(order.Current, Is.Null);
            Assert.That(order.Remove("hero"), Is.False);
            Assert.That(order.Remove(null), Is.False);
        }

        [Test]
        public void AJoinerWaitsForTheNextRoundByDefault()
        {
            var order = new TurnOrder(_listed, _seed);
            order.Join("hero", Sheet(12f));
            order.Join("slime", Sheet(3f));
            order.StartRound();
            order.TryNext(out _);

            order.Join("dragon", Sheet(100f));

            Assert.That(Drain(order), Is.EqualTo(_slimeOnly));
            order.StartRound();
            Assert.That(Drain(order)[0], Is.EqualTo("dragon"));
        }

        [Test]
        public void AJoinerTakesItsPlaceInThisRoundWhenTheSpecSaysSo()
        {
            var order = new TurnOrder(new TurnOrderSpec(tieBreak: TurnOrderTieBreak.Listed, joinersActThisRound: true), _seed);
            order.Join("hero", Sheet(12f));
            order.Join("mage", Sheet(8f));
            order.Join("slime", Sheet(3f));
            order.StartRound();
            order.TryNext(out _);

            order.Join("bat", Sheet(8f));
            Assert.That(order.Upcoming, Is.EqualTo(_joinerBetween));

            order.Join("dragon", Sheet(100f));
            Assert.That(order.Upcoming, Is.EqualTo(_fastJoinerFirst));
        }

        [Test]
        public void AJoinerAfterTheRoundEndedWaitsEvenWhenJoinersActThisRound()
        {
            var order = new TurnOrder(new TurnOrderSpec(tieBreak: TurnOrderTieBreak.Listed, joinersActThisRound: true), _seed);
            order.Join("hero", Sheet(12f));
            order.StartRound();
            Drain(order);

            order.Join("bat", Sheet(8f));

            Assert.That(order.Upcoming, Is.Empty);
            Assert.That(order.TryNext(out _), Is.False);
        }

        [Test]
        public void SpeedIsReadAtTheStartOfEachRound()
        {
            var order = new TurnOrder(_listed, _seed);
            var slime = Sheet(3f);
            order.Join("hero", Sheet(12f));
            order.Join("slime", slime);
            order.StartRound();

            slime.Apply(new StatModifier("speed", "haste", StatModifierKind.Flat, 20f));

            Assert.That(order.Upcoming[0], Is.EqualTo("hero"));
            order.StartRound();
            Assert.That(order.Upcoming[0], Is.EqualTo("slime"));
        }

        [Test]
        public void TheSpeedStatIsReadFromTheSpec()
        {
            var order = new TurnOrder(new TurnOrderSpec("agility", TurnOrderTieBreak.Listed), _seed);
            order.Join("slow", Sheet("agility", 1f));
            order.Join("quick", Sheet("agility", 9f));
            order.StartRound();

            Assert.That(order.Upcoming[0], Is.EqualTo("quick"));
            Assert.Throws<ArgumentException>(() => order.Join("other", Sheet(5f)));
        }

        [Test]
        public void ARoundWithNobodyEndsAtOnce()
        {
            var order = new TurnOrder(TurnOrderSpec.Default, _seed);

            order.StartRound();

            Assert.That(order.TryNext(out var id), Is.False);
            Assert.That(id, Is.Null);
        }

        [Test]
        public void BadJoinsAndSpecsAreRefused()
        {
            var order = new TurnOrder(_listed, _seed);
            order.Join("hero", Sheet(12f));

            Assert.Throws<ArgumentException>(() => order.Join(" hero ", Sheet(1f)));
            Assert.Throws<ArgumentException>(() => order.Join(" ", Sheet(1f)));
            Assert.Throws<ArgumentNullException>(() => order.Join("mage", null));
            Assert.Throws<ArgumentNullException>(() => new TurnOrder(null, _seed));

            var listedWithSpread = Assert.Throws<ArgumentException>(() => new TurnOrderSpec(tieBreak: TurnOrderTieBreak.Listed, randomSpread: 1f));
            Assert.That(listedWithSpread.ParamName, Is.EqualTo("randomSpread"));
            Assert.Throws<ArgumentOutOfRangeException>(() => new TurnOrderSpec(randomSpread: -1f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new TurnOrderSpec(tieBreak: (TurnOrderTieBreak)9));
            Assert.Throws<ArgumentException>(() => new TurnOrderSpec(" "));
        }

        private static StatSheet Sheet(float speed)
        {
            return Sheet(TurnOrderSpec.DefaultSpeedStatId, speed);
        }

        private static StatSheet Sheet(string statId, float speed)
        {
            return new StatSheet(new StatSheetSpec(stats: new[] { new StatSpec(statId, speed) }));
        }

        private static List<string> Drain(TurnOrder order)
        {
            var acted = new List<string>();
            while (order.TryNext(out var id))
            {
                acted.Add(id);
            }

            return acted;
        }
    }
}
