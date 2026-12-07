using System;
using System.Numerics;
using GameKit.Core;
using NUnit.Framework;

namespace Tactics.Core.Tests
{
    public sealed class RulesJsonTests
    {
        private const string _source = "rules.json";

        [Test]
        public void TheHealthBarSizeIsReadAndKeepsTheTacticsDefaultForTheRest()
        {
            var rules = RulesJson.Parse("{ \"healthBar\": { \"width\": 0.6 } }", _source);

            Assert.That(rules.HealthBar.Width, Is.EqualTo(0.6f));
            Assert.That(rules.HealthBar.Height, Is.EqualTo(0.08f));
            Assert.That(rules.HealthBar.Depth, Is.EqualTo(0.1f));
            Assert.That(rules.HealthBar.Gap, Is.EqualTo(0.2f));
            Assert.That(RulesJson.Parse("{}", _source).HealthBar, Is.SameAs(RulesSpec.DefaultHealthBar));
            Assert.That(RulesSpec.Default.HealthBar, Is.SameAs(RulesSpec.DefaultHealthBar));
            Assert.That(Assert.Throws<TuningJsonException>(() => RulesJson.Parse("{ \"healthBar\": { \"height\": 0 } }", _source)).Item, Is.EqualTo("healthBar.height"));
        }

        [Test]
        public void EveryItemTheFileWritesReplacesItsDefault()
        {
            var rules = RulesJson.Parse(
                "{ \"minDamage\": 2, \"counterAttack\": false, \"counterMultiplier\": 1.5, \"turnLimit\": 9, \"autoEndTurn\": false, \"enemyStepSeconds\": 1.25,"
                + " \"unitMoveSpeed\": 3, \"cursorRepeatDelaySeconds\": 0.5, \"cursorRepeatIntervalSeconds\": 0.25, \"cellSize\": 2, \"cellThickness\": 0.5,"
                + " \"unitRadius\": 0.75, \"unitHeight\": 1.75, \"cameraOffset\": [2, 14, -10],"
                + " \"attackRatio\": 1.5, \"defenseRatio\": 0.5, \"damageRounding\": \"Ceiling\","
                + " \"moveHighlightLift\": 0.1, \"attackHighlightLift\": 0.2, \"cursorLift\": 0.3 }",
                _source);

            Assert.That(rules.MinDamage, Is.EqualTo(2));
            Assert.That(rules.AttackRatio, Is.EqualTo(1.5f));
            Assert.That(rules.DefenseRatio, Is.EqualTo(0.5f));
            Assert.That(rules.DamageRounding, Is.EqualTo(DamageRounding.Ceiling));
            Assert.That(rules.DamageFormula.MinDamage, Is.EqualTo(2), "minDamage is the floor of the damage formula");
            Assert.That(rules.CounterAttack, Is.False);
            Assert.That(rules.CounterMultiplier, Is.EqualTo(1.5f));
            Assert.That(rules.TurnLimit, Is.EqualTo(9));
            Assert.That(rules.AutoEndTurn, Is.False);
            Assert.That(rules.EnemyStepSeconds, Is.EqualTo(1.25f));
            Assert.That(rules.UnitMoveSpeed, Is.EqualTo(3f));
            Assert.That(rules.CursorRepeatDelaySeconds, Is.EqualTo(0.5f));
            Assert.That(rules.CursorRepeatIntervalSeconds, Is.EqualTo(0.25f));
            Assert.That(rules.CellSize, Is.EqualTo(2f));
            Assert.That(rules.CellThickness, Is.EqualTo(0.5f));
            Assert.That(rules.UnitRadius, Is.EqualTo(0.75f));
            Assert.That(rules.UnitHeight, Is.EqualTo(1.75f));
            Assert.That(rules.CameraOffset, Is.EqualTo(new Vector3(2f, 14f, -10f)));
            Assert.That(rules.MoveHighlightLift, Is.EqualTo(0.1f));
            Assert.That(rules.AttackHighlightLift, Is.EqualTo(0.2f));
            Assert.That(rules.CursorLift, Is.EqualTo(0.3f));
        }

