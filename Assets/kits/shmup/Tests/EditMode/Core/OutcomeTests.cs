using System;
using NUnit.Framework;

namespace Shmup.Core.Tests
{
    public sealed class OutcomeTests
    {
        [Test]
        public void AFreshOutcomeIsStillPlaying()
        {
            Assert.That(default(Outcome), Is.EqualTo(Outcome.None));
        }

        [Test]
        public void TheOutcomesAreStillPlayingWonAndLost()
        {
            Assert.That(Enum.GetNames(typeof(Outcome)), Is.EqualTo(new[] { "None", "Won", "Lost" }));
        }
    }
}
