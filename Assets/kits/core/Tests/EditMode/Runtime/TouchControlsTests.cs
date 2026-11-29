using System;
using System.Text.RegularExpressions;
using GameKit.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace GameKit.Runtime.Tests
{
    public sealed class TouchControlsTests
    {
        [Test]
        public void AButtonFindsTheGamepadButtonOfItsAction()
        {
            using (var jump = Action("Jump", InputActionType.Button, "<Keyboard>/space", "<Gamepad>/buttonSouth"))
            {
                Assert.That(TouchControlBinding.FindPath(jump, TouchControlBinding.ButtonLayout), Is.EqualTo("<Gamepad>/buttonSouth"));
                Assert.That(TouchControlBinding.FindPath(jump, TouchControlBinding.StickLayout), Is.Null, "a button is no stick");
            }
        }

        [Test]
        public void AStickFindsTheGamepadStickPastTheKeyboardComposite()
        {
            using (var move = new InputAction("Move", InputActionType.Value))
            {
                move.AddCompositeBinding("2DVector")
                    .With("Up", "<Keyboard>/w")
                    .With("Down", "<Keyboard>/s")
                    .With("Left", "<Keyboard>/a")
                    .With("Right", "<Keyboard>/d");
                move.AddBinding("<Gamepad>/leftStick");

                Assert.That(TouchControlBinding.FindPath(move, TouchControlBinding.StickLayout), Is.EqualTo("<Gamepad>/leftStick"));
                Assert.That(TouchControlBinding.FindPath(move, TouchControlBinding.ButtonLayout), Is.Null);
            }
        }

        [Test]
        public void ATriggerCountsAsAButton()
        {
            using (var fire = Action("Attack", InputActionType.Button, "<Mouse>/leftButton", "<Gamepad>/rightTrigger"))
            {
                Assert.That(TouchControlBinding.FindPath(fire, TouchControlBinding.ButtonLayout), Is.EqualTo("<Gamepad>/rightTrigger"));
            }
        }

        [Test]
        public void ARebindMovesTheTouchControlToo()
        {
            using (var jump = Action("Jump", InputActionType.Button, "<Keyboard>/space", "<Gamepad>/buttonSouth"))
            {
                jump.ApplyBindingOverride(1, "<Gamepad>/buttonEast");
                Assert.That(TouchControlBinding.FindPath(jump, TouchControlBinding.ButtonLayout), Is.EqualTo("<Gamepad>/buttonEast"));

                jump.ApplyBindingOverride(1, string.Empty);
                Assert.That(TouchControlBinding.FindPath(jump, TouchControlBinding.ButtonLayout), Is.Null, "an unbound gamepad button gives nothing to press");
            }
        }

        [Test]
        public void OnlyGamepadBindingsAreDriven()
        {
            using (var tap = Action("Tap", InputActionType.Button, "<Touchscreen>/primaryTouch/tap", "<Keyboard>/space", "<Mouse>/leftButton"))
            {
                Assert.That(TouchControlBinding.FindPath(tap, TouchControlBinding.ButtonLayout), Is.Null);
            }
        }

        [Test]
        public void AWrittenPathWinsOverTheBinding()
        {
            using (var jump = Action("Jump", InputActionType.Button, "<Gamepad>/buttonSouth"))
            {
                Assert.That(TouchControlBinding.Resolve(jump, " <Gamepad>/buttonNorth ", TouchControlBinding.ButtonLayout), Is.EqualTo("<Gamepad>/buttonNorth"));
                Assert.That(TouchControlBinding.Resolve(jump, null, TouchControlBinding.ButtonLayout), Is.EqualTo("<Gamepad>/buttonSouth"));
            }

            Assert.That(TouchControlBinding.Resolve(null, "<Gamepad>/leftStick", TouchControlBinding.StickLayout), Is.EqualTo("<Gamepad>/leftStick"));
            Assert.That(TouchControlBinding.Resolve(null, null, TouchControlBinding.StickLayout), Is.Null);
        }

        [Test]
        public void ABadQueryIsRefused()
        {
            Assert.Throws<ArgumentNullException>(() => TouchControlBinding.FindPath(null, TouchControlBinding.ButtonLayout));
            using (var jump = Action("Jump", InputActionType.Button, "<Gamepad>/buttonSouth"))
            {
                Assert.Throws<ArgumentException>(() => TouchControlBinding.FindPath(jump, string.Empty));
            }
        }

        [Test]
        public void AFingerIsFollowedUntilItLifts()
        {
            var finger = new TouchFinger();
            Assert.That(finger.IsHeld, Is.False);

            Assert.That(finger.Begin(3, new Vector2(100f, 200f)), Is.True);
            Assert.That(finger.IsHeld, Is.True);
            Assert.That(finger.Position, Is.EqualTo(new Vector2(100f, 200f)));

            Assert.That(finger.Move(4, new Vector2(900f, 900f), true), Is.False, "another finger does not move this one");
            Assert.That(finger.Position, Is.EqualTo(new Vector2(100f, 200f)));

            Assert.That(finger.Move(3, new Vector2(400f, 50f), true), Is.True, "the finger is followed even outside the area it started in");
            Assert.That(finger.Position, Is.EqualTo(new Vector2(400f, 50f)));

            Assert.That(finger.Move(3, new Vector2(400f, 50f), false), Is.False);
            Assert.That(finger.IsHeld, Is.False);
            Assert.That(finger.Position, Is.EqualTo(Vector2.zero));
        }

        [Test]
        public void TouchIdZeroIsNoFinger()
        {
            var finger = new TouchFinger();

            Assert.That(finger.Begin(0, Vector2.one), Is.False);
            Assert.That(finger.IsHeld, Is.False);
            Assert.That(finger.Move(0, Vector2.one, true), Is.False);
        }

        [Test]
        public void NoTouchscreenLetsGo()
        {
            var finger = new TouchFinger();
            finger.Begin(1, Vector2.one);

            Assert.That(finger.Update(null, _ => true), Is.False);
            Assert.That(finger.IsHeld, Is.False);
            Assert.Throws<ArgumentNullException>(() => finger.Update(null, null));
        }

        [Test]
        public void AnUntouchedScreenHoldsNothing()
        {
            var screen = InputSystem.AddDevice<Touchscreen>();
            try
            {
                var finger = new TouchFinger();
                var asked = 0;

                Assert.That(finger.Update(screen, _ =>
                {
                    asked++;
                    return true;
                }), Is.False);
                Assert.That(asked, Is.EqualTo(0), "only a finger that just touched down is asked about");

                finger.Begin(7, Vector2.one);
                Assert.That(finger.Update(screen, _ => true), Is.False, "a finger the screen no longer has is let go");
                Assert.That(finger.IsHeld, Is.False);
            }
            finally
            {
                InputSystem.RemoveDevice(screen);
            }
        }

        [Test]
        public void TheGuiRectFlipsTheScreenUpsideDown()
        {
            var rect = OnScreenTouchControl.GuiRect(new Vector2(200f, 300f), 50f, 1000f);

            Assert.That(rect, Is.EqualTo(new Rect(150f, 650f, 100f, 100f)));
        }

        [Test]
        public void TheBuiltShapesAreRound()
        {
            var ring = TouchShapes.Circle(64, 0.25f);
            var disc = TouchShapes.Circle(64, 1f);
            try
            {
                Assert.That(ring.width, Is.EqualTo(64));
                Assert.That(ring.GetPixel(32, 32).a, Is.EqualTo(0f), "a ring is hollow");
                Assert.That(ring.GetPixel(32, 60).a, Is.EqualTo(1f).Within(0.01f));
                Assert.That(disc.GetPixel(32, 32).a, Is.EqualTo(1f).Within(0.01f));
                Assert.That(disc.GetPixel(0, 0).a, Is.EqualTo(0f), "the corners are clear");
            }
            finally
            {
                Object.DestroyImmediate(ring);
                Object.DestroyImmediate(disc);
            }
        }

        [Test]
        public void TheContentJsonWinsOverResources()
        {
            var json = new TextAsset("{\"sticks\": [{\"id\": \"look\", \"action\": \"Look\", \"x\": 0.8, \"y\": 0.3}]}") { name = "touch-controls" };
            try
            {
                var read = 0;
                var spec = TouchControlsLoader.LoadSpec(json, _ =>
                {
                    read++;
                    return null;
                });

                Assert.That(spec.FindStick("look").Action, Is.EqualTo("Look"));
                Assert.That(spec.FindStick("move"), Is.Null);
                Assert.That(spec.FindButton("jump").Action, Is.EqualTo("Jump"), "the left out buttons keep the kit default");
                Assert.That(read, Is.EqualTo(0));
            }
            finally
            {
                Object.DestroyImmediate(json);
            }
        }

        [Test]
        public void NoJsonGivesTheKitLayout()
        {
            string asked = null;

            var spec = TouchControlsLoader.LoadSpec(null, path =>
            {
                asked = path;
                return null;
            });

            Assert.That(asked, Is.EqualTo("Tuning/touch-controls"));
            Assert.That(spec, Is.SameAs(TouchControlsSpec.Default));
            Assert.That(TouchControlsLoader.ReadSpec(null, "none"), Is.SameAs(TouchControlsSpec.Default));
        }

        [Test]
        public void UnreadableJsonWarnsAndGivesTheKitLayout()
        {
            LogAssert.Expect(LogType.Warning, new Regex(@"^\[Touch\] touch controls 'broken-touch' could not be read .*deadzone"));

            var spec = TouchControlsLoader.ReadSpec(
                "{\"sticks\": [{\"id\": \"move\", \"action\": \"Move\", \"x\": 0.2, \"y\": 0.3, \"deadzone\": 2}]}", "broken-touch");

            Assert.That(spec, Is.SameAs(TouchControlsSpec.Default));
        }

        [Test]
        public void TheLogTagIsFixed()
        {
            Assert.That(TouchControlsLog.LogTag, Is.EqualTo("[Touch]"));
            Assert.That(TouchControlsLog.NoBinding("move", "Move", TouchControlBinding.StickLayout), Does.StartWith("[Touch] 'move'"));
        }

        private static InputAction Action(string name, InputActionType type, params string[] paths)
        {
            var action = new InputAction(name, type);
            foreach (var path in paths)
            {
                action.AddBinding(path);
            }

            return action;
        }
    }
}
