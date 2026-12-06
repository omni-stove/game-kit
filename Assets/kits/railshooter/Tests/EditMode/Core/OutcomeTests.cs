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
            // Unity の .NET には Enum.GetValues<TEnum>() が無いので、dotnet でだけ出る CA2263 を止める
#pragma warning disable CA2263
            Assert.That(Enum.GetValues(typeof(Outcome)), Is.EqualTo(new[] { Outcome.None, Outcome.Won, Outcome.Lost }));
#pragma warning restore CA2263
        }
    }
}
