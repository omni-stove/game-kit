using System;
using System.Linq;
using Brawler.Core;
using Brawler.Runtime;
using GameKit.Core;
using GameKit.Runtime;
using NUnit.Framework;
using UnityEngine;

namespace Brawler.Tests
{
    public sealed class ControlsTests
    {
        [Test]
        public void TheKitInputActionsHaveEveryAction()
        {
            var json = Resources.Load<TextAsset>(ResourcePaths.InputActionsPath);
            Assert.That(json, Is.Not.Null, "Resources/" + ResourcePaths.InputActionsPath + ".json");

            using (var controls = Controls.Load(json.text))
            {
                foreach (var name in Controls.ActionNames)
                {
                    Assert.That(controls.Actions.FindAction(InputActions.MapName + "/" + name, false), Is.Not.Null, name);
                }

                var frame = controls.Read();
                Assert.That(frame.MoveX, Is.Zero, "nothing is pressed while the map is off");
                Assert.That(frame.MoveZ, Is.Zero);
                Assert.That(frame.Attack || frame.Jump || frame.Special || frame.Grab || frame.Run, Is.False);
                Assert.That(controls.IsEnabled, Is.False);
            }
        }

        [Test]
        public void EveryActionIsBoundToTheKeyboardAndTheGamepad()
        {
            using (var controls = Controls.Load(Resources.Load<TextAsset>(ResourcePaths.InputActionsPath).text))
            {
                foreach (var name in Controls.ActionNames)
                {
                    var paths = controls.Actions.FindAction(InputActions.MapName + "/" + name, true).bindings
                        .Where(b => !b.isComposite)
                        .Select(b => b.path)
                        .ToList();
                    Assert.That(paths, Has.Some.StartsWith("<Keyboard>"), name);
                    Assert.That(paths, Has.Some.StartsWith("<Gamepad>"), name);
                }
            }
        }

        [Test]
        public void TheControlsAreOnOnlyWhileEnabledAndNotDisposed()
        {
            var controls = Controls.Load(Resources.Load<TextAsset>(ResourcePaths.InputActionsPath).text);

            controls.Enable();
            Assert.That(controls.IsEnabled, Is.True);
            controls.Disable();
            Assert.That(controls.IsEnabled, Is.False);
            controls.Dispose();
            controls.Enable();
            Assert.That(controls.IsEnabled, Is.False, "disposed controls stay off");
            controls.Dispose();
        }

        [Test]
        public void RefusesInputActionsItCannotUse()
        {
            Assert.Throws<FormatException>(() => Controls.Load("{ not json"));
            Assert.Throws<ArgumentException>(() => Controls.Load("{ \"name\": \"Empty\", \"maps\": [] }"));
            Assert.Throws<ArgumentException>(() => Controls.Load(
                "{ \"name\": \"Short\", \"maps\": [ { \"name\": \"Brawler\", \"actions\": [ { \"name\": \"Move\", \"type\": \"Value\" } ], \"bindings\": [] } ] }"));
            Assert.Throws<ArgumentNullException>(() => Controls.Load(null));
            Assert.Throws<ArgumentNullException>(() => new Controls(null));
        }

        [Test]
        public void EveryKitJsonIsInResources()
        {
            foreach (var path in new[]
            {
                ResourcePaths.TuningPath,
                ResourcePaths.MovesPath,
                ResourcePaths.EnemiesPath,
                ResourcePaths.StagesPath,
                ResourcePaths.ViewPath,
                ResourcePaths.InputActionsPath,
                ResourcePaths.SoundsPath,
                ResourcePaths.FeedbackPath,
                ResourcePaths.TouchControlsPath,
            })
            {
                Assert.That(Resources.Load<TextAsset>(path), Is.Not.Null, path);
            }
        }

        [Test]
        public void EscapeAndTheGamepadStartPauseAndTheStartAlsoRestarts()
        {
            using (var controls = Controls.Load(Resources.Load<TextAsset>(ResourcePaths.InputActionsPath).text))
            {
                Assert.That(controls.Pause.bindings.Select(b => b.path), Is.EquivalentTo(new[] { "<Keyboard>/escape", "<Gamepad>/start" }));
                Assert.That(controls.Restart.bindings.Select(b => b.path), Has.Member("<Gamepad>/start"), "the Bootstrap tells them apart by whether the game is over");
                Assert.That(SettingsMenuHost.PathOf(controls.Pause), Is.EqualTo(InputActions.PausePath));
            }
        }

        [Test]
        public void EveryTouchControlDrivesAKitActionThroughAGamepadControl()
        {
            var json = Resources.Load<TextAsset>(ResourcePaths.TouchControlsPath);
            var spec = TouchControlsJson.Parse(json.text, json.name);

            using (var controls = Controls.Load(Resources.Load<TextAsset>(ResourcePaths.InputActionsPath).text))
            {
                Assert.That(spec.Sticks.Select(s => s.Action), Is.EqualTo(new[] { InputActions.MapName + "/" + InputActions.Move }));
                foreach (var stick in spec.Sticks)
                {
                    var action = controls.Actions.FindAction(stick.Action);
                    Assert.That(action, Is.Not.Null, stick.Id);
                    Assert.That(TouchControlBinding.FindPath(action, TouchControlBinding.StickLayout), Is.Not.Null, stick.Id);
                }

                foreach (var button in spec.Buttons)
                {
                    var action = controls.Actions.FindAction(button.Action);
                    Assert.That(action, Is.Not.Null, button.Id);
                    Assert.That(TouchControlBinding.FindPath(action, TouchControlBinding.ButtonLayout), Is.Not.Null, button.Id);
                }

                var actions = spec.Buttons.Select(b => b.Action).ToList();
                foreach (var name in new[] { InputActions.Attack, InputActions.Jump, InputActions.Grab, InputActions.Special, InputActions.Run, InputActions.Pause })
                {
                    Assert.That(actions, Has.Member(InputActions.MapName + "/" + name), name);
                }
            }
        }
    }
}
