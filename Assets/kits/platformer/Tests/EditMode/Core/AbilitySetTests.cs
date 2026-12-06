using System;
using NUnit.Framework;

namespace Platformer.Core.Tests
{
    public sealed class AbilitySetTests
    {
        // 定数配列を直接渡すと CA1861 になるので、欄に置く
        private static readonly string[] _dashOnly = { AbilitySet.Dash };
        private static readonly string[] _paddedGlide = { " glide " };
        private static readonly string[] _glide = { "glide" };

        [Test]
        public void AFreshSetHasNoAbilities()
        {
            var abilities = new AbilitySet();

            Assert.That(abilities.Count, Is.Zero);
            Assert.That(abilities.Has(AbilitySet.Dash), Is.False);
        }

        [Test]
        public void AnAddedAbilityIsHeldUntilRemoved()
        {
            var abilities = new AbilitySet();

            Assert.That(abilities.Add(AbilitySet.WallJump), Is.True);
            Assert.That(abilities.Has(AbilitySet.WallJump), Is.True);
            Assert.That(abilities.Remove(AbilitySet.WallJump), Is.True);
            Assert.That(abilities.Has(AbilitySet.WallJump), Is.False);
        }

        [Test]
        public void AddingAnAbilityAlreadyHeldReportsNothingNew()
        {
            var abilities = new AbilitySet(_dashOnly);

            Assert.That(abilities.Add(AbilitySet.Dash), Is.False);
            Assert.That(abilities.Count, Is.EqualTo(1));
        }

        [Test]
        public void IdsAreTrimmedAndCompareByCase()
        {
            var abilities = new AbilitySet(_paddedGlide);

            Assert.That(abilities.Has("glide"), Is.True);
            Assert.That(abilities.Has("Glide"), Is.False);
            Assert.That(abilities.Ids, Is.EquivalentTo(_glide));
        }

        [Test]
        public void AnEmptyIdIsNeverHeld()
        {
            var abilities = new AbilitySet();

            Assert.That(abilities.Has(null), Is.False);
            Assert.That(abilities.Has(" "), Is.False);
            Assert.Throws<ArgumentException>(() => abilities.Add(" "));
            Assert.Throws<ArgumentException>(() => abilities.Add(null));
            Assert.Throws<ArgumentNullException>(() => _ = new AbilitySet(null));
        }

        [Test]
        public void ClearForgetsEveryAbility()
        {
            var abilities = new AbilitySet(_paddedGlide);

            abilities.Clear();

            Assert.That(abilities.Count, Is.Zero);
            Assert.That(abilities.Has("glide"), Is.False);
        }
    }
}
