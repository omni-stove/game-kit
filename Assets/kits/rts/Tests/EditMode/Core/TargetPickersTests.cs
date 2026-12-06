using System;
using System.Collections.Generic;
using NUnit.Framework;

namespace Rts.Core.Tests
{
    public sealed class TargetPickersTests
    {
        private static readonly TargetCandidate[] _candidates =
        {
            new TargetCandidate(entityId: 7, gap: 2f, health: 30, lastHitTick: 0),
            new TargetCandidate(entityId: 4, gap: 1f, health: 50, lastHitTick: 3),
            new TargetCandidate(entityId: 9, gap: 3f, health: 10, lastHitTick: 5),
            new TargetCandidate(entityId: 2, gap: 1f, health: 10, lastHitTick: 0),
        };

        private static readonly TargetCandidate[] _noneHit =
        {
            new TargetCandidate(entityId: 7, gap: 2f, health: 30, lastHitTick: 0),
            new TargetCandidate(entityId: 4, gap: 1f, health: 50, lastHitTick: 0),
        };

        [TestCase(TargetPickers.NearestId, 3)]
        [TestCase(TargetPickers.WeakestId, 3)]
        [TestCase(TargetPickers.AttackerId, 2)]
        public void EachStandardPickerChoosesByItsRule(string id, int expected)
        {
            Assert.That(TargetPickers.Standard().Find(id).Pick(_candidates), Is.EqualTo(expected));
        }

        [Test]
        public void TheAttackerPickerFallsBackToTheNearest()
        {
            Assert.That(TargetPickers.Standard().Find(TargetPickers.AttackerId).Pick(_noneHit), Is.EqualTo(1));
        }

        [Test]
        public void APickerCannotBeRegisteredTwiceAndAnUnknownOneIsNotFound()
        {
            var pickers = TargetPickers.Standard();

            Assert.Throws<ArgumentException>(() => pickers.Register(TargetPickers.NearestId, new First()));
            Assert.Throws<ArgumentOutOfRangeException>(() => pickers.Find("random"));
            Assert.That(pickers.Register("first", new First()).Contains("first"), Is.True);
        }

        [Test]
        public void ABattleRefusesAWeaponThatAimsByAnUnregisteredPicker()
        {
            var combat = new CombatSpec(units: CombatSpec.CreateUnits(new[]
            {
                new CombatantSpec(UnitSpec.SoldierId, ArmorSpec.HeavyId, weapon: new WeaponSpec(targetingId: "first")),
            }));

            Assert.Throws<ArgumentException>(() => new Battle(combat: combat));
            Assert.That(new Battle(combat: combat, pickers: TargetPickers.Standard().Register("first", new First())).Combat, Is.SameAs(combat));
        }

        private sealed class First : ITargetPicker
        {
            public int Pick(IReadOnlyList<TargetCandidate> candidates)
            {
                return 0;
            }
        }
    }
}
