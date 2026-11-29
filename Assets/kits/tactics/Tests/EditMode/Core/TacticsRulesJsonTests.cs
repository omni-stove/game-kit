using System;
using System.Numerics;
using GameKit.Core;
using NUnit.Framework;

namespace Tactics.Core.Tests
{
    public sealed class TacticsRulesJsonTests
    {
        private const string _source = "rules.json";

        [Test]
        public void EveryItemTheFileWritesReplacesItsDefault()
        {
            var rules = TacticsRulesJson.Parse(
                "{ \"minDamage\": 2, \"counterAttack\": false, \"counterMultiplier\": 1.5, \"turnLimit\": 9, \"autoEndTurn\": false, \"enemyStepSeconds\": 1.25,"
                + " \"unitMoveSpeed\": 3, \"cursorRepeatDelaySeconds\": 0.5, \"cursorRepeatIntervalSeconds\": 0.25, \"cellSize\": 2, \"cellThickness\": 0.5,"
                + " \"unitRadius\": 0.75, \"unitHeight\": 1.75, \"cameraOffset\": [2, 14, -10] }",
                _source);

            Assert.That(rules.MinDamage, Is.EqualTo(2));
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
        }

        [Test]
        public void TheSmallestAllowedValuesAreAccepted()
        {
            var rules = TacticsRulesJson.Parse(
                "{ \"minDamage\": 0, \"counterMultiplier\": 0, \"turnLimit\": 0, \"enemyStepSeconds\": 0, \"cursorRepeatDelaySeconds\": 0, \"cameraOffset\": [0, 0.01, 0] }",
                _source);

            Assert.That(rules.MinDamage, Is.EqualTo(0));
            Assert.That(rules.CounterMultiplier, Is.EqualTo(0f));
            Assert.That(rules.HasTurnLimit, Is.False, "0 means no limit");
            Assert.That(rules.EnemyStepSeconds, Is.EqualTo(0f));
            Assert.That(rules.CursorRepeatDelaySeconds, Is.EqualTo(0f));
            Assert.That(rules.CameraOffset.Y, Is.EqualTo(0.01f));
        }

        [Test]
        public void ATurnLimitOfOneIsALimit()
        {
            var rules = TacticsRulesJson.Parse("{ \"turnLimit\": 1 }", _source);

            Assert.That(rules.TurnLimit, Is.EqualTo(1));
            Assert.That(rules.HasTurnLimit, Is.True);
        }

        [Test]
        public void AUnitExactlyAsWideAsTheCellAndExactlyAsTallAsItIsWideIsAccepted()
        {
            var rules = TacticsRulesJson.Parse("{ \"cellSize\": 1, \"unitRadius\": 0.5, \"unitHeight\": 1 }", _source);

            Assert.That(rules.UnitRadius, Is.EqualTo(0.5f));
            Assert.That(rules.UnitHeight, Is.EqualTo(1f));
        }

        [TestCase("{ \"minDamage\": \"1\" }", "minDamage")]
        [TestCase("{ \"minDamage\": 1.5 }", "minDamage")]
        [TestCase("{ \"autoEndTurn\": \"true\" }", "autoEndTurn")]
        [TestCase("{ \"enemyStepSeconds\": -0.1 }", "enemyStepSeconds")]
        [TestCase("{ \"unitMoveSpeed\": -1 }", "unitMoveSpeed")]
        [TestCase("{ \"cursorRepeatDelaySeconds\": -1 }", "cursorRepeatDelaySeconds")]
        [TestCase("{ \"cellSize\": 0 }", "cellSize")]
        [TestCase("{ \"cellSize\": 1, \"unitRadius\": 0.51, \"unitHeight\": 2 }", "unitRadius")]
        [TestCase("{ \"unitRadius\": 0, \"unitHeight\": 1 }", "unitRadius")]
        [TestCase("{ \"unitRadius\": 0.3, \"unitHeight\": 0.59 }", "unitHeight")]
        [TestCase("{ \"cameraOffset\": [0, 0, -8] }", "cameraOffset")]
        public void AValueJustPastItsLimitIsRefusedAtItsItem(string json, string item)
        {
            var e = Assert.Throws<TuningJsonException>(() => TacticsRulesJson.Parse(json, _source));

            Assert.That(e.Item, Is.EqualTo(item));
            Assert.That(e.SourceName, Is.EqualTo(_source));
        }

        [TestCase("{")]
        [TestCase("{ \"minDamage\": }")]
        [TestCase("[]")]
        [TestCase("")]
        public void TextThatIsNotAJsonObjectIsRefused(string json)
        {
            var e = Assert.Throws<TuningJsonException>(() => TacticsRulesJson.Parse(json, _source));

            Assert.That(e.SourceName, Is.EqualTo(_source));
        }

        [Test]
        public void NoTextIsTheCallersMistake()
        {
            Assert.Throws<ArgumentNullException>(() => TacticsRulesJson.Parse(null, _source));
        }
    }
}
