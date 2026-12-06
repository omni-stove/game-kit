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

        private static readonly string[] ExpectedNames = { "None", "Won", "Lost" };

        [Test]
        public void TheOutcomesAreStillPlayingWonAndLost()
        {
            Assert.That(Enum.GetNames<Outcome>(), Is.EqualTo(ExpectedNames));
        }
    }
}
