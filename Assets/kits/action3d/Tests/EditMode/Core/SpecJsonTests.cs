using System.Collections.Generic;
using GameKit.Core;
using NUnit.Framework;

namespace Action3D.Core.Tests
{
    // Unity の EditMode テストと dotnet/Action3D.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class SpecJsonTests
    {
        private const string _source = "tuning.json";

        [Test]
        public void EveryItemWrittenIsRead()
        {
            var spec = SpecJson.Parse(
                "{ \"stepsPerSecond\": 50, \"maxStepsPerFrame\": 3, \"bodyRadius\": 0.5, \"bodyHeight\": 2, "
                + "\"runSpeed\": 6, \"acceleration\": 30, \"deceleration\": 45, \"turnDegreesPerSecond\": 360, \"airControl\": 0.25, "
                + "\"jumpHeight\": 2, \"jumpApexSeconds\": 0.5, \"jumpCutFactor\": 0.5, \"maxFallSpeed\": 15, "
                + "\"coyoteSeconds\": 0.2, \"jumpBufferSeconds\": 0.25, \"doubleJumpHeight\": 1, \"airJumps\": 2, "
                + "\"wallJumpHeight\": 1.5, \"wallJumpSpeed\": 5, \"wallJumpLockSeconds\": 0.3, "
                + "\"groundPoundHangSeconds\": 0.25, \"groundPoundSpeed\": 20 }",
                _source);

            Assert.That(spec.StepsPerSecond, Is.EqualTo(50));
            Assert.That(spec.MaxStepsPerFrame, Is.EqualTo(3));
            Assert.That(spec.BodyRadius, Is.EqualTo(0.5f));
            Assert.That(spec.BodyHeight, Is.EqualTo(2f));
            Assert.That(spec.RunSpeed, Is.EqualTo(6f));
            Assert.That(spec.Acceleration, Is.EqualTo(30f));
            Assert.That(spec.Deceleration, Is.EqualTo(45f));
            Assert.That(spec.TurnDegreesPerSecond, Is.EqualTo(360f));
            Assert.That(spec.AirControl, Is.EqualTo(0.25f));
            Assert.That(spec.JumpHeight, Is.EqualTo(2f));
            Assert.That(spec.JumpApexSeconds, Is.EqualTo(0.5f));

            // 2 の高さへ 0.5 秒で着く重力。
            Assert.That(spec.Gravity, Is.EqualTo(16f));
            Assert.That(spec.JumpSpeed, Is.EqualTo(8f));
            Assert.That(spec.JumpCutFactor, Is.EqualTo(0.5f));
            Assert.That(spec.MaxFallSpeed, Is.EqualTo(15f));
            Assert.That(spec.CoyoteSeconds, Is.EqualTo(0.2f));
            Assert.That(spec.JumpBufferSeconds, Is.EqualTo(0.25f));
            Assert.That(spec.DoubleJumpHeight, Is.EqualTo(1f));
            Assert.That(spec.AirJumps, Is.EqualTo(2));
            Assert.That(spec.WallJumpHeight, Is.EqualTo(1.5f));
            Assert.That(spec.WallJumpSpeed, Is.EqualTo(5f));
            Assert.That(spec.WallJumpLockSeconds, Is.EqualTo(0.3f));
            Assert.That(spec.GroundPoundHangSeconds, Is.EqualTo(0.25f));
            Assert.That(spec.GroundPoundSpeed, Is.EqualTo(20f));
        }

        [Test]
        public void TheGameRulesWrittenAreRead()
        {
            var spec = SpecJson.Parse(
                "{ \"jumpHeight\": 2, \"jumpApexSeconds\": 0.5, \"maxHealth\": 5, \"lives\": 4, \"coinsPerHeal\": 8, \"pickupRadius\": 0.75, "
                + "\"invulnerableSeconds\": 2, \"knockbackSpeed\": 4, \"knockbackHeight\": 0.5, \"knockbackSeconds\": 0.25, "
                + "\"stompBounceHeight\": 2, \"fallDamage\": 0, \"blinkSeconds\": 0.25, \"pickupSpinDegreesPerSecond\": -45 }",
                _source);

            Assert.That(spec.MaxHealth, Is.EqualTo(5));
            Assert.That(spec.Lives, Is.EqualTo(4));
            Assert.That(spec.CoinsPerHeal, Is.EqualTo(8));
            Assert.That(spec.PickupRadius, Is.EqualTo(0.75f));
            Assert.That(spec.InvulnerableSeconds, Is.EqualTo(2f));
            Assert.That(spec.KnockbackSpeed, Is.EqualTo(4f));
            Assert.That(spec.KnockbackHeight, Is.EqualTo(0.5f));
            Assert.That(spec.KnockbackSeconds, Is.EqualTo(0.25f));
            Assert.That(spec.StompBounceHeight, Is.EqualTo(2f));
            Assert.That(spec.FallDamage, Is.EqualTo(0));
            Assert.That(spec.BlinkSeconds, Is.EqualTo(0.25f));
            Assert.That(spec.PickupSpinDegreesPerSecond, Is.EqualTo(-45f));

            // 重力 16 で 0.5 と 2 の高さまで上がる速さ。
            Assert.That(spec.KnockbackVerticalSpeed, Is.EqualTo(4f).Within(1e-4f));
            Assert.That(spec.StompBounceSpeed, Is.EqualTo(8f).Within(1e-4f));
        }

        [TestCase("{ \"maxHealth\": 0 }", "maxHealth")]
        [TestCase("{ \"lives\": 0 }", "lives")]
        [TestCase("{ \"coinsPerHeal\": 0 }", "coinsPerHeal")]
        [TestCase("{ \"pickupRadius\": 0 }", "pickupRadius")]
        [TestCase("{ \"invulnerableSeconds\": -0.01 }", "invulnerableSeconds")]
        [TestCase("{ \"knockbackSpeed\": -0.01 }", "knockbackSpeed")]
        [TestCase("{ \"knockbackHeight\": -0.01 }", "knockbackHeight")]
        [TestCase("{ \"knockbackSeconds\": -0.01 }", "knockbackSeconds")]
        [TestCase("{ \"stompBounceHeight\": 0 }", "stompBounceHeight")]
        [TestCase("{ \"fallDamage\": -1 }", "fallDamage")]
        [TestCase("{ \"blinkSeconds\": 0 }", "blinkSeconds")]
        public void GameRulesJustPastTheEdgesNameTheirItem(string json, string item)
        {
            var e = Assert.Throws<TuningJsonException>(() => SpecJson.Parse(json, _source));

            Assert.That(e.Item, Is.EqualTo(item));
        }

        [Test]
        public void ItemsLeftOutKeepTheirDefaults()
        {
            var spec = SpecJson.Parse("{ \"runSpeed\": 5 }", _source);

            Assert.That(spec.RunSpeed, Is.EqualTo(5f));
            Assert.That(spec.StepsPerSecond, Is.EqualTo(Spec.DefaultStepsPerSecond));
            Assert.That(spec.JumpHeight, Is.EqualTo(Spec.DefaultJumpHeight));
            Assert.That(spec.JumpApexSeconds, Is.EqualTo(Spec.DefaultJumpApexSeconds));
            Assert.That(spec.CoyoteSeconds, Is.EqualTo(Spec.DefaultCoyoteSeconds));
            Assert.That(spec.AirJumps, Is.EqualTo(Spec.DefaultAirJumps));
            Assert.That(spec.GroundPoundSpeed, Is.EqualTo(Spec.DefaultGroundPoundSpeed));
        }

        [Test]
        public void OnlyTheJumpHeightWrittenKeepsTheKitsApexTime()
        {
            var spec = SpecJson.Parse("{ \"jumpHeight\": 4 }", _source);

            Assert.That(spec.JumpHeight, Is.EqualTo(4f));
            Assert.That(spec.JumpApexSeconds, Is.EqualTo(Spec.DefaultJumpApexSeconds));
        }

        [Test]
        public void NoJumpWrittenUsesTheKitsDefaultJump()
        {
            var spec = SpecJson.Parse("{ \"runSpeed\": 5 }", _source);

            Assert.That(spec.Jump.JumpHeight, Is.EqualTo(Spec.DefaultJump.JumpHeight));
            Assert.That(spec.Jump.JumpApexSeconds, Is.EqualTo(Spec.DefaultJump.JumpApexSeconds));
        }

        [TestCase("{ \"airControl\": 0 }")]
        [TestCase("{ \"airControl\": 1 }")]
        [TestCase("{ \"jumpCutFactor\": 0 }")]
        [TestCase("{ \"jumpCutFactor\": 1 }")]
        [TestCase("{ \"coyoteSeconds\": 0 }")]
        [TestCase("{ \"jumpBufferSeconds\": 0 }")]
        [TestCase("{ \"wallJumpLockSeconds\": 0 }")]
        [TestCase("{ \"airJumps\": 0 }")]
        [TestCase("{ \"groundPoundHangSeconds\": 0 }")]
        [TestCase("{ \"stepsPerSecond\": 1, \"maxStepsPerFrame\": 1 }")]
        public void TheEdgesAreAccepted(string json)
        {
            Assert.DoesNotThrow(() => SpecJson.Parse(json, _source));
        }

        [TestCase("{ \"stepsPerSecond\": 0 }", "stepsPerSecond")]
        [TestCase("{ \"maxStepsPerFrame\": 0 }", "maxStepsPerFrame")]
        [TestCase("{ \"bodyRadius\": 0 }", "bodyRadius")]
        [TestCase("{ \"bodyHeight\": -1 }", "bodyHeight")]
        [TestCase("{ \"runSpeed\": 0 }", "runSpeed")]
        [TestCase("{ \"acceleration\": 0 }", "acceleration")]
        [TestCase("{ \"deceleration\": 0 }", "deceleration")]
        [TestCase("{ \"turnDegreesPerSecond\": 0 }", "turnDegreesPerSecond")]
        [TestCase("{ \"airControl\": 1.01 }", "airControl")]
        [TestCase("{ \"airControl\": -0.01 }", "airControl")]
        [TestCase("{ \"jumpHeight\": 0 }", "jumpHeight")]
        [TestCase("{ \"jumpApexSeconds\": 0 }", "jumpApexSeconds")]
        [TestCase("{ \"jumpHeight\": 1e30, \"jumpApexSeconds\": 1e-10 }", "jumpApexSeconds")]
        [TestCase("{ \"jumpCutFactor\": 1.5 }", "jumpCutFactor")]
        [TestCase("{ \"maxFallSpeed\": 0 }", "maxFallSpeed")]
        [TestCase("{ \"coyoteSeconds\": -0.01 }", "coyoteSeconds")]
        [TestCase("{ \"jumpBufferSeconds\": -0.01 }", "jumpBufferSeconds")]
        [TestCase("{ \"doubleJumpHeight\": 0 }", "doubleJumpHeight")]
        [TestCase("{ \"airJumps\": -1 }", "airJumps")]
        [TestCase("{ \"wallJumpHeight\": 0 }", "wallJumpHeight")]
        [TestCase("{ \"wallJumpSpeed\": 0 }", "wallJumpSpeed")]
        [TestCase("{ \"wallJumpLockSeconds\": -0.01 }", "wallJumpLockSeconds")]
        [TestCase("{ \"groundPoundHangSeconds\": -0.01 }", "groundPoundHangSeconds")]
        [TestCase("{ \"groundPoundSpeed\": 0 }", "groundPoundSpeed")]
        public void ValuesJustPastTheEdgesNameTheirItem(string json, string item)
        {
            var e = Assert.Throws<TuningJsonException>(() => SpecJson.Parse(json, _source));

            Assert.That(e.Item, Is.EqualTo(item));
            Assert.That(e.SourceName, Is.EqualTo(_source));
        }

        [TestCase("{ \"runSpeed\": \"8\" }", "runSpeed")]
        [TestCase("{ \"runSpeed\": null }", "runSpeed")]
        [TestCase("{ \"airJumps\": 1.5 }", "airJumps")]
        [TestCase("{ \"gravity\": 40 }", "gravity")]
        [TestCase("{ \"runSpeed\": 8 ", null)]
        [TestCase("[ 8 ]", null)]
        public void JsonThatDoesNotFitNamesTheItem(string json, string item)
        {
            var e = Assert.Throws<TuningJsonException>(() => SpecJson.Parse(json, _source));

            Assert.That(e.Item, Is.EqualTo(item));
            Assert.That(e.SourceName, Is.EqualTo(_source));
        }

        [Test]
        public void ReadFallsBackToTheDefaultsWhenTheFileIsMissing()
        {
            var problems = new List<string>();

            var spec = SpecJson.Read(null, "Action3D/tuning", problems);

            Assert.That(spec, Is.SameAs(Spec.Default));
            Assert.That(problems, Has.Count.EqualTo(1));
            Assert.That(problems[0], Is.EqualTo("[Action3D] no 'Action3D/tuning' was found; using the built-in defaults"));
        }

        [Test]
        public void AMissingFileWithoutANameIsReportedWithAnEmptyName()
        {
            var problems = new List<string>();

            var spec = SpecJson.Read(null, null, problems);

            Assert.That(spec, Is.SameAs(Spec.Default));
            Assert.That(problems, Has.Count.EqualTo(1));
            Assert.That(problems[0], Is.EqualTo("[Action3D] no '' was found; using the built-in defaults"));
        }

        [Test]
        public void ReadFallsBackToTheDefaultsWhenTheFileIsBroken()
        {
            var problems = new List<string>();

            var spec = SpecJson.Read("{ \"runSpeed\": 0 }", _source, problems);

            Assert.That(spec, Is.SameAs(Spec.Default));
            Assert.That(problems, Has.Count.EqualTo(1));
            Assert.That(problems[0], Does.StartWith("[Action3D] ").And.Contain("runSpeed").And.EndWith("; using the built-in defaults"));
        }

        [Test]
        public void ReadReturnsWhatTheFileSaysWhenItIsFine()
        {
            var problems = new List<string>();

            var spec = SpecJson.Read("{ \"runSpeed\": 5 }", _source, problems);

            Assert.That(spec.RunSpeed, Is.EqualTo(5f));
            Assert.That(problems, Is.Empty);
        }
    }
}
