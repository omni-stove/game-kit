using System;
using NUnit.Framework;

namespace Platformer.Core.Tests
{
    public sealed class OutcomeTests
    {
        [Test]
        public void AFreshOutcomeIsStillPlaying()
        {
            Assert.That(default(Outcome), Is.EqualTo(Outcome.None));
        }

        // 定数配列を直接渡すと CA1861 になるので、欄に置く
        private static readonly string[] _expectedNames = { "None", "Won", "Lost" };

        [Test]
        public void TheOutcomesAreStillPlayingWonAndLost()
        {
            // Unity の .NET には Enum.GetNames<TEnum>() が無いので、dotnet でだけ出る CA2263 を止める
#pragma warning disable CA2263
            Assert.That(Enum.GetNames(typeof(Outcome)), Is.EqualTo(_expectedNames));
#pragma warning restore CA2263
        }
    }
}
