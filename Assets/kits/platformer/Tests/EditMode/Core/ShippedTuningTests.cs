using System.IO;
using NUnit.Framework;

namespace Platformer.Core.Tests
{
    // キットの Resources/Platformer/tuning.json が読めて、コードの既定値と同じ中身かを確かめる。既定値はコードにだけ置き、JSON はその写しとして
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
            Assert.That(spec.BodyWidth, Is.EqualTo(expected.BodyWidth));
            Assert.That(spec.BodyHeight, Is.EqualTo(expected.BodyHeight));
            Assert.That(spec.RunSpeed, Is.EqualTo(expected.RunSpeed));
            Assert.That(spec.GroundAcceleration, Is.EqualTo(expected.GroundAcceleration));
            Assert.That(spec.GroundDeceleration, Is.EqualTo(expected.GroundDeceleration));
            Assert.That(spec.AirControl, Is.EqualTo(expected.AirControl));
            Assert.That(spec.JumpHeight, Is.EqualTo(expected.JumpHeight));
            Assert.That(spec.JumpApexSeconds, Is.EqualTo(expected.JumpApexSeconds));
            Assert.That(spec.JumpCutFactor, Is.EqualTo(expected.JumpCutFactor));
            Assert.That(spec.MaxFallSpeed, Is.EqualTo(expected.MaxFallSpeed));
            Assert.That(spec.CoyoteSeconds, Is.EqualTo(expected.CoyoteSeconds));
            Assert.That(spec.JumpBufferSeconds, Is.EqualTo(expected.JumpBufferSeconds));
            Assert.That(spec.WallSlideSpeed, Is.EqualTo(expected.WallSlideSpeed));
            Assert.That(spec.WallJumpHeight, Is.EqualTo(expected.WallJumpHeight));
            Assert.That(spec.WallJumpSpeed, Is.EqualTo(expected.WallJumpSpeed));
            Assert.That(spec.WallJumpLockSeconds, Is.EqualTo(expected.WallJumpLockSeconds));
            Assert.That(spec.DoubleJumpHeight, Is.EqualTo(expected.DoubleJumpHeight));
            Assert.That(spec.AirJumps, Is.EqualTo(expected.AirJumps));
            Assert.That(spec.DashSpeed, Is.EqualTo(expected.DashSpeed));
            Assert.That(spec.DashSeconds, Is.EqualTo(expected.DashSeconds));
            Assert.That(spec.DashCooldownSeconds, Is.EqualTo(expected.DashCooldownSeconds));
            Assert.That(spec.PlayerMaxHealth, Is.EqualTo(expected.PlayerMaxHealth));
            Assert.That(spec.InvulnerableSeconds, Is.EqualTo(expected.InvulnerableSeconds));
            Assert.That(spec.KnockbackSpeed, Is.EqualTo(expected.KnockbackSpeed));
            Assert.That(spec.KnockbackHeight, Is.EqualTo(expected.KnockbackHeight));
            Assert.That(spec.KnockbackSeconds, Is.EqualTo(expected.KnockbackSeconds));
            Assert.That(spec.AttackReach, Is.EqualTo(expected.AttackReach));
            Assert.That(spec.AttackHeight, Is.EqualTo(expected.AttackHeight));
            Assert.That(spec.AttackDamage, Is.EqualTo(expected.AttackDamage));
            Assert.That(spec.AttackSeconds, Is.EqualTo(expected.AttackSeconds));
            Assert.That(spec.AttackCooldownSeconds, Is.EqualTo(expected.AttackCooldownSeconds));
            Assert.That(spec.SpikeDamage, Is.EqualTo(expected.SpikeDamage));
            Assert.That(spec.CameraHeight, Is.EqualTo(expected.CameraHeight));
            Assert.That(spec.CameraDistance, Is.EqualTo(expected.CameraDistance));
            Assert.That(spec.BlinkSeconds, Is.EqualTo(expected.BlinkSeconds));
            Assert.That(spec.Ghost, Is.EqualTo(expected.Ghost));
            Assert.That(spec.FlipbookStates.FallbackClipId, Is.EqualTo(expected.FlipbookStates.FallbackClipId));
            Assert.That(spec.FlipbookStates.States, Has.Count.EqualTo(expected.FlipbookStates.States.Count));
            for (var i = 0; i < expected.FlipbookStates.States.Count; i++)
            {
                Assert.That(spec.FlipbookStates.States[i].StateKey, Is.EqualTo(expected.FlipbookStates.States[i].StateKey));
                Assert.That(spec.FlipbookStates.States[i].ClipId, Is.EqualTo(expected.FlipbookStates.States[i].ClipId));
            }
        }

        // 自機と敵のどの状態も、出荷の表でクリップに結び付いている。
        [Test]
        public void TheShippedFlipbookTableCoversEveryState()
        {
            var spec = SpecJson.Parse(File.ReadAllText(PathOf(_file)), _file);

            foreach (var state in ActorStates.All)
            {
                Assert.That(spec.FlipbookStates.TryGet(state, out _), Is.True, state);
            }
        }

        // 期待値を tuning.json のジャンプの高さから出すので、ファイルの高さを変えてもこのテストは書き直さずに通る。
        [Test]
        public void HoldingJumpPeaksAtTheShippedJumpHeight()
        {
            var spec = SpecJson.Parse(File.ReadAllText(PathOf(_file)), _file);

            var peak = PlayerTests.PeakOfJump(spec, new InputFrame(0f, false, true, false));

            // 刻みごとにしか見ないので、最高点を挟む刻みの分だけずれてよい。
            Assert.That(peak, Is.EqualTo(spec.JumpHeight).Within(spec.Gravity * spec.StepSeconds * spec.StepSeconds));
        }

        // Unity はプロジェクトのルートで、dotnet は bin の下で走らせるので、両方から上へ探す。
        private static string PathOf(string file)
        {
            foreach (var start in new[] { Directory.GetCurrentDirectory(), TestContext.CurrentContext.TestDirectory })
            {
                for (var directory = new DirectoryInfo(start); directory != null; directory = directory.Parent)
                {
                    var path = Path.Combine(directory.FullName, "Assets", "kits", "platformer", "Resources", "Platformer", file);
                    if (File.Exists(path))
                    {
                        return path;
                    }
                }
            }

            Assert.Ignore("Assets/kits/platformer exists only in the game-kit repository, not in a project that installs the package");
            return null;
        }
    }
}
