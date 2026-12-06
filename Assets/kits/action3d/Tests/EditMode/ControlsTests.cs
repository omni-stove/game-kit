using System;
using Action3D.Runtime;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Action3D.Tests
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
            }
        }

        // キーボードとマウス、ゲームパッドのどちらでも遊べるよう、どの操作も両方に割り当てる。マウスだけで回す Point はキーボードの組に入れる。
        [TestCase(Controls.MoveAction, "<Keyboard>/w", "<Gamepad>/leftStick")]
        [TestCase(Controls.LookAction, "<Keyboard>/rightArrow", "<Gamepad>/rightStick")]
        [TestCase(Controls.JumpAction, "<Keyboard>/space", "<Gamepad>/buttonSouth")]
        [TestCase(Controls.PoundAction, "<Keyboard>/leftShift", "<Gamepad>/buttonWest")]
        [TestCase(Controls.RestartAction, "<Keyboard>/enter", "<Gamepad>/start")]
        public void EveryActionIsBoundOnTheKeyboardAndTheGamepad(string action, string keyboard, string gamepad)
        {
            using (var controls = Controls.Load(Resources.Load<TextAsset>(ResourcePaths.InputActionsPath).text))
            {
                var bindings = controls.Actions.FindAction(Controls.MapName + "/" + action, true).bindings;

                Assert.That(bindings, Has.Some.Matches<InputBinding>(b => b.path == keyboard), keyboard);
                Assert.That(bindings, Has.Some.Matches<InputBinding>(b => b.path == gamepad), gamepad);
            }
        }

        [Test]
        public void TheMouseTurnsTheCameraByItsMovement()
        {
            using (var controls = Controls.Load(Resources.Load<TextAsset>(ResourcePaths.InputActionsPath).text))
            {
                Assert.That(controls.Point.bindings, Has.Some.Matches<InputBinding>(b => b.path == "<Mouse>/delta"));
            }
        }

        [Test]
        public void NothingIsPressedWhileTheMapIsOffAndTheCameraYawIsPassedOn()
        {
            using (var controls = Controls.Load(Resources.Load<TextAsset>(ResourcePaths.InputActionsPath).text))
            {
                var frame = controls.Read(45f);

                Assert.That(frame.Move, Is.EqualTo(System.Numerics.Vector2.Zero));
                Assert.That(frame.CameraYaw, Is.EqualTo(45f));
                Assert.That(frame.JumpPressed || frame.JumpHeld || frame.PoundPressed, Is.False);
                Assert.That(controls.ReadLook(), Is.EqualTo(System.Numerics.Vector2.Zero));
                Assert.That(controls.ReadPoint(), Is.EqualTo(System.Numerics.Vector2.Zero));
            }
        }

        [Test]
        public void RefusesInputActionsItCannotUse()
        {
            Assert.Throws<FormatException>(() => Controls.Load("{ not json"));
            Assert.Throws<ArgumentException>(() => Controls.Load("{ \"name\": \"Empty\", \"maps\": [] }"));
            Assert.Throws<ArgumentException>(() => Controls.Load(
                "{ \"name\": \"Partial\", \"maps\": [ { \"name\": \"Action3D\", \"actions\": [ { \"name\": \"Move\", \"type\": \"Value\" } ], \"bindings\": [] } ] }"));
            Assert.Throws<ArgumentNullException>(() => Controls.Load(null));
        }

        [Test]
        public void DisposingTwiceIsHarmless()
        {
            var controls = Controls.Load(Resources.Load<TextAsset>(ResourcePaths.InputActionsPath).text);

            controls.Dispose();
            controls.Dispose();
            controls.Enable();
        }
    }
}
