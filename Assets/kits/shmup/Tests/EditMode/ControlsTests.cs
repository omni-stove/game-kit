using System;
using System.Linq;
using NUnit.Framework;
using Shmup.Core;
using Shmup.Runtime;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Shmup.Tests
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
                Assert.That(frame.Move, Is.EqualTo(System.Numerics.Vector2.Zero), "nothing is pressed while the map is off");
                Assert.That(frame.Focus || frame.Shot || frame.Bomb, Is.False);
            }
        }

        [Test]
        public void EveryActionTakesTheKeyboardAndTheGamepad()
        {
            using (var controls = Controls.Load(Resources.Load<TextAsset>(ResourcePaths.InputActionsPath).text))
            {
                foreach (var action in new[] { controls.Move, controls.Focus, controls.Shot, controls.Bomb, controls.Restart, controls.Pause })
                {
                    Assert.That(HasBinding(action, "<Keyboard>"), Is.True, action.name + " on the keyboard");
                    Assert.That(HasBinding(action, "<Gamepad>"), Is.True, action.name + " on the gamepad");
                }
            }
        }

        [Test]
        public void EscapeAndStartPauseAndRestartTakesAnotherPadButton()
        {
            using (var controls = Controls.Load(Resources.Load<TextAsset>(ResourcePaths.InputActionsPath).text))
            {
                Assert.That(controls.Pause.bindings.Select(b => b.path), Is.EquivalentTo(new[] { "<Keyboard>/escape", "<Gamepad>/start" }));
                Assert.That(controls.Restart.bindings.Select(b => b.path), Has.No.Member("<Gamepad>/start"), "Start opens the pause");
            }
        }

        [Test]
        public void ABombPressHeldBackForTheNextStepIsPassedOn()
        {
            using (var controls = Controls.Load(Resources.Load<TextAsset>(ResourcePaths.InputActionsPath).text))
            {
                Assert.That(controls.Read(true).Bomb, Is.True);
                Assert.That(controls.Read(false).Bomb, Is.False);
            }
        }

        [Test]
        public void DisposedControlsCannotBeEnabledAgain()
        {
            var controls = Controls.Load(Resources.Load<TextAsset>(ResourcePaths.InputActionsPath).text);
            controls.Enable();
            Assert.That(controls.IsEnabled, Is.True);

            controls.Dispose();
            controls.Enable();

            Assert.That(controls.IsEnabled, Is.False);
            Assert.DoesNotThrow(controls.Dispose);
        }

        [Test]
        public void RefusesInputActionsItCannotUse()
        {
            Assert.Throws<FormatException>(() => Controls.Load("{ not json"));
            Assert.Throws<ArgumentException>(() => Controls.Load("{ \"name\": \"Empty\", \"maps\": [] }"));
            Assert.Throws<ArgumentException>(() => Controls.Load(
                "{ \"name\": \"MoveOnly\", \"maps\": [ { \"name\": \"Shmup\", \"actions\": [ { \"name\": \"Move\", \"type\": \"Value\" } ], \"bindings\": [] } ] }"));
            Assert.Throws<ArgumentNullException>(() => Controls.Load(null));
        }

        [Test]
        public void EveryKitJsonIsInResources()
        {
            foreach (var path in new[]
            {
                ResourcePaths.TuningPath,
                ResourcePaths.PatternsPath,
                ResourcePaths.EnemiesPath,
                ResourcePaths.StagePath,
                ResourcePaths.InputActionsPath,
                ResourcePaths.FeedbackPath,
            })
            {
                Assert.That(Resources.Load<TextAsset>(path), Is.Not.Null, path);
            }
        }

        private static bool HasBinding(InputAction action, string device)
        {
            foreach (var binding in action.bindings)
            {
                if (!binding.isComposite && binding.path != null && binding.path.StartsWith(device, StringComparison.Ordinal))
                {
                    return true;
                }
            }

            return false;
        }
    }
}
