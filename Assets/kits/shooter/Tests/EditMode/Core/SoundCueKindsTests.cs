using System;
using System.Collections.Generic;
using GameKit.Core;
using NUnit.Framework;

namespace Shooter.Core.Tests
{
    // Unity の EditMode テストと dotnet/Shooter.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class SoundCueKindsTests
    {
        [TestCase(SoundCueKind.Gunshot, "gunshot")]
        [TestCase(SoundCueKind.Footstep, "footstep")]
        [TestCase(SoundCueKind.Explosion, "explosion")]
        [TestCase(SoundCueKind.Reload, "reload")]
        [TestCase(SoundCueKind.Clatter, "clatter")]
        public void EachKindHasItsOwnId(SoundCueKind kind, string expected)
        {
            Assert.That(kind.Id(), Is.EqualTo(expected));
        }

        [Test]
        public void EveryKindHasADistinctIdThatCoreAccepts()
        {
            var seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (SoundCueKind kind in Enum.GetValues(typeof(SoundCueKind)))
            {
                var id = kind.Id();
                Assert.That(seen.Add(id), Is.True, kind + " shares its id");
                Assert.That(SoundCue.Unlocated(id).KindId, Is.EqualTo(id), kind + " id is a valid core id");
            }
        }

        [Test]
        public void AnUndefinedKindIsRejected()
        {
            var e = Assert.Throws<ArgumentOutOfRangeException>(() => ((SoundCueKind)99).Id());
            Assert.That(e.ParamName, Is.EqualTo("kind"));
        }
    }
}
