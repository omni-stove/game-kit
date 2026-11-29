using System;
using System.Collections.Generic;
using NUnit.Framework;
using Tactics.Core;
using Tactics.Runtime;
using UnityEngine;

namespace Tactics.Tests
{
    public sealed class TacticsControlsTests
    {
        private static readonly Vector2 Right = new Vector2(1f, 0f);
        private static readonly Vector2 Up = new Vector2(0f, 1f);

        [Test]
        public void TheKitInputActionsHaveEveryAction()
        {
            using (var controls = TacticsControls.Load(ShippedInput(), ShippedRules()))
            {
                foreach (var name in TacticsControls.ActionNames)
                {
                    Assert.That(controls.Actions.FindAction(TacticsControls.MapName + "/" + name, false), Is.Not.Null, name);
                }

                Assert.That(controls.Actions.FindControlScheme("Keyboard"), Is.Not.Null, "Keyboard");
                Assert.That(controls.Actions.FindControlScheme("Gamepad"), Is.Not.Null, "Gamepad");
                Assert.That(controls.Read(0.1f), Is.Null, "nothing is pressed while the map is off");
                Assert.That(controls.ReadRestart(), Is.False);
            }
        }

        [Test]
        public void TheKitInputActionsBindTheDocumentedKeys()
        {
            using (var controls = TacticsControls.Load(ShippedInput(), ShippedRules()))
            {
                AssertBound(controls, TacticsControls.CursorAction, "<Keyboard>/w", "<Keyboard>/a", "<Keyboard>/s", "<Keyboard>/d", "<Keyboard>/upArrow", "<Keyboard>/leftArrow", "<Keyboard>/downArrow", "<Keyboard>/rightArrow", "<Gamepad>/dpad", "<Gamepad>/leftStick");
                AssertBound(controls, TacticsControls.ConfirmAction, "<Keyboard>/enter", "<Keyboard>/space", "<Gamepad>/buttonSouth");
                AssertBound(controls, TacticsControls.CancelAction, "<Keyboard>/escape", "<Gamepad>/buttonEast");
                AssertBound(controls, TacticsControls.EndTurnAction, "<Keyboard>/e", "<Gamepad>/buttonNorth");
                AssertBound(controls, TacticsControls.RestartAction, "<Keyboard>/enter", "<Gamepad>/start");
            }
        }

        [Test]
        public void RefusesInputActionsItCannotUse()
        {
            var rules = TacticsRulesSpec.Default;

            Assert.Throws<FormatException>(() => TacticsControls.Load("{ not json", rules));
            Assert.Throws<ArgumentException>(() => TacticsControls.Load("{ \"name\": \"Empty\", \"maps\": [] }", rules));
            Assert.Throws<ArgumentNullException>(() => TacticsControls.Load(null, rules));
            Assert.Throws<ArgumentNullException>(() => TacticsControls.Load(ShippedInput(), null));
        }

        [Test]
        public void RefusesAMapThatLacksAnAction()
        {
            var json = ShippedInput()
                .Replace("\"name\": \"EndTurn\"", "\"name\": \"Skip\"")
                .Replace("\"action\": \"EndTurn\"", "\"action\": \"Skip\"");

            var error = Assert.Throws<ArgumentException>(() => TacticsControls.Load(json, TacticsRulesSpec.Default));

            Assert.That(error.Message, Does.Contain("EndTurn"));
        }

        [Test]
        public void TheShippedRulesSetTheRepeatTiming()
        {
            var rules = ShippedRules();

            using (var controls = TacticsControls.Load(ShippedInput(), rules))
            {
                Assert.That(controls.Repeat.DelaySeconds, Is.EqualTo(rules.CursorRepeatDelaySeconds));
                Assert.That(controls.Repeat.IntervalSeconds, Is.EqualTo(rules.CursorRepeatIntervalSeconds));
            }
        }

        // rules.json のリピートの遅れと間隔を書き換えると、ここで測る繰り返しの時刻も一緒に動く。
        [Test]
        public void TheFirstRepeatComesAfterTheShippedDelayAndThenEveryInterval()
        {
            const float frame = 0.001f;
            var rules = ShippedRules();
            var repeat = new TacticsCursorRepeat(rules);

            Assert.That(repeat.Step(Right, frame).HasValue, Is.True, "the first tilt moves at once");

            var elapsed = 0.0;
            var moves = new List<double>();
            while (moves.Count < 3 && elapsed < 10.0)
            {
                elapsed += frame;
                if (repeat.Step(Right, frame).HasValue)
                {
                    moves.Add(elapsed);
                }
            }

            Assert.That(moves, Has.Count.EqualTo(3));
            Assert.That(moves[0], Is.EqualTo(rules.CursorRepeatDelaySeconds).Within(frame * 1.5));
            Assert.That(moves[1] - moves[0], Is.EqualTo(rules.CursorRepeatIntervalSeconds).Within(frame * 1.5));
            Assert.That(moves[2] - moves[1], Is.EqualTo(rules.CursorRepeatIntervalSeconds).Within(frame * 1.5));
        }