        [Test]
        public void TheSmallestAllowedValuesAreAccepted()
        {
            var rules = RulesJson.Parse(
                "{ \"minDamage\": 0, \"counterMultiplier\": 0, \"turnLimit\": 0, \"enemyStepSeconds\": 0, \"cursorRepeatDelaySeconds\": 0, \"cameraOffset\": [0, 0.01, 0],"
                + " \"attackRatio\": 0, \"defenseRatio\": 0, \"moveHighlightLift\": 0, \"attackHighlightLift\": 0, \"cursorLift\": 0 }",
                _source);

            Assert.That(rules.MinDamage, Is.EqualTo(0));
            Assert.That(rules.AttackRatio, Is.EqualTo(0f));
            Assert.That(rules.DefenseRatio, Is.EqualTo(0f));
            Assert.That(rules.CounterMultiplier, Is.EqualTo(0f));
            Assert.That(rules.HasTurnLimit, Is.False, "0 means no limit");
            Assert.That(rules.EnemyStepSeconds, Is.EqualTo(0f));
            Assert.That(rules.CursorRepeatDelaySeconds, Is.EqualTo(0f));
            Assert.That(rules.CameraOffset.Y, Is.EqualTo(0.01f));
            Assert.That(rules.MoveHighlightLift, Is.EqualTo(0f));
            Assert.That(rules.AttackHighlightLift, Is.EqualTo(0f));
            Assert.That(rules.CursorLift, Is.EqualTo(0f));
        }

        [Test]
        public void ATurnLimitOfOneIsALimit()
        {
            var rules = RulesJson.Parse("{ \"turnLimit\": 1 }", _source);

            Assert.That(rules.TurnLimit, Is.EqualTo(1));
            Assert.That(rules.HasTurnLimit, Is.True);
        }

        [Test]
        public void AUnitExactlyAsWideAsTheCellAndExactlyAsTallAsItIsWideIsAccepted()
        {
            var rules = RulesJson.Parse("{ \"cellSize\": 1, \"unitRadius\": 0.5, \"unitHeight\": 1 }", _source);

            Assert.That(rules.UnitRadius, Is.EqualTo(0.5f));
            Assert.That(rules.UnitHeight, Is.EqualTo(1f));
        }

        [TestCase("{ \"minDamage\": \"1\" }", "minDamage")]
        [TestCase("{ \"minDamage\": 1.5 }", "minDamage")]
        [TestCase("{ \"attackRatio\": -0.1 }", "attackRatio")]
        [TestCase("{ \"defenseRatio\": -0.1 }", "defenseRatio")]
        [TestCase("{ \"damageRounding\": \"Up\" }", "damageRounding")]
        [TestCase("{ \"autoEndTurn\": \"true\" }", "autoEndTurn")]
        [TestCase("{ \"enemyStepSeconds\": -0.1 }", "enemyStepSeconds")]
        [TestCase("{ \"unitMoveSpeed\": -1 }", "unitMoveSpeed")]
        [TestCase("{ \"cursorRepeatDelaySeconds\": -1 }", "cursorRepeatDelaySeconds")]
        [TestCase("{ \"cellSize\": 0 }", "cellSize")]
        [TestCase("{ \"cellSize\": 1, \"unitRadius\": 0.51, \"unitHeight\": 2 }", "unitRadius")]
        [TestCase("{ \"unitRadius\": 0, \"unitHeight\": 1 }", "unitRadius")]
        [TestCase("{ \"unitRadius\": 0.3, \"unitHeight\": 0.59 }", "unitHeight")]
        [TestCase("{ \"cameraOffset\": [0, 0, -8] }", "cameraOffset")]
        [TestCase("{ \"moveHighlightLift\": -0.01 }", "moveHighlightLift")]
        [TestCase("{ \"attackHighlightLift\": -0.01 }", "attackHighlightLift")]
        [TestCase("{ \"cursorLift\": -0.01 }", "cursorLift")]
        public void AValueJustPastItsLimitIsRefusedAtItsItem(string json, string item)
        {
            var e = Assert.Throws<TuningJsonException>(() => RulesJson.Parse(json, _source));

            Assert.That(e.Item, Is.EqualTo(item));
            Assert.That(e.SourceName, Is.EqualTo(_source));
        }

        [TestCase("{")]
        [TestCase("{ \"minDamage\": }")]
        [TestCase("[]")]
        [TestCase("")]
        public void TextThatIsNotAJsonObjectIsRefused(string json)
        {
            var e = Assert.Throws<TuningJsonException>(() => RulesJson.Parse(json, _source));

            Assert.That(e.SourceName, Is.EqualTo(_source));
        }

        [Test]
        public void NoTextIsTheCallersMistake()
        {
            Assert.Throws<ArgumentNullException>(() => RulesJson.Parse(null, _source));
        }
    }
}
