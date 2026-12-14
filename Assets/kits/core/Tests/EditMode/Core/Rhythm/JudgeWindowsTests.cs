using System;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class JudgeWindowsTests
    {
        private static readonly string[] _expectedDefaultIds = { "perfect", "great", "good" };

        [Test]
        public void TheDefaultsAreInTheCode()
        {
            var windows = JudgeWindows.Default;

            Assert.That(IdsOf(windows), Is.EqualTo(_expectedDefaultIds));
            Assert.That(windows.Find("perfect").WindowMs, Is.EqualTo(40.0));
            Assert.That(windows.Find("great").WindowMs, Is.EqualTo(80.0));
            Assert.That(windows.Find("good").WindowMs, Is.EqualTo(120.0));
            Assert.That(windows.WidestSeconds, Is.EqualTo(0.12));
            Assert.That(windows.IndexOf("great"), Is.EqualTo(1));
            Assert.That(windows.IndexOf("missing"), Is.EqualTo(JudgeResult.MissIndex));
            Assert.That(windows.Find("missing"), Is.Null);
        }

        [Test]
        public void TheEdgeOfAWindowBelongsToIt()
        {
            var windows = JudgeWindows.Default;

            Assert.That(windows.Judge(0.0).TierId, Is.EqualTo("perfect"));
            Assert.That(windows.Judge(0.040).TierId, Is.EqualTo("perfect"));
            Assert.That(windows.Judge(0.0401).TierId, Is.EqualTo("great"));
            Assert.That(windows.Judge(-0.040).TierId, Is.EqualTo("perfect"));
            Assert.That(windows.Judge(-0.0401).TierId, Is.EqualTo("great"));
            Assert.That(windows.Judge(0.080).TierId, Is.EqualTo("great"));
            Assert.That(windows.Judge(0.0801).TierId, Is.EqualTo("good"));
            Assert.That(windows.Judge(0.120).TierId, Is.EqualTo("good"));
            Assert.That(windows.Judge(-0.120).TierId, Is.EqualTo("good"));
        }

        [Test]
        public void OutsideEveryWindowIsAMiss()
        {
            var windows = JudgeWindows.Default;

            var late = windows.Judge(0.1201);
            var early = windows.Judge(-0.1201);

            Assert.That(late.IsMiss, Is.True);
            Assert.That(late.IsHit, Is.False);
            Assert.That(late.TierIndex, Is.EqualTo(JudgeResult.MissIndex));
            Assert.That(late.TierId, Is.Empty);
            Assert.That(late.IsLate, Is.True);
            Assert.That(early.IsMiss, Is.True);
            Assert.That(early.IsEarly, Is.True);
            Assert.That(early.OffsetSeconds, Is.EqualTo(-0.1201));
        }

        [Test]
        public void AHitOnTheEdgeCountsEvenAfterSubtractingTimes()
        {
            // 1.04 - 1.0 は double では 0.04 より僅かに大きくなる。
            var result = JudgeWindows.Default.Judge(1.04, 1.0);

            Assert.That(result.TierId, Is.EqualTo("perfect"));
            Assert.That(result.IsLate, Is.True);
        }

        [Test]
        public void ANoteHasPassedAfterTheWidestWindow()
        {
            var windows = JudgeWindows.Default;

            Assert.That(windows.HasPassed(0.12), Is.False);
            Assert.That(windows.HasPassed(0.1201), Is.True);
            Assert.That(windows.HasPassed(-1.0), Is.False);
        }

        [Test]
        public void BadWindowsAreRefused()
        {
            Assert.Throws<ArgumentNullException>(() => new JudgeWindows(null));
            Assert.Throws<ArgumentException>(() => new JudgeWindows(Array.Empty<JudgeTier>()));
            Assert.Throws<ArgumentException>(() => new JudgeWindows(new JudgeTier[] { null }));
            Assert.Throws<ArgumentException>(() => new JudgeWindows(new[] { new JudgeTier("a", 50), new JudgeTier("a", 60) }));
            Assert.Throws<ArgumentException>(() => new JudgeWindows(new[] { new JudgeTier("wide", 100), new JudgeTier("narrow", 50) }));
            Assert.Throws<ArgumentException>(() => new JudgeWindows(new[] { new JudgeTier("a", 50), new JudgeTier("b", 50) }));
            Assert.That(Assert.Throws<ArgumentOutOfRangeException>(() => new JudgeTier("a", 0)).ParamName, Is.EqualTo("windowMs"));
            Assert.That(Assert.Throws<ArgumentOutOfRangeException>(() => new JudgeTier("a", double.NaN)).ParamName, Is.EqualTo("windowMs"));
            Assert.That(Assert.Throws<ArgumentOutOfRangeException>(() => new JudgeTier("a", JudgeTier.MaxWindowMs + 1)).ParamName, Is.EqualTo("windowMs"));
            Assert.That(Assert.Throws<ArgumentException>(() => new JudgeTier(" ", 10)).ParamName, Is.EqualTo("id"));
            Assert.Throws<ArgumentOutOfRangeException>(() => JudgeWindows.Default.Judge(double.NaN));
        }

        private static string[] IdsOf(JudgeWindows windows)
        {
            var ids = new string[windows.Tiers.Count];
            for (var i = 0; i < ids.Length; i++)
            {
                ids[i] = windows.Tiers[i].Id;
            }

            return ids;
        }
    }
}
