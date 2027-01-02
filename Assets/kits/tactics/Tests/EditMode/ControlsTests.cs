using System;
using System.Collections.Generic;
using NUnit.Framework;
using Tactics.Core;
using Tactics.Runtime;
using UnityEngine;

namespace Tactics.Tests
{
    public sealed class ControlsTests
    {
        private static readonly Vector2 Right = new Vector2(1f, 0f);
        private static readonly Vector2 Up = new Vector2(0f, 1f);
        private static readonly Vector2 Left = new Vector2(-1f, 0f);

        [Test]
        public void TheKitInputActionsHaveEveryAction()
        {
            using (var controls = Controls.Load(ShippedInput(), ShippedRules()))
            {
                foreach (var name in Controls.ActionNames)
                {
                    Assert.That(controls.Actions.FindAction(Controls.MapName + "/" + name, false), Is.Not.Null, name);
                }

                Assert.That(controls.Actions.FindControlScheme("Keyboard"), Is.Not.Null, "Keyboard");
                Assert.That(controls.Actions.FindControlScheme("Gamepad"), Is.Not.Null, "Gamepad");
                Assert.That(controls.Read(0.1f), Is.Null, "nothing is pressed while the map is off");
                Assert.That(controls.ReadRestart(), Is.False);
                Assert.That(controls.ReadPause(), Is.False);
            }
        }

        [Test]
        public void PauseIsTheActionTheKitHostLooksFor()
        {
            Assert.That(Controls.PauseAction, Is.EqualTo(GameKit.Runtime.KitHostOptions.DefaultPauseActionName));
            Assert.That(Controls.ActionNames, Does.Contain(Controls.PauseAction));

            using (var controls = Controls.Load(ShippedInput(), ShippedRules()))
            {
                Assert.That(controls.Pause, Is.SameAs(controls.Actions.FindAction(Controls.MapName + "/" + Controls.PauseAction, true)));
            }
        }

        [Test]
        public void TheKitInputActionsBindTheDocumentedKeys()
        {
            using (var controls = Controls.Load(ShippedInput(), ShippedRules()))
            {
                AssertBound(controls, Controls.CursorAction, "<Keyboard>/w", "<Keyboard>/a", "<Keyboard>/s", "<Keyboard>/d", "<Keyboard>/upArrow", "<Keyboard>/leftArrow", "<Keyboard>/downArrow", "<Keyboard>/rightArrow", "<Gamepad>/dpad", "<Gamepad>/leftStick");
                AssertBound(controls, Controls.ConfirmAction, "<Keyboard>/enter", "<Keyboard>/space", "<Gamepad>/buttonSouth");
                AssertBound(controls, Controls.CancelAction, "<Keyboard>/escape", "<Gamepad>/buttonEast");
                AssertBound(controls, Controls.EndTurnAction, "<Keyboard>/e", "<Gamepad>/buttonNorth");
                AssertBound(controls, Controls.RestartAction, "<Keyboard>/enter", "<Gamepad>/start");

                // Escape は取り消しと、Start はやり直しと同じキー。どちらにするかはブートストラップが盤と決着を見て決める。
                AssertBound(controls, Controls.PauseAction, "<Keyboard>/escape", "<Gamepad>/start");
            }
        }

        [Test]
        public void RefusesAMapWithoutPause()
        {
            var json = ShippedInput()
                .Replace("\"name\": \"Pause\"", "\"name\": \"Menu\"")
                .Replace("\"action\": \"Pause\"", "\"action\": \"Menu\"");

            var error = Assert.Throws<ArgumentException>(() => Controls.Load(json, RulesSpec.Default));

            Assert.That(error.Message, Does.Contain(Controls.PauseAction));
        }

        [Test]
        public void RefusesInputActionsItCannotUse()
        {
            var rules = RulesSpec.Default;

            Assert.Throws<FormatException>(() => Controls.Load("{ not json", rules));
            Assert.Throws<ArgumentException>(() => Controls.Load("{ \"name\": \"Empty\", \"maps\": [] }", rules));
            Assert.Throws<ArgumentNullException>(() => Controls.Load(null, rules));
            Assert.Throws<ArgumentNullException>(() => Controls.Load(ShippedInput(), null));
        }

