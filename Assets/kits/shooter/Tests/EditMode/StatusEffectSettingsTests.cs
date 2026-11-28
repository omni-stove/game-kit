using Shooter.Core;
using Shooter.Runtime;
using NUnit.Framework;

namespace Shooter.Tests.EditMode
{
    public sealed class StatusEffectSettingsTests
    {
        [Test]
        public void ANewSettingBurnsLikeAWeaponFileWithoutAKind()
        {
            var settings = new StatusEffectSettings { Enabled = true };

            Assert.That(settings.ToSpec().KindId, Is.EqualTo(WeaponSpecJson.DefaultStatusKind));
        }

        [TestCase("")]
        [TestCase("  ")]
        [TestCase(null)]
        public void AKindSavedEmptyBurns(string kindId)
        {
            var settings = new StatusEffectSettings { Enabled = true, KindId = kindId };

            Assert.That(settings.ToSpec().KindId, Is.EqualTo(StatusEffectKinds.Burn));
        }

        [Test]
        public void TheWrittenKindIsKeptThroughTheSpec()
        {
            var settings = new StatusEffectSettings { Enabled = true, KindId = StatusEffectKinds.Blind, DurationSeconds = 2f, TickSeconds = 1f, DamagePerTick = 0 };

            var spec = settings.ToSpec();
            var copy = new StatusEffectSettings();
            copy.Set(spec);

            Assert.That(spec.KindId, Is.EqualTo(StatusEffectKinds.Blind));
            Assert.That(copy.KindId, Is.EqualTo(StatusEffectKinds.Blind));
            Assert.That(copy.ToSpec().DurationSeconds, Is.EqualTo(2f));
        }

        [Test]
        public void ADisabledSettingMakesNoSpec()
        {
            Assert.That(new StatusEffectSettings().ToSpec(), Is.Null);
        }
    }
}
