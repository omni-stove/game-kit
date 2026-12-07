using System.IO;
using System.Numerics;
using NUnit.Framework;

namespace Action3D.Core.Tests
{
    // キットの Resources/Action3D/tuning.json が読めて、コードの既定値と同じ中身かを確かめる。既定値はコードにだけ置き、JSON はその写しとして
    // ゲームが書き換える元にするので、両者がずれると「JSON を消したら動きが変わる」ことになるため。
    public sealed class ShippedTuningTests
    {
        private const string _file = "tuning.json";

        [Test]
        public void TheShippedTuningMatchesTheDefaults()
        {
            var spec = SpecJson.Parse(File.ReadAllText(PathOf(_file)), _file);
            var expected = Spec.Default;

            Assert.That(spec.StepsPerSecond, Is.EqualTo(expected.StepsPerSecond));
            Assert.That(spec.MaxStepsPerFrame, Is.EqualTo(expected.MaxStepsPerFrame));
            Assert.That(spec.BodyRadius, Is.EqualTo(expected.BodyRadius));
            Assert.That(spec.BodyHeight, Is.EqualTo(expected.BodyHeight));
            Assert.That(spec.RunSpeed, Is.EqualTo(expected.RunSpeed));
            Assert.That(spec.Acceleration, Is.EqualTo(expected.Acceleration));
            Assert.That(spec.Deceleration, Is.EqualTo(expected.Deceleration));
            Assert.That(spec.TurnDegreesPerSecond, Is.EqualTo(expected.TurnDegreesPerSecond));
            Assert.That(spec.AirControl, Is.EqualTo(expected.AirControl));
            Assert.That(spec.JumpHeight, Is.EqualTo(expected.JumpHeight));
            Assert.That(spec.JumpApexSeconds, Is.EqualTo(expected.JumpApexSeconds));
            Assert.That(spec.JumpCutFactor, Is.EqualTo(expected.JumpCutFactor));
            Assert.That(spec.MaxFallSpeed, Is.EqualTo(expected.MaxFallSpeed));
            Assert.That(spec.CoyoteSeconds, Is.EqualTo(expected.CoyoteSeconds));
            Assert.That(spec.JumpBufferSeconds, Is.EqualTo(expected.JumpBufferSeconds));
            Assert.That(spec.DoubleJumpHeight, Is.EqualTo(expected.DoubleJumpHeight));
            Assert.That(spec.AirJumps, Is.EqualTo(expected.AirJumps));
            Assert.That(spec.WallJumpHeight, Is.EqualTo(expected.WallJumpHeight));
            Assert.That(spec.WallJumpSpeed, Is.EqualTo(expected.WallJumpSpeed));
            Assert.That(spec.WallJumpLockSeconds, Is.EqualTo(expected.WallJumpLockSeconds));
            Assert.That(spec.GroundPoundHangSeconds, Is.EqualTo(expected.GroundPoundHangSeconds));
            Assert.That(spec.GroundPoundSpeed, Is.EqualTo(expected.GroundPoundSpeed));
            Assert.That(spec.MaxHealth, Is.EqualTo(expected.MaxHealth));
            Assert.That(spec.Lives, Is.EqualTo(expected.Lives));
            Assert.That(spec.CoinsPerHeal, Is.EqualTo(expected.CoinsPerHeal));
            Assert.That(spec.PickupRadius, Is.EqualTo(expected.PickupRadius));
            Assert.That(spec.InvulnerableSeconds, Is.EqualTo(expected.InvulnerableSeconds));
            Assert.That(spec.KnockbackSpeed, Is.EqualTo(expected.KnockbackSpeed));
            Assert.That(spec.KnockbackHeight, Is.EqualTo(expected.KnockbackHeight));
            Assert.That(spec.KnockbackSeconds, Is.EqualTo(expected.KnockbackSeconds));
            Assert.That(spec.StompBounceHeight, Is.EqualTo(expected.StompBounceHeight));
            Assert.That(spec.FallDamage, Is.EqualTo(expected.FallDamage));
            Assert.That(spec.BlinkSeconds, Is.EqualTo(expected.BlinkSeconds));
            Assert.That(spec.PickupSpinDegreesPerSecond, Is.EqualTo(expected.PickupSpinDegreesPerSecond));
        }

        // 体を tuning.json の値で動かし、最高点を書いた数で確かめる。ファイルのジャンプの高さを変えるとこのテストが落ちるので、
        // 動きが JSON から読んだ値で決まっていることが分かる。
        [Test]
        public void HoldingJumpWithTheShippedTuningPeaksAtThreeUnits()
        {
            var spec = SpecJson.Parse(File.ReadAllText(PathOf(_file)), _file);

            var peak = PlayerJumpTests.PeakOfJump(spec, new InputFrame(Vector2.Zero, 0f, false, true));

            // 刻みごとにしか見ないので、最高点を挟む刻みの分だけずれてよい。
            Assert.That(peak, Is.EqualTo(3f).Within(spec.Gravity * spec.StepSeconds * spec.StepSeconds));
        }

        // Unity はプロジェクトのルートで、dotnet は bin の下で走らせるので、両方から上へ探す。
        private static string PathOf(string file)
        {
            foreach (var start in new[] { Directory.GetCurrentDirectory(), TestContext.CurrentContext.TestDirectory })
            {
                for (var directory = new DirectoryInfo(start); directory != null; directory = directory.Parent)
                {
                    var path = Path.Combine(directory.FullName, "Assets", "kits", "action3d", "Resources", "Action3D", file);
                    if (File.Exists(path))
                    {
                        return path;
                    }
                }
            }

            Assert.Ignore("Assets/kits/action3d exists only in the game-kit repository, not in a project that installs the package");
            return null;
        }
    }
}