        [Test]
        public void RefusesAMapThatLacksAnAction()
        {
            var json = ShippedInput()
                .Replace("\"name\": \"EndTurn\"", "\"name\": \"Skip\"")
                .Replace("\"action\": \"EndTurn\"", "\"action\": \"Skip\"");

            var error = Assert.Throws<ArgumentException>(() => Controls.Load(json, RulesSpec.Default));

            Assert.That(error.Message, Does.Contain("EndTurn"));
        }

        [Test]
        public void DisablingLetsGoOfTheHeldCursorAndDisposingDestroysTheActions()
        {
            var controls = Controls.Load(ShippedInput(), RulesSpec.Default);
            var actions = controls.Actions;
            Controls.StepCursor(controls.Repeat, Right, 0f);
            Assert.That(controls.Repeat.IsHeld, Is.True);

            controls.Disable();
            Assert.That(controls.Repeat.IsHeld, Is.False);

            controls.Dispose();
            Assert.That(actions == null, Is.True, "the parsed actions are destroyed");
            Assert.DoesNotThrow(controls.Dispose, "disposing twice is harmless");
            Assert.DoesNotThrow(controls.Disable);
        }

        [Test]
        public void TheShippedRulesSetTheRepeatTiming()
        {
            var rules = ShippedRules();

            using (var controls = Controls.Load(ShippedInput(), rules))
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
            var repeat = Controls.RepeatFor(rules);

            Assert.That(Controls.StepCursor(repeat, Right, frame).HasValue, Is.True, "the first tilt moves at once");

            var elapsed = 0.0;
            var moves = new List<double>();
            while (moves.Count < 3 && elapsed < 10.0)
            {
                elapsed += frame;
                if (Controls.StepCursor(repeat, Right, frame).HasValue)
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
        public void TheTimingIsReadFromTheRulesNotTheDefaults()
        {
            var rules = Rules(0.75f, 0.5f);
            Assert.That(rules.CursorRepeatDelaySeconds, Is.Not.EqualTo(RulesSpec.DefaultCursorRepeatDelaySeconds));
            Assert.That(rules.CursorRepeatIntervalSeconds, Is.Not.EqualTo(RulesSpec.DefaultCursorRepeatIntervalSeconds));

            var repeat = Controls.RepeatFor(rules);

            Assert.That(repeat.DelaySeconds, Is.EqualTo(0.75f));
            Assert.That(repeat.IntervalSeconds, Is.EqualTo(0.5f));
            Assert.That(Controls.StepCursor(repeat, Left, 0f), Is.EqualTo(Command.Move(-1, 0)), "the first tilt moves at once");
            Assert.That(Controls.StepCursor(repeat, Left, RulesSpec.DefaultCursorRepeatDelaySeconds), Is.Null, "the default delay has passed, but not the configured one");
            Assert.That(Controls.StepCursor(repeat, Left, 0.25f), Is.Null, "0.6 s held");
            Assert.That(Controls.StepCursor(repeat, Left, 0.25f), Is.EqualTo(Command.Move(-1, 0)), "0.85 s held: past the configured delay");
        }

        [Test]
        public void TheTimingWrittenInRulesJsonReachesTheRepeat()
        {
            var rules = RulesJson.Parse(
                "{ \"" + RulesJson.CursorRepeatDelaySecondsItem + "\": 0.75, \"" + RulesJson.CursorRepeatIntervalSecondsItem + "\": 0.5 }",
                "rules.json");

            using (var controls = Controls.Load(ShippedInput(), rules))
            {
                Assert.That(controls.Repeat.DelaySeconds, Is.EqualTo(0.75f));
                Assert.That(controls.Repeat.IntervalSeconds, Is.EqualTo(0.5f));
            }
        }

        [Test]
        public void TheDefaultRulesUseTheCoreRepeatDefaults()
        {
            var repeat = Controls.RepeatFor(RulesSpec.Default);

            Assert.That(repeat.DelaySeconds, Is.EqualTo(GameKit.Core.HeldRepeat.DefaultDelaySeconds));
            Assert.That(repeat.IntervalSeconds, Is.EqualTo(GameKit.Core.HeldRepeat.DefaultIntervalSeconds));
        }

        [Test]
        public void RepeatsAfterTheDelayThenEveryInterval()
        {
            var repeat = Controls.RepeatFor(Rules(0.5f, 0.25f));

            Assert.That(Controls.StepCursor(repeat, Right, 0f), Is.EqualTo(Command.Move(1, 0)));
            Assert.That(Controls.StepCursor(repeat, Right, 0.25f), Is.Null, "0.25 s held");
            Assert.That(Controls.StepCursor(repeat, Right, 0.125f), Is.Null, "0.375 s held");
            Assert.That(Controls.StepCursor(repeat, Right, 0.125f), Is.EqualTo(Command.Move(1, 0)), "0.5 s held: the delay has passed");
            Assert.That(Controls.StepCursor(repeat, Right, 0.125f), Is.Null, "0.625 s held");
            Assert.That(Controls.StepCursor(repeat, Right, 0.125f), Is.EqualTo(Command.Move(1, 0)), "0.75 s held: one interval later");
            Assert.That(Controls.StepCursor(repeat, Right, 0.25f), Is.EqualTo(Command.Move(1, 0)), "1 s held: another interval later");
        }

        [Test]
        public void ReleasingOrTurningStartsAgain()
        {
            var repeat = Controls.RepeatFor(Rules(0.5f, 0.25f));
            Controls.StepCursor(repeat, Right, 0f);
            Controls.StepCursor(repeat, Right, 0.25f);

            Assert.That(Controls.StepCursor(repeat, Up, 0f), Is.EqualTo(Command.Move(0, -1)), "a new direction moves at once");
            Assert.That(Controls.StepCursor(repeat, Up, 0.25f), Is.Null, "and waits the whole delay again");

            Assert.That(Controls.StepCursor(repeat, Vector2.zero, 0.25f), Is.Null);
            Assert.That(repeat.IsHeld, Is.False);
            Assert.That(Controls.StepCursor(repeat, Up, 0f), Is.EqualTo(Command.Move(0, -1)), "tilting again after letting go moves at once");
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
            var repeat = Controls.RepeatFor(RulesSpec.Default);

            Assert.That(Controls.StepCursor(repeat, new Vector2(x, y), 0f), Is.EqualTo(Command.Move(dx, dy)));
        }

        [Test]
        public void NoTiltMovesNothing()
        {
            var repeat = Controls.RepeatFor(RulesSpec.Default);

            Assert.That(Controls.StepCursor(repeat, Vector2.zero, 1f), Is.Null);
            Assert.That(Controls.StepCursor(repeat, new Vector2(float.NaN, 0f), 1f), Is.Null);
        }

        [Test]
        public void RefusesABadFrameTime()
        {
            var repeat = Controls.RepeatFor(RulesSpec.Default);

            Assert.Throws<ArgumentOutOfRangeException>(() => Controls.StepCursor(repeat, Right, -0.1f));
            Assert.Throws<ArgumentOutOfRangeException>(() => Controls.StepCursor(repeat, Right, float.NaN));
            Assert.Throws<ArgumentOutOfRangeException>(() => Controls.StepCursor(repeat, Right, float.PositiveInfinity));
            Assert.Throws<ArgumentNullException>(() => Controls.RepeatFor(null));
            Assert.Throws<ArgumentNullException>(() => Controls.StepCursor(null, Right, 0f));
        }

        private static void AssertBound(Controls controls, string action, params string[] paths)
        {
            var bindings = controls.Actions.FindAction(Controls.MapName + "/" + action, true).bindings;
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

        private static RulesSpec Rules(float delay, float interval)
        {
            return new RulesSpec(cursorRepeatDelaySeconds: delay, cursorRepeatIntervalSeconds: interval);
        }

        private static string ShippedInput()
        {
            var json = Resources.Load<TextAsset>(ResourcePaths.InputActionsPath);
            Assert.That(json, Is.Not.Null, "Resources/" + ResourcePaths.InputActionsPath + ".json");
            return json.text;
        }

        private static RulesSpec ShippedRules()
        {
            var json = Resources.Load<TextAsset>(ResourcePaths.RulesPath);
            Assert.That(json, Is.Not.Null, "Resources/" + ResourcePaths.RulesPath + ".json");
            return RulesJson.Parse(json.text, "rules.json");
        }
    }
}
