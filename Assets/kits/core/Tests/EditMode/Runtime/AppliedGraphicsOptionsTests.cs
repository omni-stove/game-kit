using System;
using GameKit.Core;
using NUnit.Framework;

namespace GameKit.Runtime.Tests
{
    public sealed class AppliedGraphicsOptionsTests
    {
        [Test]
        public void TheDefaultIsAScreenedRunWithTheKitDefaults()
        {
            var options = AppliedGraphicsOptions.Default;

            Assert.That(options.Spec, Is.SameAs(GraphicsSpec.Default));
            Assert.That(options.IsHeadless, Is.False);
            Assert.That(options.IsDedicatedServer, Is.False);
        }

        [Test]
        public void TheGameDecidesTheSpecAndTheKindOfRun()
        {
            var spec = new GraphicsSpec(GraphicsSettings.Default.WithVSync(true), headlessFrameRate: 30);

            var options = new AppliedGraphicsOptions(() => spec, () => true, true);

            Assert.That(options.Spec, Is.SameAs(spec));
            Assert.That(options.Spec.Defaults.VSync, Is.True);
            Assert.That(options.Spec.HeadlessFrameRate, Is.EqualTo(30));
            Assert.That(options.IsHeadless, Is.True);
            Assert.That(options.IsDedicatedServer, Is.True);
        }

        [Test]
        public void TheSpecIsReadEveryTimeSoReloadedTuningIsUsed()
        {
            var first = new GraphicsSpec(headlessFrameRate: 30);
            var second = new GraphicsSpec(headlessFrameRate: 90);
            var current = first;

            var options = new AppliedGraphicsOptions(() => current, () => false, false);
            Assert.That(options.Spec, Is.SameAs(first));

            current = second;
            Assert.That(options.Spec, Is.SameAs(second));
        }

        [Test]
        public void ANullSpecFallsBackToTheKitDefaults()
        {
            var options = new AppliedGraphicsOptions(() => null, () => false, false);

            Assert.That(options.Spec, Is.SameAs(GraphicsSpec.Default));
        }

        [Test]
        public void MissingPartsAreRejected()
        {
            Assert.Throws<ArgumentNullException>(() => new AppliedGraphicsOptions(null, () => false, false));
            Assert.Throws<ArgumentNullException>(() => new AppliedGraphicsOptions(() => GraphicsSpec.Default, null, false));
            Assert.Throws<ArgumentNullException>(() => AppliedGraphicsSettings.Configure(null));
        }
    }
}
