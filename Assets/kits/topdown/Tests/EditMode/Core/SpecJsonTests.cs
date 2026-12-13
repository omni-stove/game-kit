using System.Numerics;
using GameKit.Core;
using GameKit.World;
using NUnit.Framework;

namespace TopDown.Core.Tests
{
    // Unity の EditMode テストと dotnet/TopDown.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class SpecJsonTests
    {
        private const string _source = "tuning.json";

        [Test]
        public void TheHealthBarSizeIsReadAndKeepsTheDefaultForTheRest()
        {
            var spec = SpecJson.Parse("{ \"healthBar\": { \"height\": 0.2, \"gap\": 0 } }", _source);

            Assert.That(spec.HealthBar.Height, Is.EqualTo(0.2f));
            Assert.That(spec.HealthBar.Gap, Is.Zero);
            Assert.That(spec.HealthBar.Width, Is.EqualTo(1f));
            Assert.That(spec.HealthBar.Depth, Is.EqualTo(0.15f));
            Assert.That(SpecJson.Parse("{}", _source).HealthBar, Is.SameAs(Spec.DefaultHealthBar));
            Assert.That(Spec.Default.HealthBar, Is.SameAs(HealthBarSpec.Default));
            Assert.That(Assert.Throws<TuningJsonException>(() => SpecJson.Parse("{ \"healthBar\": { \"gap\": -1 } }", _source)).Item, Is.EqualTo("healthBar.gap"));
        }

        [Test]
        public void TheHealthBarFacingIsRead()
        {
            Assert.That(SpecJson.Parse("{}", _source).HealthBar.Facing, Is.EqualTo(CameraFacing.None));
            Assert.That(SpecJson.Parse("{ \"healthBar\": { \"facing\": \"YAxis\" } }", _source).HealthBar.Facing, Is.EqualTo(CameraFacing.YAxis));
        }

        [Test]
        public void TheFlipbookStatesAndTheHurtPoseAreRead()
        {
            var spec = SpecJson.Parse(
                "{ \"hurtPoseSeconds\": 0.5, \"flipbookStates\": { \"states\": ["
                + "{ \"stateKey\": \"walk.left\", \"clipId\": \"walk-side\" }], \"fallbackClipId\": \"stand\" } }",
                _source);

            Assert.That(spec.HurtPoseSeconds, Is.EqualTo(0.5f));
            Assert.That(spec.FlipbookStates.ClipFor("walk.left"), Is.EqualTo("walk-side"));
            Assert.That(spec.FlipbookStates.ClipFor("walk"), Is.EqualTo("stand"));
        }

        [Test]
        public void WithoutTheItemsTheFlipbookStatesNameEachPoseByItsKey()
        {
            var spec = SpecJson.Parse("{}", _source);

            Assert.That(spec.HurtPoseSeconds, Is.EqualTo(0.3f));
            Assert.That(spec.FlipbookStates, Is.SameAs(Spec.DefaultFlipbookStates));
            Assert.That(spec.FlipbookStates.ClipFor("idle"), Is.EqualTo("idle"));
            Assert.That(spec.FlipbookStates.ClipFor("walk"), Is.EqualTo("walk"));
            Assert.That(spec.FlipbookStates.ClipFor("attack"), Is.EqualTo("attack"));
            Assert.That(spec.FlipbookStates.ClipFor("hurt"), Is.EqualTo("hurt"));
            Assert.That(spec.FlipbookStates.ClipFor("dead"), Is.EqualTo("dead"));
            Assert.That(spec.FlipbookStates.FallbackClipId, Is.EqualTo("idle"));
        }

        [Test]
        public void EveryItemWrittenIsRead()
        {
            var spec = SpecJson.Parse(
                "{ \"playerRadius\": 0.5, \"playerHeight\": 2, \"moveSpeed\": 7.5, \"attackMoveFactor\": 0.6, \"gravity\": 9.5, \"playerMaxHealth\": 150, "
                + "\"slopeLimitDegrees\": 30, \"stepOffset\": 0.2, \"skinWidth\": 0.03, "
                + "\"dodgeDistance\": 6, \"dodgeSeconds\": 0.5, \"dodgeCharges\": 3, \"dodgeRechargeSeconds\": 2, \"dodgeCooldownSeconds\": 0.1, \"dodgeInvulnerable\": false, "
                + "\"attack\": { \"range\": 2.5, \"arcDegrees\": 180, \"damage\": 20, \"windupSeconds\": 0.3, \"cooldownSeconds\": 0.9 }, "
                + "\"timeLimitSeconds\": 120, \"cameraOffset\": [1, 10, -4], \"scorePerRoom\": 2, \"stepsPerSecond\": 50, \"maxStepsPerFrame\": 3 }",
                _source);

            Assert.That(spec.PlayerRadius, Is.EqualTo(0.5f));
            Assert.That(spec.PlayerHeight, Is.EqualTo(2f));
            Assert.That(spec.MoveSpeed, Is.EqualTo(7.5f));
            Assert.That(spec.AttackMoveFactor, Is.EqualTo(0.6f));
            Assert.That(spec.Gravity, Is.EqualTo(9.5f));
            Assert.That(spec.PlayerMaxHealth, Is.EqualTo(150));
            Assert.That(spec.Mover.SlopeLimitDegrees, Is.EqualTo(30f));
            Assert.That(spec.Mover.StepOffset, Is.EqualTo(0.2f));
            Assert.That(spec.Mover.SkinWidth, Is.EqualTo(0.03f));
            Assert.That(spec.Mover.LayerMask, Is.EqualTo(CapsuleMoverSpec.DefaultLayerMask), "the tuning has no layer mask, so every layer is walked on");
            Assert.That(spec.DodgeDistance, Is.EqualTo(6f));
            Assert.That(spec.DodgeSeconds, Is.EqualTo(0.5f));
            Assert.That(spec.DodgeSpeed, Is.EqualTo(12f));
            Assert.That(spec.DodgeCharges, Is.EqualTo(3));
            Assert.That(spec.DodgeRechargeSeconds, Is.EqualTo(2f));
            Assert.That(spec.DodgeCooldownSeconds, Is.EqualTo(0.1f));
            Assert.That(spec.Dodge.MaxCharges, Is.EqualTo(3));
            Assert.That(spec.DodgeInvulnerable, Is.False);
            Assert.That(spec.Attack.Range, Is.EqualTo(2.5f));
            Assert.That(spec.Attack.ArcDegrees, Is.EqualTo(180f));
            Assert.That(spec.Attack.Damage, Is.EqualTo(20));
            Assert.That(spec.Attack.WindupSeconds, Is.EqualTo(0.3f));
            Assert.That(spec.Attack.CooldownSeconds, Is.EqualTo(0.9f));
            Assert.That(spec.Attack.StatusEffect, Is.Null);
            Assert.That(spec.TimeLimitSeconds, Is.EqualTo(120f));
            Assert.That(spec.CameraOffset, Is.EqualTo(new Vector3(1f, 10f, -4f)));
            Assert.That(spec.ScorePerRoom, Is.EqualTo(2));
            Assert.That(spec.StepsPerSecond, Is.EqualTo(50));
            Assert.That(spec.StepSeconds, Is.EqualTo(0.02f));
            Assert.That(spec.MaxStepsPerFrame, Is.EqualTo(3));
        }

        [Test]
        public void ItemsLeftOutKeepTheirDefaults()
        {
            var spec = SpecJson.Parse("{}", _source);

            Assert.That(spec.PlayerRadius, Is.EqualTo(Spec.DefaultPlayerRadius));
            Assert.That(spec.PlayerHeight, Is.EqualTo(Spec.DefaultPlayerHeight));
            Assert.That(spec.AttackMoveFactor, Is.EqualTo(Spec.DefaultAttackMoveFactor));
            Assert.That(spec.Gravity, Is.EqualTo(Spec.DefaultGravity));
            Assert.That(spec.PlayerMaxHealth, Is.EqualTo(Spec.DefaultPlayerMaxHealth));
            Assert.That(spec.Mover.SlopeLimitDegrees, Is.EqualTo(CapsuleMoverSpec.DefaultSlopeLimitDegrees));
            Assert.That(spec.Mover.StepOffset, Is.EqualTo(CapsuleMoverSpec.DefaultStepOffset));
            Assert.That(spec.Mover.SkinWidth, Is.EqualTo(CapsuleMoverSpec.DefaultSkinWidth));
            Assert.That(spec.DodgeSeconds, Is.EqualTo(Spec.DefaultDodgeSeconds));
            Assert.That(spec.DodgeCharges, Is.EqualTo(Spec.DefaultDodgeCharges));
            Assert.That(spec.DodgeRechargeSeconds, Is.EqualTo(Spec.DefaultDodgeRechargeSeconds));
            Assert.That(spec.DodgeCooldownSeconds, Is.EqualTo(Spec.DefaultDodgeCooldownSeconds));
            Assert.That(spec.DodgeInvulnerable, Is.EqualTo(Spec.DefaultDodgeInvulnerable));
            Assert.That(spec.TimeLimitSeconds, Is.EqualTo(Spec.DefaultTimeLimitSeconds));
            Assert.That(spec.ScorePerRoom, Is.EqualTo(Spec.DefaultScorePerRoom));
            Assert.That(spec.StepsPerSecond, Is.EqualTo(Spec.DefaultStepsPerSecond));
            Assert.That(spec.MaxStepsPerFrame, Is.EqualTo(Spec.DefaultMaxStepsPerFrame));
        }

        [Test]
        public void AnAttackWrittenInPartKeepsThePlayersDefaultForTheRest()
        {
            var spec = SpecJson.Parse("{ \"attack\": { \"windupSeconds\": 0 } }", _source);

            Assert.That(spec.Attack.WindupSeconds, Is.Zero);
            Assert.That(spec.Attack.Range, Is.EqualTo(Spec.DefaultAttackRange));
            Assert.That(spec.Attack.ArcDegrees, Is.EqualTo(Spec.DefaultAttackArcDegrees));
            Assert.That(spec.Attack.Damage, Is.EqualTo(Spec.DefaultAttackDamage));
            Assert.That(spec.Attack.CooldownSeconds, Is.EqualTo(Spec.DefaultAttackCooldownSeconds));

            Assert.That(SpecJson.Parse("{ \"attack\": {} }", _source).Attack.Damage, Is.EqualTo(Spec.DefaultAttackDamage));
        }

        [TestCase("{ \"attackMoveFactor\": 0 }")]
        [TestCase("{ \"attackMoveFactor\": 1 }")]
        [TestCase("{ \"playerRadius\": 0.5, \"playerHeight\": 1 }")]
        [TestCase("{ \"moveSpeed\": 0 }")]
        [TestCase("{ \"playerMaxHealth\": 1 }")]
        [TestCase("{ \"slopeLimitDegrees\": 0 }")]
        [TestCase("{ \"slopeLimitDegrees\": 90 }")]
        [TestCase("{ \"stepOffset\": 0 }")]
        [TestCase("{ \"dodgeCharges\": 1 }")]
        [TestCase("{ \"dodgeCooldownSeconds\": 0 }")]
        [TestCase("{ \"attack\": { \"arcDegrees\": 360, \"windupSeconds\": 0, \"damage\": 1 } }")]
        [TestCase("{ \"cameraOffset\": [0, 0.01, 0] }")]
        [TestCase("{ \"scorePerRoom\": 1 }")]
        [TestCase("{ \"stepsPerSecond\": 1, \"maxStepsPerFrame\": 1 }")]
        [TestCase("{ \"hurtPoseSeconds\": 0 }")]
        public void TheEdgesAreAccepted(string json)
        {
            Assert.DoesNotThrow(() => SpecJson.Parse(json, _source));
        }

        [TestCase("{ \"attackMoveFactor\": 1.01 }", "attackMoveFactor")]
        [TestCase("{ \"attackMoveFactor\": -0.01 }", "attackMoveFactor")]
        [TestCase("{ \"playerRadius\": 0.5, \"playerHeight\": 0.99 }", "playerHeight")]
        [TestCase("{ \"playerRadius\": 0 }", "playerRadius")]
        [TestCase("{ \"gravity\": 0 }", "gravity")]
        [TestCase("{ \"playerMaxHealth\": 0 }", "playerMaxHealth")]
        [TestCase("{ \"slopeLimitDegrees\": 90.5 }", "slopeLimitDegrees")]
        [TestCase("{ \"stepOffset\": -0.1 }", "stepOffset")]
        [TestCase("{ \"skinWidth\": 0 }", "skinWidth")]
        [TestCase("{ \"dodgeDistance\": 0 }", "dodgeDistance")]
        [TestCase("{ \"dodgeSeconds\": 0 }", "dodgeSeconds")]
        [TestCase("{ \"dodgeCharges\": 0 }", "dodgeCharges")]
        [TestCase("{ \"dodgeCooldownSeconds\": -0.01 }", "dodgeCooldownSeconds")]
        [TestCase("{ \"attack\": { \"arcDegrees\": 0 } }", "attack.arcDegrees")]
        [TestCase("{ \"attack\": { \"arcDegrees\": 360.5 } }", "attack.arcDegrees")]
        [TestCase("{ \"attack\": { \"damage\": 0 } }", "attack.damage")]
        [TestCase("{ \"attack\": { \"range\": 0 } }", "attack.range")]
        [TestCase("{ \"attack\": { \"windupSeconds\": -0.1 } }", "attack.windupSeconds")]
        [TestCase("{ \"timeLimitSeconds\": 0 }", "timeLimitSeconds")]
        [TestCase("{ \"cameraOffset\": [0, 0, -7] }", "cameraOffset")]
        [TestCase("{ \"stepsPerSecond\": 0 }", "stepsPerSecond")]
        [TestCase("{ \"maxStepsPerFrame\": 0 }", "maxStepsPerFrame")]
        [TestCase("{ \"hurtPoseSeconds\": -0.01 }", "hurtPoseSeconds")]
        public void ValuesJustPastTheEdgesNameTheirItem(string json, string item)
        {
            var e = Assert.Throws<TuningJsonException>(() => SpecJson.Parse(json, _source));

            Assert.That(e.Item, Is.EqualTo(item));
            Assert.That(e.SourceName, Is.EqualTo(_source));
        }

        [TestCase("{ \"moveSpeed\": \"6\" }", "moveSpeed")]
        [TestCase("{ \"moveSpeed\": null }", "moveSpeed")]
        [TestCase("{ \"playerMaxHealth\": 99.5 }", "playerMaxHealth")]
        [TestCase("{ \"dodgeCharges\": 1e1 }", "dodgeCharges")]
        [TestCase("{ \"dodgeInvulnerable\": 1 }", "dodgeInvulnerable")]
        [TestCase("{ \"cameraOffset\": [0, 10] }", "cameraOffset")]
        [TestCase("{ \"cameraOffset\": [0, \"up\", -7] }", "cameraOffset[1]")]
        [TestCase("{ \"cameraOffset\": 10 }", "cameraOffset")]
        [TestCase("{ \"attack\": 34 }", "attack")]
        [TestCase("{ \"attack\": { \"speed\": 1 } }", "attack.speed")]
        [TestCase("{ \"attack\": { \"statusEffect\": 3 } }", "attack.statusEffect")]
        [TestCase("{ \"flipbookStates\": {} }", "flipbookStates.states")]
        [TestCase("{ \"flipbookStates\": { \"states\": [{ \"stateKey\": \"walk\" }] } }", "flipbookStates.states[0].clipId")]
        [TestCase("{ \"speed\": 1 }", "speed")]
        [TestCase("{ \"moveSpeed\": 6 ", null)]
        [TestCase("[ 6 ]", null)]
        public void JsonThatDoesNotFitNamesTheItem(string json, string item)
        {
            var e = Assert.Throws<TuningJsonException>(() => SpecJson.Parse(json, _source));

            Assert.That(e.Item, Is.EqualTo(item));
            Assert.That(e.SourceName, Is.EqualTo(_source));
        }
    }
}
