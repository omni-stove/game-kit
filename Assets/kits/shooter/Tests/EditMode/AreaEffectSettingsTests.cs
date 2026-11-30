using Shooter.Core;
using Shooter.Runtime;
using NUnit.Framework;

namespace Shooter.Tests.EditMode
{
    public sealed class AreaEffectSettingsTests
    {
        [Test]
        public void ANewSettingBurnsForTheDefaultSeconds()
        {
            var settings = new AreaEffectSettings { Enabled = true };

            Assert.That(settings.ToSpec().BurnSeconds, Is.EqualTo(AreaEffectSpec.DefaultBurnSeconds));
        }

        [Test]
        public void TheWrittenBurnSecondsAreKeptThroughTheSpec()
        {
            var settings = new AreaEffectSettings { Enabled = true, BurnSeconds = 5f };

            var spec = settings.ToSpec();
            var copy = new AreaEffectSettings();
            copy.Set(spec);

            Assert.That(spec.BurnSeconds, Is.EqualTo(5f));
            Assert.That(FireArea.Affliction(spec).DurationSeconds, Is.EqualTo(5f));
            Assert.That(copy.BurnSeconds, Is.EqualTo(5f));
        }
    }
}
