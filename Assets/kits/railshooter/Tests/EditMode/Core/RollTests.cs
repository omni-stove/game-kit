using NUnit.Framework;

namespace RailShooter.Core.Tests
{
    public sealed class RollTests
    {
        [Test]
        public void ARollLastsItsSeconds()
        {
            var roll = new Roll(new Spec(rollSeconds: 0.6f, rollCooldownSeconds: 0.4f));

            Assert.That(roll.TryStart(), Is.True);
            Assert.That(roll.IsActive, Is.True);

            roll.Step(0.5f);
            Assert.That(roll.IsActive, Is.True);

            roll.Step(0.2f);
            Assert.That(roll.IsActive, Is.False);
        }

        [Test]
        public void ANewRollWaitsForTheCooldown()
        {
            var roll = new Roll(new Spec(rollSeconds: 0.6f, rollCooldownSeconds: 0.4f));
            roll.TryStart();

            Assert.That(roll.TryStart(), Is.False, "no second roll while rolling");

            roll.Step(0.6f);
            Assert.That(roll.CanStart, Is.False);
            Assert.That(roll.TryStart(), Is.False);

            roll.Step(0.3f);
            Assert.That(roll.CanStart, Is.False);

            roll.Step(0.1f);
            Assert.That(roll.CanStart, Is.True);
            Assert.That(roll.TryStart(), Is.True);
        }
    }
}
