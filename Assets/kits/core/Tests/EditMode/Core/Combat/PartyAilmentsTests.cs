using System;
using System.Collections.Generic;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class PartyAilmentsTests
    {
        private const string _hero = "hero";
        private const string _mage = "mage";
        private const string _poison = "poison";
        private const string _sleep = "sleep";

        [Test]
        public void EachMemberKeepsTheirOwnEffects()
        {
            var ailments = new PartyAilments();

            var first = ailments.Of(_hero);
            first.Afflict(new StatusEffectSpec(_poison, 3f, 1f, 2), null, null);

            Assert.That(ailments.Of(_hero), Is.SameAs(first));
            Assert.That(ailments.Has(_hero, _poison), Is.True);
            Assert.That(ailments.Has(_mage, _poison), Is.False);
            Assert.That(ailments.HasAny(_hero), Is.True);
            Assert.That(ailments.HasAny(_mage), Is.False);
            Assert.That(ailments.ActiveOf(_hero).Count, Is.EqualTo(1));
            Assert.That(ailments.ActiveOf(_mage), Is.Empty);
            Assert.That(ailments.RemainingSeconds(_hero, _poison), Is.EqualTo(3f));
            Assert.That(ailments.RemainingSeconds(_hero, _sleep), Is.EqualTo(0f));
            Assert.That(ailments.RemainingSeconds(_mage, _poison), Is.EqualTo(0f));
        }

        [Test]
        public void AMemberWithNoIdOrNoEffectsReadsAsClear()
        {
            var ailments = new PartyAilments();

            Assert.That(ailments.ActiveOf(null), Is.Empty);
            Assert.That(ailments.Has(null, _poison), Is.False);
            Assert.That(ailments.HasAny(null), Is.False);
            Assert.That(ailments.RemainingSeconds(null, _poison), Is.EqualTo(0f));
            Assert.That(ailments.Cure(null, _poison), Is.False);
            Assert.That(ailments.CureAll(null), Is.EqualTo(0));
            Assert.That(ailments.HasAny(_hero), Is.False, "reading does not make an entry");
            Assert.Catch<ArgumentException>(() => ailments.Of(null));
            Assert.Catch<ArgumentException>(() => ailments.Of(" "));
        }

        [Test]
        public void CuringTellsWhoWasCuredOnlyWhenSomethingWasCured()
        {
            var ailments = new PartyAilments();
            var cured = new List<string>();
            ailments.Cured += cured.Add;
            ailments.Of(_hero).Afflict(new StatusEffectSpec(_poison, 3f, 1f, 2), null, null);
            ailments.Of(_hero).Afflict(new StatusEffectSpec(_sleep, 2f, 1f, 0), null, null);

            Assert.That(ailments.Cure(_hero, _sleep), Is.True);
            Assert.That(ailments.Cure(_hero, _sleep), Is.False);
            Assert.That(ailments.Cure(_mage, _poison), Is.False);
            Assert.That(cured, Is.EqualTo(new[] { _hero }));

            ailments.Of(_hero).Afflict(new StatusEffectSpec(_sleep, 2f, 1f, 0), null, null);
            Assert.That(ailments.CureAll(_hero), Is.EqualTo(2));
            Assert.That(ailments.CureAll(_hero), Is.EqualTo(0));
            Assert.That(ailments.HasAny(_hero), Is.False);
            Assert.That(cured, Is.EqualTo(new[] { _hero, _hero }));
        }

        [Test]
        public void ClearingAndForgettingAreNotCures()
        {
            var ailments = new PartyAilments();
            var cured = new List<string>();
            ailments.Cured += cured.Add;
            ailments.Of(_hero).Afflict(new StatusEffectSpec(_poison, 3f, 1f, 2), null, null);
            ailments.Of(_mage).Afflict(new StatusEffectSpec(_poison, 3f, 1f, 2), null, null);

            ailments.Forget(_mage);
            ailments.Forget(null);
            ailments.Forget("nobody");

            Assert.That(ailments.HasAny(_mage), Is.False);
            Assert.That(ailments.HasAny(_hero), Is.True);

            ailments.Clear();

            Assert.That(ailments.HasAny(_hero), Is.False);
            Assert.That(cured, Is.Empty);
        }
    }
}
