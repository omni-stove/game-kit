using System.Numerics;
using GameKit.Core;
using GameKit.World;
using NUnit.Framework;

namespace TopDown.Core.Tests
{
    // Unity の EditMode テストと dotnet/TopDown.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class TopDownSpecJsonTests
    {
        private const string _source = "tuning.json";

        [Test]
        public void EveryItemWrittenIsRead()
        {
            var spec = TopDownSpecJson.Parse(
                "{ \"playerRadius\": 0.5, \"playerHeight\": 2, \"moveSpeed\": 7.5, \"attackMoveFactor\": 0.6, \"gravity\": 9.5, \"playerMaxHealth\": 150, "
                + "\"slopeLimitDegrees\": 30, \"stepOffset\": 0.2, \"skinWidth\": 0.03, "
                + "\"dodgeDistance\": 6, \"dodgeSeconds\": 0.5, \"dodgeCharges\": 3, \"dodgeRechargeSeconds\": 2, \"dodgeCooldownSeconds\": 0.1, \"dodgeInvulnerable\": false, "
                + "\"attack\": { \"range\": 2.5, \"arcDegrees\": 180, \"damage\": 20, \"windupSeconds\": 0.3, \"cooldownSeconds\": 0.9 }, "
                + "\"timeLimitSeconds\": 120, \"cameraOffset\": [1, 10, -4], \"scorePerRoom\": 2 }",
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
        }

        [Test]
        public void ItemsLeftOutKeepTheirDefaults()
        {
            var spec = TopDownSpecJson.Parse("{}", _source);

            Assert.That(spec.PlayerRadius, Is.EqualTo(TopDownSpec.DefaultPlayerRadius));
            Assert.That(spec.PlayerHeight, Is.EqualTo(TopDownSpec.DefaultPlayerHeight));
            Assert.That(spec.AttackMoveFactor, Is.EqualTo(TopDownSpec.DefaultAttackMoveFactor));
            Assert.That(spec.Gravity, Is.EqualTo(TopDownSpec.DefaultGravity));
            Assert.That(spec.PlayerMaxHealth, Is.EqualTo(TopDownSpec.DefaultPlayerMaxHealth));
            Assert.That(spec.Mover.SlopeLimitDegrees, Is.EqualTo(CapsuleMoverSpec.DefaultSlopeLimitDegrees));
            Assert.That(spec.Mover.StepOffset, Is.EqualTo(CapsuleMoverSpec.DefaultStepOffset));
            Assert.That(spec.Mover.SkinWidth, Is.EqualTo(CapsuleMoverSpec.DefaultSkinWidth));
            Assert.That(spec.DodgeSeconds, Is.EqualTo(TopDownSpec.DefaultDodgeSeconds));
            Assert.That(spec.DodgeCharges, Is.EqualTo(TopDownSpec.DefaultDodgeCharges));
            Assert.That(spec.DodgeRechargeSeconds, Is.EqualTo(TopDownSpec.DefaultDodgeRechargeSeconds));
            Assert.That(spec.DodgeCooldownSeconds, Is.EqualTo(TopDownSpec.DefaultDodgeCooldownSeconds));
            Assert.That(spec.DodgeInvulnerable, Is.EqualTo(TopDownSpec.DefaultDodgeInvulnerable));
            Assert.That(spec.TimeLimitSeconds, Is.EqualTo(TopDownSpec.DefaultTimeLimitSeconds));
            Assert.That(spec.ScorePerRoom, Is.EqualTo(TopDownSpec.DefaultScorePerRoom));
        }

        [Test]
        public void AnAttackWrittenInPartKeepsThePlayersDefaultForTheRest()
        {
            var spec = TopDownSpecJson.Parse("{ \"attack\": { \"windupSeconds\": 0 } }", _source);

            Assert.That(spec.Attack.WindupSeconds, Is.Zero);
            Assert.That(spec.Attack.Range, Is.EqualTo(TopDownSpec.DefaultAttackRange));
            Assert.That(spec.Attack.ArcDegrees, Is.EqualTo(TopDownSpec.DefaultAttackArcDegrees));
            Assert.That(spec.Attack.Damage, Is.EqualTo(TopDownSpec.DefaultAttackDamage));
            Assert.That(spec.Attack.CooldownSeconds, Is.EqualTo(TopDownSpec.DefaultAttackCooldownSeconds));

            Assert.That(TopDownSpecJson.Parse("{ \"attack\": {} }", _source).Attack.Damage, Is.EqualTo(TopDownSpec.DefaultAttackDamage));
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
        public void TheEdgesAreAccepted(string json)
        {
            Assert.DoesNotThrow(() => TopDownSpecJson.Parse(json, _source));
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
        public void ValuesJustPastTheEdgesNameTheirItem(string json, string item)
        {
            var e = Assert.Throws<TuningJsonException>(() => TopDownSpecJson.Parse(json, _source));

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
        [TestCase("{ \"speed\": 1 }", "speed")]
        [TestCase("{ \"moveSpeed\": 6 ", null)]
        [TestCase("[ 6 ]", null)]
        public void JsonThatDoesNotFitNamesTheItem(string json, string item)
        {
            var e = Assert.Throws<TuningJsonException>(() => TopDownSpecJson.Parse(json, _source));

            Assert.That(e.Item, Is.EqualTo(item));
            Assert.That(e.SourceName, Is.EqualTo(_source));
        }
    }
}
