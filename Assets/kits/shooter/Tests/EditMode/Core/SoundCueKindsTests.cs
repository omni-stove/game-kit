using System;
using System.Collections.Generic;
using GameKit.Core;
using NUnit.Framework;

namespace Shooter.Core.Tests
{
    // Unity の EditMode テストと dotnet/Shooter.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class SoundCueKindsTests
    {
        [TestCase(SoundCueKinds.Gunshot, "gunshot")]
        [TestCase(SoundCueKinds.Footstep, "footstep")]
        [TestCase(SoundCueKinds.Explosion, "explosion")]
        [TestCase(SoundCueKinds.Reload, "reload")]
        [TestCase(SoundCueKinds.Clatter, "clatter")]
        public void EachKindIsTheIdTheSubtitleFileUses(string kind, string expected)
        {
            Assert.That(kind, Is.EqualTo(expected));
            Assert.That(SoundCueKinds.IsKnown(kind), Is.True);
        }

        [Test]
        public void EveryKindHasADistinctIdThatCoreAccepts()
        {
            var seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (var kind in SoundCueKinds.Names)
            {
                Assert.That(seen.Add(kind), Is.True, kind + " is listed twice");
                Assert.That(SoundCue.Unlocated(kind).KindId, Is.EqualTo(kind), kind + " is a valid core id");
            }

            Assert.That(SoundCueKinds.Names, Has.Count.EqualTo(5));
        }

        [Test]
        public void AKindTheGameAddedPassesButAnEmptyOneIsRejected()
        {
            Assert.That(SoundCueKinds.Require("door-creak", "kind"), Is.EqualTo("door-creak"));
            Assert.That(SoundCueKinds.IsKnown("door-creak"), Is.False);
            Assert.That(SoundCueKinds.IsKnown("Gunshot"), Is.False, "keys are matched exactly");
            Assert.That(SoundCueKinds.IsKnown(null), Is.False);

            Assert.That(Assert.Throws<ArgumentException>(() => SoundCueKinds.Require(null, "kind")).ParamName, Is.EqualTo("kind"));
            Assert.That(Assert.Throws<ArgumentException>(() => SoundCueKinds.Require("  ", "kind")).ParamName, Is.EqualTo("kind"));
        }

        [Test]
        public void IsComparesTheKeysExactly()
        {
            Assert.That(SoundCueKinds.Is("gunshot", SoundCueKinds.Gunshot), Is.True);
            Assert.That(SoundCueKinds.Is("GUNSHOT", SoundCueKinds.Gunshot), Is.False);
            Assert.That(SoundCueKinds.Is(null, SoundCueKinds.Gunshot), Is.False);
        }
    }
}
