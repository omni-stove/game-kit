using GameKit.Core;
using Shooter.Runtime;
using NUnit.Framework;
using UnityEngine;

namespace Shooter.Tests.EditMode
{
    public sealed class ReplayTuningFileTests
    {
        [TearDown]
        public void TearDown()
        {
            KitTuning.Reload();
        }

        [Test]
        public void TheBundledFileHoldsTheDefaults()
        {
            var asset = Resources.Load<TextAsset>(ReplayJson.ResourcePath);
            Assert.That(asset, Is.Not.Null, "the kit ships Resources/Tuning/replay.json");

            var spec = ReplayJson.Parse(asset.text, "Resources/Tuning/replay.json");

            Assert.That(spec.FreeSpeed, Is.EqualTo(ReplaySpec.DefaultFreeSpeed));
            Assert.That(spec.MaxReplays, Is.EqualTo(ReplaySpec.DefaultMaxReplays));
            Assert.That(asset.text, Does.Contain("\"" + ReplayJson.MaxReplaysItem + "\""), "the file writes how many replays to keep");
        }

        [Test]
        public void KitTuningReadsTheBundledFile()
        {
            KitTuning.Reload();

            Assert.That(KitTuning.Replay.FreeSpeed, Is.EqualTo(6f));
            Assert.That(KitTuning.Replay.MaxReplays, Is.EqualTo(20));
        }
    }
}
