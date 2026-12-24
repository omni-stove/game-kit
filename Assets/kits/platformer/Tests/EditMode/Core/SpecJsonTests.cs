using System.Collections.Generic;
using GameKit.Core;
using NUnit.Framework;

namespace Platformer.Core.Tests
{
    // Unity の EditMode テストと dotnet/Platformer.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class SpecJsonTests
    {
        private const string _source = "tuning.json";

        [Test]
        public void EveryItemWrittenIsRead()
        {
            var spec = SpecJson.Parse(
                "{ \"stepsPerSecond\": 50, \"maxStepsPerFrame\": 3, \"bodyWidth\": 0.5, \"bodyHeight\": 1, "
                + "\"runSpeed\": 6, \"groundAcceleration\": 40, \"groundDeceleration\": 50, \"airControl\": 0.25, "
                + "\"jumpHeight\": 2, \"jumpApexSeconds\": 0.5, \"jumpCutFactor\": 0.5, \"maxFallSpeed\": 15, "
                + "\"coyoteSeconds\": 0.2, \"jumpBufferSeconds\": 0.25, "
                + "\"wallSlideSpeed\": 2, \"wallJumpHeight\": 1.5, \"wallJumpSpeed\": 7, \"wallJumpLockSeconds\": 0.3, "
                + "\"doubleJumpHeight\": 1, \"airJumps\": 2, "
                + "\"dashSpeed\": 12, \"dashSeconds\": 0.2, \"dashCooldownSeconds\": 0.5 }",
                _source);

            Assert.That(spec.StepsPerSecond, Is.EqualTo(50));
            Assert.That(spec.MaxStepsPerFrame, Is.EqualTo(3));
            Assert.That(spec.BodyWidth, Is.EqualTo(0.5f));
            Assert.That(spec.BodyHeight, Is.EqualTo(1f));
            Assert.That(spec.RunSpeed, Is.EqualTo(6f));
            Assert.That(spec.GroundAcceleration, Is.EqualTo(40f));
            Assert.That(spec.GroundDeceleration, Is.EqualTo(50f));
            Assert.That(spec.AirControl, Is.EqualTo(0.25f));
            Assert.That(spec.JumpHeight, Is.EqualTo(2f));
            Assert.That(spec.JumpApexSeconds, Is.EqualTo(0.5f));
            Assert.That(spec.Gravity, Is.EqualTo(16f));
            Assert.That(spec.JumpCutFactor, Is.EqualTo(0.5f));
            Assert.That(spec.MaxFallSpeed, Is.EqualTo(15f));
            Assert.That(spec.CoyoteSeconds, Is.EqualTo(0.2f));
            Assert.That(spec.JumpBufferSeconds, Is.EqualTo(0.25f));
            Assert.That(spec.WallSlideSpeed, Is.EqualTo(2f));
            Assert.That(spec.WallJumpHeight, Is.EqualTo(1.5f));
            Assert.That(spec.WallJumpSpeed, Is.EqualTo(7f));
            Assert.That(spec.WallJumpLockSeconds, Is.EqualTo(0.3f));
            Assert.That(spec.DoubleJumpHeight, Is.EqualTo(1f));
            Assert.That(spec.AirJumps, Is.EqualTo(2));
            Assert.That(spec.DashSpeed, Is.EqualTo(12f));
            Assert.That(spec.DashSeconds, Is.EqualTo(0.2f));
            Assert.That(spec.DashCooldownSeconds, Is.EqualTo(0.5f));
        }

        [Test]
        public void TheGhostIsShownUnlessTheTuningTurnsItOff()
        {
            Assert.That(Spec.Default.Ghost, Is.True);
            Assert.That(SpecJson.Parse("{ }", _source).Ghost, Is.True);
            Assert.That(SpecJson.Parse("{ \"ghost\": false }", _source).Ghost, Is.False);
            Assert.That(SpecJson.ItemNames, Has.Member(SpecJson.GhostItem));
        }

        [Test]
        public void EveryCombatItemWrittenIsRead()
        {
            var spec = SpecJson.Parse(
                "{ \"jumpHeight\": 2, \"jumpApexSeconds\": 0.5, \"playerMaxHealth\": 3, \"invulnerableSeconds\": 0.5, \"knockbackSpeed\": 4, "
                + "\"knockbackHeight\": 2, \"knockbackSeconds\": 0.1, \"attackReach\": 2, \"attackHeight\": 0.5, \"attackDamage\": 3, "
                + "\"attackSeconds\": 0.2, \"attackCooldownSeconds\": 0.4, \"spikeDamage\": 2 }",
                _source);

            Assert.That(spec.PlayerMaxHealth, Is.EqualTo(3));
            Assert.That(spec.InvulnerableSeconds, Is.EqualTo(0.5f));
            Assert.That(spec.KnockbackSpeed, Is.EqualTo(4f));
            Assert.That(spec.KnockbackHeight, Is.EqualTo(2f));

            // 重力 16 で 2 の高さまで浮く速さ。
            Assert.That(spec.KnockbackVerticalSpeed, Is.EqualTo(8f).Within(1e-4f));
            Assert.That(spec.KnockbackSeconds, Is.EqualTo(0.1f));
            Assert.That(spec.AttackReach, Is.EqualTo(2f));
            Assert.That(spec.AttackHeight, Is.EqualTo(0.5f));
            Assert.That(spec.AttackDamage, Is.EqualTo(3));
            Assert.That(spec.AttackSeconds, Is.EqualTo(0.2f));
            Assert.That(spec.AttackCooldownSeconds, Is.EqualTo(0.4f));
            Assert.That(spec.SpikeDamage, Is.EqualTo(2));
        }

        [Test]
        public void ACombatValueThatCannotWorkIsRefusedAtItsItem()
        {
            Assert.That(Assert.Throws<TuningJsonException>(() => SpecJson.Parse("{ \"playerMaxHealth\": 0 }", _source)).Item, Is.EqualTo("playerMaxHealth"));
            Assert.That(Assert.Throws<TuningJsonException>(() => SpecJson.Parse("{ \"attackReach\": 0 }", _source)).Item, Is.EqualTo("attackReach"));
            Assert.That(Assert.Throws<TuningJsonException>(() => SpecJson.Parse("{ \"spikeDamage\": -1 }", _source)).Item, Is.EqualTo("spikeDamage"));
        }

        [Test]
        public void TheCameraHeightWrittenIsReadAndMustBePositive()
        {
            Assert.That(SpecJson.Parse("{ \"cameraHeight\": 9.5 }", _source).CameraHeight, Is.EqualTo(9.5f));
            Assert.That(SpecJson.Parse("{ }", _source).CameraHeight, Is.EqualTo(Spec.DefaultCameraHeight));
            Assert.That(Assert.Throws<TuningJsonException>(() => SpecJson.Parse("{ \"cameraHeight\": 0 }", _source)).Item, Is.EqualTo("cameraHeight"));
        }

        [Test]
        public void TheCameraDistanceWrittenIsReadAndMustBePositive()
        {
            Assert.That(SpecJson.Parse("{ \"cameraDistance\": 25 }", _source).CameraDistance, Is.EqualTo(25f));
            Assert.That(SpecJson.Parse("{ }", _source).CameraDistance, Is.EqualTo(Spec.DefaultCameraDistance));
            Assert.That(Assert.Throws<TuningJsonException>(() => SpecJson.Parse("{ \"cameraDistance\": 0 }", _source)).Item, Is.EqualTo("cameraDistance"));
        }

        [Test]
        public void TheBlinkWrittenIsReadAndMustBePositive()
        {
            Assert.That(SpecJson.Parse("{ \"blinkSeconds\": 0.2 }", _source).BlinkSeconds, Is.EqualTo(0.2f));
            Assert.That(SpecJson.Parse("{ }", _source).BlinkSeconds, Is.EqualTo(Spec.DefaultBlinkSeconds));
            Assert.That(Assert.Throws<TuningJsonException>(() => SpecJson.Parse("{ \"blinkSeconds\": 0 }", _source)).Item, Is.EqualTo("blinkSeconds"));
        }

        [Test]
        public void TheFlipbookStateTableWrittenIsRead()
        {
            var spec = SpecJson.Parse(
                "{ \"flipbookStates\": { \"fallbackClipId\": \"stand\", \"states\": ["
                + "{ \"stateKey\": \"run\", \"clipId\": \"hero-run\" }, { \"stateKey\": \"defeated\", \"clipId\": \"hero-down\" }] } }",
                _source);

            Assert.That(spec.FlipbookStates.ClipFor(ActorStates.Run), Is.EqualTo("hero-run"));
            Assert.That(spec.FlipbookStates.ClipFor(ActorStates.Defeated), Is.EqualTo("hero-down"));
            Assert.That(spec.FlipbookStates.ClipFor(ActorStates.Jump), Is.EqualTo("stand"));
            Assert.That(spec.FlipbookStates.States, Has.Count.EqualTo(2));
        }

        [Test]
        public void TheFlipbookStateTableLeftOutIsTheDefault()
        {
            Assert.That(SpecJson.Parse("{ }", _source).FlipbookStates, Is.SameAs(Spec.DefaultFlipbookStates));
            Assert.That(new Spec().FlipbookStates, Is.SameAs(Spec.DefaultFlipbookStates));
        }

        [TestCase("{ \"flipbookStates\": { } }", "flipbookStates.states")]
        [TestCase("{ \"flipbookStates\": { \"states\": [ { \"stateKey\": \"run\" } ] } }", "flipbookStates.states[0].clipId")]
        [TestCase("{ \"flipbookStates\": { \"states\": [ { \"stateKey\": \"run\", \"clipId\": \"a\" }, { \"stateKey\": \"run\", \"clipId\": \"b\" } ] } }", "flipbookStates.states[1].stateKey")]
        [TestCase("{ \"flipbookStates\": { \"states\": [], \"fallback\": \"idle\" } }", "flipbookStates.fallback")]
        public void AWrongFlipbookStateTableNamesItsItem(string json, string item)
        {
            var e = Assert.Throws<TuningJsonException>(() => SpecJson.Parse(json, _source));

            Assert.That(e.Item, Is.EqualTo(item));
            Assert.That(e.SourceName, Is.EqualTo(_source));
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
            Assert.That(spec.DashSeconds, Is.EqualTo(Spec.DefaultDashSeconds));
        }

        [TestCase("{ \"airControl\": 0 }")]
        [TestCase("{ \"airControl\": 1 }")]
        [TestCase("{ \"jumpCutFactor\": 0 }")]
        [TestCase("{ \"jumpCutFactor\": 1 }")]
        [TestCase("{ \"coyoteSeconds\": 0 }")]
        [TestCase("{ \"jumpBufferSeconds\": 0 }")]
        [TestCase("{ \"wallJumpLockSeconds\": 0 }")]
        [TestCase("{ \"airJumps\": 0 }")]
        [TestCase("{ \"dashCooldownSeconds\": 0 }")]
        [TestCase("{ \"stepsPerSecond\": 1, \"maxStepsPerFrame\": 1 }")]
        public void TheEdgesAreAccepted(string json)
        {
            Assert.DoesNotThrow(() => SpecJson.Parse(json, _source));
        }

        [TestCase("{ \"stepsPerSecond\": 0 }", "stepsPerSecond")]
        [TestCase("{ \"maxStepsPerFrame\": 0 }", "maxStepsPerFrame")]
        [TestCase("{ \"bodyWidth\": 0 }", "bodyWidth")]
        [TestCase("{ \"bodyHeight\": -1 }", "bodyHeight")]
        [TestCase("{ \"runSpeed\": 0 }", "runSpeed")]
        [TestCase("{ \"groundAcceleration\": 0 }", "groundAcceleration")]
        [TestCase("{ \"groundDeceleration\": 0 }", "groundDeceleration")]
        [TestCase("{ \"airControl\": 1.01 }", "airControl")]
        [TestCase("{ \"airControl\": -0.01 }", "airControl")]
        [TestCase("{ \"jumpHeight\": 0 }", "jumpHeight")]
        [TestCase("{ \"jumpApexSeconds\": 0 }", "jumpApexSeconds")]
        [TestCase("{ \"jumpCutFactor\": 1.5 }", "jumpCutFactor")]
        [TestCase("{ \"maxFallSpeed\": 0 }", "maxFallSpeed")]
        [TestCase("{ \"coyoteSeconds\": -0.01 }", "coyoteSeconds")]
        [TestCase("{ \"jumpBufferSeconds\": -0.01 }", "jumpBufferSeconds")]
        [TestCase("{ \"wallSlideSpeed\": 0 }", "wallSlideSpeed")]
        [TestCase("{ \"wallJumpHeight\": 0 }", "wallJumpHeight")]
        [TestCase("{ \"wallJumpSpeed\": 0 }", "wallJumpSpeed")]
        [TestCase("{ \"wallJumpLockSeconds\": -0.01 }", "wallJumpLockSeconds")]
        [TestCase("{ \"doubleJumpHeight\": 0 }", "doubleJumpHeight")]
        [TestCase("{ \"airJumps\": -1 }", "airJumps")]
        [TestCase("{ \"dashSpeed\": 0 }", "dashSpeed")]
        [TestCase("{ \"dashSeconds\": 0 }", "dashSeconds")]
        [TestCase("{ \"dashCooldownSeconds\": -0.01 }", "dashCooldownSeconds")]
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

            var spec = SpecJson.Read(null, "Platformer/tuning", problems);

            Assert.That(spec, Is.SameAs(Spec.Default));
            Assert.That(problems, Has.Count.EqualTo(1));
            Assert.That(problems[0], Is.EqualTo("[Platformer] no 'Platformer/tuning' was found; using the built-in defaults"));
        }

        [Test]
        public void ReadNamesAnUnnamedMissingFileAsEmpty()
        {
            var problems = new List<string>();

            SpecJson.Read(null, null, problems);

            Assert.That(problems, Has.Count.EqualTo(1));
            Assert.That(problems[0], Is.EqualTo("[Platformer] no '' was found; using the built-in defaults"));
        }

        [Test]
        public void ReadRefusesNoProblemList()
        {
            Assert.Throws<System.ArgumentNullException>(() => SpecJson.Read("{}", _source, null));
        }

        [Test]
        public void ReadFallsBackToTheDefaultsWhenTheFileIsBroken()
        {
            var problems = new List<string>();

            var spec = SpecJson.Read("{ \"runSpeed\": 0 }", _source, problems);

            Assert.That(spec, Is.SameAs(Spec.Default));
            Assert.That(problems, Has.Count.EqualTo(1));
            Assert.That(problems[0], Does.StartWith("[Platformer] ").And.Contain("runSpeed").And.EndWith("; using the built-in defaults"));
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