        [Test]
        public void RepeatsAfterTheDelayThenEveryInterval()
        {
            var repeat = new TacticsCursorRepeat(Rules(0.5f, 0.25f));

            Assert.That(repeat.Step(Right, 0f), Is.EqualTo(TacticsCommand.Move(1, 0)));
            Assert.That(repeat.Step(Right, 0.25f), Is.Null, "0.25 s held");
            Assert.That(repeat.Step(Right, 0.125f), Is.Null, "0.375 s held");
            Assert.That(repeat.Step(Right, 0.125f), Is.EqualTo(TacticsCommand.Move(1, 0)), "0.5 s held: the delay has passed");
            Assert.That(repeat.Step(Right, 0.125f), Is.Null, "0.625 s held");
            Assert.That(repeat.Step(Right, 0.125f), Is.EqualTo(TacticsCommand.Move(1, 0)), "0.75 s held: one interval later");
            Assert.That(repeat.Step(Right, 0.25f), Is.EqualTo(TacticsCommand.Move(1, 0)), "1 s held: another interval later");
        }

        [Test]
        public void ALongerDelayPushesTheFirstRepeatBack()
        {
            var shortDelay = new TacticsCursorRepeat(Rules(0.25f, 0.125f));
            var longDelay = new TacticsCursorRepeat(Rules(0.5f, 0.125f));
            shortDelay.Step(Right, 0f);
            longDelay.Step(Right, 0f);

            Assert.That(shortDelay.Step(Right, 0.25f).HasValue, Is.True);
            Assert.That(longDelay.Step(Right, 0.25f).HasValue, Is.False);
            Assert.That(longDelay.Step(Right, 0.25f).HasValue, Is.True);
        }

        [Test]
        public void ALongFrameMovesOnlyOneCellAndDropsTheBacklog()
        {
            var repeat = new TacticsCursorRepeat(Rules(0.5f, 0.25f));
            repeat.Step(Right, 0f);

            Assert.That(repeat.Step(Right, 2f).HasValue, Is.True, "a 2 s frame moves one cell, not five");
            Assert.That(repeat.Step(Right, 0.125f).HasValue, Is.False, "the skipped repeats are not paid back");
            Assert.That(repeat.Step(Right, 0.125f).HasValue, Is.True, "one interval after the long frame");
        }

        [Test]
        public void ReleasingOrTurningStartsAgain()
        {
            var repeat = new TacticsCursorRepeat(Rules(0.5f, 0.25f));
            repeat.Step(Right, 0f);
            repeat.Step(Right, 0.25f);

            Assert.That(repeat.Step(Up, 0f), Is.EqualTo(TacticsCommand.Move(0, -1)), "a new direction moves at once");
            Assert.That(repeat.Step(Up, 0.25f), Is.Null, "and waits the whole delay again");

            Assert.That(repeat.Step(Vector2.zero, 0.25f), Is.Null);
            Assert.That(repeat.IsHeld, Is.False);
            Assert.That(repeat.Step(Up, 0f), Is.EqualTo(TacticsCommand.Move(0, -1)), "tilting again after letting go moves at once");
        }

        [TestCase(1f, 0f, 1, 0)]
        [TestCase(-1f, 0f, -1, 0)]
        [TestCase(0f, 1f, 0, -1)]
        [TestCase(0f, -1f, 0, 1)]
        [TestCase(0.9f, 0.3f, 1, 0)]
        [TestCase(-0.2f, 0.8f, 0, -1)]
        [TestCase(0.3f, -0.95f, 0, 1)]
        [TestCase(-0.7071f, 0.7071f, -1, 0)]
        public void ADiagonalSnapsToTheStrongerAxis(float x, float y, int dx, int dy)
        {
            var repeat = new TacticsCursorRepeat(TacticsRulesSpec.Default);

            Assert.That(repeat.Step(new Vector2(x, y), 0f), Is.EqualTo(TacticsCommand.Move(dx, dy)));
        }

        [Test]
        public void NoTiltMovesNothing()
        {
            var repeat = new TacticsCursorRepeat(TacticsRulesSpec.Default);

            Assert.That(repeat.Step(Vector2.zero, 1f), Is.Null);
            Assert.That(repeat.Step(new Vector2(float.NaN, 0f), 1f), Is.Null);
        }

        [Test]
        public void RefusesABadFrameTime()
        {
            var repeat = new TacticsCursorRepeat(TacticsRulesSpec.Default);

            Assert.Throws<ArgumentOutOfRangeException>(() => repeat.Step(Right, -0.1f));
            Assert.Throws<ArgumentOutOfRangeException>(() => repeat.Step(Right, float.NaN));
            Assert.Throws<ArgumentOutOfRangeException>(() => repeat.Step(Right, float.PositiveInfinity));
            Assert.Throws<ArgumentNullException>(() => new TacticsCursorRepeat(null));
        }

        private static void AssertBound(TacticsControls controls, string action, params string[] paths)
        {
            var bindings = controls.Actions.FindAction(TacticsControls.MapName + "/" + action, true).bindings;
            foreach (var path in paths)
            {
                var found = false;
                foreach (var binding in bindings)
                {
                    if (binding.path == path)
                    {
                        found = true;
                        break;
                    }
                }

                Assert.That(found, Is.True, action + " ← " + path);
            }
        }

        private static TacticsRulesSpec Rules(float delay, float interval)
        {
            return new TacticsRulesSpec(cursorRepeatDelaySeconds: delay, cursorRepeatIntervalSeconds: interval);
        }

        private static string ShippedInput()
        {
            var json = Resources.Load<TextAsset>(TacticsResources.InputActionsPath);
            Assert.That(json, Is.Not.Null, "Resources/" + TacticsResources.InputActionsPath + ".json");
            return json.text;
        }

        private static TacticsRulesSpec ShippedRules()
        {
            var json = Resources.Load<TextAsset>(TacticsResources.RulesPath);
            Assert.That(json, Is.Not.Null, "Resources/" + TacticsResources.RulesPath + ".json");
            return TacticsRulesJson.Parse(json.text, "rules.json");
        }
    }
}
