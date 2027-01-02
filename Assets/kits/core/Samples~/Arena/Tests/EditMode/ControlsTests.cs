using System;
using GameKit.Samples.Arena.Runtime;
using NUnit.Framework;
using UnityEngine;

namespace GameKit.Samples.Arena.Tests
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
                    Assert.That(controls.Actions.FindAction(Controls.MapName + "/" + name, false), Is.Not.Null, name);
                }

                var frame = controls.Read();
                Assert.That(frame.Move, Is.EqualTo(System.Numerics.Vector2.Zero), "nothing is pressed while the map is off");
                Assert.That(frame.Jump || frame.Dash || frame.FiresAny, Is.False);
            }
        }

        [TestCase(Controls.MoveAction, "<Keyboard>/w")]
        [TestCase(Controls.MoveAction, "<Keyboard>/a")]
        [TestCase(Controls.MoveAction, "<Keyboard>/s")]
        [TestCase(Controls.MoveAction, "<Keyboard>/d")]
        [TestCase(Controls.MoveAction, "<Gamepad>/leftStick")]
        [TestCase(Controls.JumpAction, "<Keyboard>/space")]
        [TestCase(Controls.JumpAction, "<Gamepad>/buttonSouth")]
        [TestCase(Controls.DashAction, "<Keyboard>/leftShift")]
        [TestCase(Controls.DashAction, "<Gamepad>/buttonEast")]
        [TestCase(Controls.GunAction, "<Keyboard>/j")]
        [TestCase(Controls.GunAction, "<Gamepad>/buttonWest")]
        [TestCase(Controls.BombAction, "<Keyboard>/k")]
        [TestCase(Controls.BombAction, "<Gamepad>/buttonNorth")]
        [TestCase(Controls.PodAction, "<Keyboard>/l")]
        [TestCase(Controls.PodAction, "<Gamepad>/rightShoulder")]
        [TestCase(Controls.RestartAction, "<Keyboard>/enter")]
        [TestCase(Controls.RestartAction, "<Gamepad>/buttonSouth")]
        [TestCase(Controls.PauseAction, "<Keyboard>/escape")]
        [TestCase(Controls.PauseAction, "<Gamepad>/start")]
        public void EachActionIsBoundToItsKeyAndGamepadButton(string action, string path)
        {
            using (var controls = Controls.Load(Resources.Load<TextAsset>(ResourcePaths.InputActionsPath).text))
            {
                var found = false;
                foreach (var binding in controls.Actions.FindAction(Controls.MapName + "/" + action, true).bindings)
                {
                    found |= binding.path == path;
                }

                Assert.That(found, Is.True, action + " is bound to " + path);
            }
        }

        [Test]
        public void ThePauseIsInTheMapButNotRequired()
        {
            using (var controls = Controls.Load(Resources.Load<TextAsset>(ResourcePaths.InputActionsPath).text))
            {
                Assert.That(controls.Pause, Is.SameAs(controls.Actions.FindAction(Controls.MapName + "/" + Controls.PauseAction, true)));
                Assert.That(Controls.ActionNames, Has.No.Member(Controls.PauseAction));
            }

            var json = Resources.Load<TextAsset>(ResourcePaths.InputActionsPath).text;
            var withoutPause = json.Replace("\"name\": \"Pause\"", "\"name\": \"Menu\"").Replace("\"action\": \"Pause\"", "\"action\": \"Menu\"");
            Assert.That(withoutPause, Is.Not.EqualTo(json));
            using (var controls = Controls.Load(withoutPause))
            {
                Assert.That(controls.Pause, Is.Null, "input actions made before the pause still load");
            }
        }

        [Test]
        public void ThePauseAndTheReturnToTheLoadoutShareNoButton()
        {
            using (var controls = Controls.Load(Resources.Load<TextAsset>(ResourcePaths.InputActionsPath).text))
            {
                foreach (var pause in controls.Pause.bindings)
                {
                    foreach (var restart in controls.Restart.bindings)
                    {
                        Assert.That(restart.path, Is.Not.EqualTo(pause.path), "one press would both open the pause and leave the result");
                    }
                }
            }
        }

        [Test]
        public void RefusesInputActionsItCannotUse()
        {
            Assert.Throws<FormatException>(() => Controls.Load("{ not json"));
            Assert.Throws<ArgumentException>(() => Controls.Load("{ \"name\": \"Empty\", \"maps\": [] }"));
            Assert.Throws<ArgumentException>(() => Controls.Load(
                "{ \"name\": \"NoPod\", \"maps\": [ { \"name\": \"Arena\", \"actions\": [ { \"name\": \"Move\", \"type\": \"Value\" } ], \"bindings\": [] } ] }"));
            Assert.Throws<ArgumentNullException>(() => Controls.Load(null));
            Assert.Throws<ArgumentNullException>(() => new Controls(null));
        }

        [Test]
        public void DisposingTwiceIsHarmless()
        {
            var controls = Controls.Load(Resources.Load<TextAsset>(ResourcePaths.InputActionsPath).text);

            controls.Dispose();

            Assert.DoesNotThrow(controls.Dispose);
            Assert.DoesNotThrow(controls.Enable);
            Assert.DoesNotThrow(controls.Disable);
        }
    }
}
