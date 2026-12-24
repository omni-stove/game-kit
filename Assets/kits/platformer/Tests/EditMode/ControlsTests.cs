using System;
using NUnit.Framework;
using Platformer.Core;
using Platformer.Runtime;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Platformer.Tests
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
                Assert.That(frame.Horizontal, Is.Zero, "nothing is pressed while the map is off");
                Assert.That(frame.JumpPressed || frame.JumpHeld || frame.Dash || frame.Attack, Is.False);
            }
        }

        [Test]
        public void EveryActionTakesTheKeyboardAndTheGamepad()
        {
            using (var controls = Controls.Load(Resources.Load<TextAsset>(ResourcePaths.InputActionsPath).text))
            {
                foreach (var action in new[] { controls.Move, controls.Jump, controls.Dash, controls.Attack, controls.Restart, controls.Pause })
                {
                    Assert.That(HasBinding(action, "<Keyboard>"), Is.True, action.name + " on the keyboard");
                    Assert.That(HasBinding(action, "<Gamepad>"), Is.True, action.name + " on the gamepad");
                }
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
                "{ \"name\": \"MoveOnly\", \"maps\": [ { \"name\": \"Platformer\", \"actions\": [ { \"name\": \"Move\", \"type\": \"Value\" } ], \"bindings\": [] } ] }"));
            Assert.Throws<ArgumentNullException>(() => Controls.Load(null));
        }

        [Test]
        public void EveryKitJsonIsInResources()
        {
            foreach (var path in new[]
            {
                ResourcePaths.TuningPath,
                ResourcePaths.AbilitiesPath,
                ResourcePaths.EnemiesPath,
                ResourcePaths.BehaviorsPath,
                ResourcePaths.RoomsPath,
                ResourcePaths.InputActionsPath,
                ResourcePaths.FeedbackPath,
            })
            {
                Assert.That(Resources.Load<TextAsset>(path), Is.Not.Null, path);
            }
        }

        [Test]
        public void ThePauseOpensWithEscapeAndTheGamepadStart()
        {
            using (var controls = Controls.Load(Resources.Load<TextAsset>(ResourcePaths.InputActionsPath).text))
            {
                var paths = new System.Collections.Generic.List<string>();
                foreach (var binding in controls.Pause.bindings)
                {
                    paths.Add(binding.path);
                }

                Assert.That(paths, Has.Member("<Keyboard>/escape"));
                Assert.That(paths, Has.Member("<Gamepad>/start"));
                Assert.That(controls.Pause.type, Is.EqualTo(InputActionType.Button));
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
