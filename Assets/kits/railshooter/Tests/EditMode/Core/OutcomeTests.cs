using System;
using NUnit.Framework;

namespace RailShooter.Core.Tests
{
    public sealed class OutcomeTests
    {
        [Test]
        public void AFreshOutcomeIsStillInPlay()
        {
            Assert.That(default(Outcome), Is.EqualTo(Outcome.None));
        }

        [Test]
        public void TheOutcomesAreInPlayWonAndLost()
        {
            Assert.That(Enum.GetValues(typeof(Outcome)), Is.EqualTo(new[] { Outcome.None, Outcome.Won, Outcome.Lost }));
        }
    }
}
