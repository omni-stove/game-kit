using System;
using GameKit.Core;
using NUnit.Framework;

namespace Shooter.Core.Tests
{
    // Unity の EditMode テストと dotnet/Shooter.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class VehicleLogTests
    {
        [Test]
        public void SeatLinesStartWithTheTag()
        {
            Assert.That(VehicleLog.Board("Jeep", "Player", 0, VehicleSeatRole.Driver), Is.EqualTo("[Vehicle] 'Jeep' board rider=Player seat=0 role=Driver"));
            Assert.That(
                VehicleLog.BoardRefused("Jeep", "Player", VehicleLog.ReasonNoFreeSeat),
                Is.EqualTo("[Vehicle] 'Jeep' board refused rider=Player reason=no_free_seat"));
            Assert.That(
                VehicleLog.Switch("Jeep", "Player", 0, 2, VehicleSeatRole.Gunner),
                Is.EqualTo("[Vehicle] 'Jeep' switch rider=Player from=0 to=2 role=Gunner"));
            Assert.That(
                VehicleLog.Leave("Jeep", "Player", 0, VehicleLeaveReason.Request, 1),
                Is.EqualTo("[Vehicle] 'Jeep' leave rider=Player seat=0 reason=Request exit=1"));
            Assert.That(
                VehicleLog.Leave("Jeep", "Player", 0, VehicleLeaveReason.Wrecked, -1),
                Is.EqualTo("[Vehicle] 'Jeep' leave rider=Player seat=0 reason=Wrecked exit=-"));
            Assert.That(
                VehicleLog.LeaveRefused("Jeep", "Player", VehicleLog.ReasonExitBlocked),
                Is.EqualTo("[Vehicle] 'Jeep' leave refused rider=Player reason=exit_blocked"));
            Assert.That(VehicleLog.ExitBlockedBy("Jeep", 2, "Wall"), Is.EqualTo("[Vehicle] 'Jeep' exit=2 blocked by=Wall"));
            Assert.That(VehicleLog.DiedInSeat("Jeep", "Player", 1), Is.EqualTo("[Vehicle] 'Jeep' died in seat rider=Player seat=1"));
            Assert.That(VehicleLog.Wrecked("Jeep", 2), Is.EqualTo("[Vehicle] 'Jeep' wrecked riders=2"));
            Assert.Throws<ArgumentOutOfRangeException>(() => VehicleLog.Wrecked("Jeep", -1));
            Assert.That(
                VehicleLog.Ram("Car", "Dummy", 40, 8.04f, "Player", 60),
                Is.EqualTo("[Vehicle] 'Car' ram target=Dummy dmg=40 speed=8.0 by=Player hp=60"));
            Assert.That(VehicleLog.Ram("Car", "Dummy", 40, 8f, null, 60), Is.EqualTo("[Vehicle] 'Car' ram target=Dummy dmg=40 speed=8.0 by=- hp=60"));
            Assert.That(VehicleLog.Righted("Car", 171.6f), Is.EqualTo("[Vehicle] 'Car' righted tilt=172"));
            Assert.That(VehicleLog.MissingMotor("Car"), Does.StartWith("[Vehicle] 'Car' "));
        }

        [Test]
        public void TransitionLinesNameTheKind()
        {
            Assert.That(
                VehicleLog.TransitionBegin("Car", "Player", 0, VehicleSeatTransitionKind.Entering, 1f),
                Is.EqualTo("[Vehicle] 'Car' enter begin rider=Player seat=0 seconds=1.00"));
            Assert.That(
                VehicleLog.TransitionEnd("Car", "Player", 1, VehicleSeatTransitionKind.Exiting),
                Is.EqualTo("[Vehicle] 'Car' exit end rider=Player seat=1"));
            Assert.Throws<ArgumentOutOfRangeException>(() => VehicleLog.TransitionEnd("Car", "Player", 0, VehicleSeatTransitionKind.None));
        }

        [Test]
        public void DamageLinesCarryTheTag()
        {
            Assert.That(VehicleLog.Damaged("Jeep", 40, 960, 1000), Is.EqualTo("[Vehicle] 'Jeep' damaged dmg=40 hp=960/1000"));
            Assert.That(
                VehicleLog.Stage("Jeep", VehicleDamageStage.Smoking, 500, 1000),
                Is.EqualTo("[Vehicle] 'Jeep' stage=Smoking hp=500/1000"));
            Assert.That(
                VehicleLog.Exploded("Jeep", 1f, 0.55f, -9.5f, 2, 3, 1),
                Is.EqualTo("[Vehicle] 'Jeep' exploded at=(1.0, 0.6, -9.5) riders=2 damaged=3 killed=1"));
            Assert.That(
                VehicleLog.UnknownPart("Jeep", "turbo"),
                Is.EqualTo("[Vehicle] 'Jeep' part 'turbo' is not in the spec; it takes damage unscaled"));
        }

        [Test]
        public void PartDamageIsScaledWithTheCalculatorsRounding()
        {
            Assert.That(DamageCalculator.Scale(40, 1f), Is.EqualTo(40));
            Assert.That(DamageCalculator.Scale(40, 1.5f), Is.EqualTo(60));
            Assert.That(DamageCalculator.Scale(5, 0.5f), Is.EqualTo(3), "2.5 rounds away from zero");
            Assert.That(DamageCalculator.Scale(1, 0.1f), Is.EqualTo(1), "a hit always does at least 1");
            Assert.That(DamageCalculator.Scale(40, 0f), Is.Zero, "a 0 multiplier makes the part immune");
            Assert.That(DamageCalculator.Scale(0, 2f), Is.Zero);
            Assert.That(DamageCalculator.Scale(int.MaxValue, 2f), Is.EqualTo(int.MaxValue));
            Assert.Throws<ArgumentOutOfRangeException>(() => DamageCalculator.Scale(-1, 1f));
            Assert.Throws<ArgumentOutOfRangeException>(() => DamageCalculator.Scale(1, -1f));
            Assert.Throws<ArgumentOutOfRangeException>(() => DamageCalculator.Scale(1, float.NaN));
        }
    }
}
