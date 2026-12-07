using System;
using NUnit.Framework;
using Rpg.Core;
using Rpg.Runtime;
using UnityEngine;

namespace Rpg.Tests
{
    public sealed class ControlsTests
    {
        [Test]
        public void TheShippedInputActionsHaveEveryAction()
        {
            using (var controls = Controls.Load(ShippedInput()))
            {
                foreach (var name in Controls.ActionNames)
                {
                    Assert.That(controls.Actions.FindAction(Controls.MapName + "/" + name, false), Is.Not.Null, name);
                }

                Assert.That(controls.Actions.FindControlScheme("Keyboard"), Is.Not.Null, "Keyboard");
                Assert.That(controls.Actions.FindControlScheme("Gamepad"), Is.Not.Null, "Gamepad");

                var input = controls.Read();
                Assert.That(input.Move, Is.Null, "nothing is held while the map is off");
                Assert.That(input.Confirm, Is.False);
            }
        }

        [Test]
        public void TheShippedInputActionsBindTheDocumentedKeys()
        {
            using (var controls = Controls.Load(ShippedInput()))
            {
                AssertBound(
                    controls,
                    Controls.MoveAction,
                    "<Keyboard>/w",
                    "<Keyboard>/a",
                    "<Keyboard>/s",
                    "<Keyboard>/d",
                    "<Keyboard>/upArrow",
                    "<Keyboard>/downArrow",
                    "<Keyboard>/leftArrow",
                    "<Keyboard>/rightArrow",
                    "<Gamepad>/leftStick",
                    "<Gamepad>/dpad");
                AssertBound(controls, Controls.ConfirmAction, "<Keyboard>/enter", "<Keyboard>/space", "<Keyboard>/e", "<Gamepad>/buttonSouth");
            }
        }

        [Test]
        public void TheStickPicksTheLargerAxisAndScreenUpIsTheRowAbove()
        {
            Assert.That(Controls.DirectionOf(new Vector2(0f, 1f)), Is.EqualTo(FieldDirection.Up));
            Assert.That(Controls.DirectionOf(new Vector2(0f, -1f)), Is.EqualTo(FieldDirection.Down));
            Assert.That(Controls.DirectionOf(new Vector2(-1f, 0f)), Is.EqualTo(FieldDirection.Left));
            Assert.That(Controls.DirectionOf(new Vector2(1f, 0f)), Is.EqualTo(FieldDirection.Right));
            Assert.That(Controls.DirectionOf(new Vector2(0.9f, -0.4f)), Is.EqualTo(FieldDirection.Right));
            Assert.That(Controls.DirectionOf(new Vector2(0.3f, 0.8f)), Is.EqualTo(FieldDirection.Up));
            Assert.That(Controls.DirectionOf(new Vector2(0.7071f, 0.7071f)), Is.EqualTo(FieldDirection.Right), "a tie goes sideways");
        }

        [Test]
        public void ASmallTiltIsNotAStep()
        {
            Assert.That(Controls.DirectionOf(Vector2.zero), Is.Null);
            Assert.That(Controls.DirectionOf(new Vector2(0.3f, 0.3f)), Is.Null);
            Assert.That(Controls.DirectionOf(new Vector2(FieldSpec.DefaultMoveDeadZone, 0f)), Is.EqualTo(FieldDirection.Right));
            Assert.That(Controls.DirectionOf(new Vector2(float.NaN, 1f)), Is.Null);
        }

        [Test]
        public void TheDeadZoneComesFromTheGivenValue()
        {
            Assert.That(Controls.DirectionOf(new Vector2(0.3f, 0f), 0.2f), Is.EqualTo(FieldDirection.Right));
            Assert.That(Controls.DirectionOf(new Vector2(0.6f, 0f), 0.8f), Is.Null);
            Assert.That(Controls.DirectionOf(new Vector2(0.01f, 0f), 0f), Is.EqualTo(FieldDirection.Right));
        }

        [Test]
        public void TheControlsStartWithTheDefaultDeadZoneAndRefuseOneThatNeverWalks()
        {
            using (var controls = Controls.Load(ShippedInput()))
            {
                Assert.That(controls.MoveDeadZone, Is.EqualTo(FieldSpec.DefaultMoveDeadZone));

                controls.MoveDeadZone = 0.25f;

                Assert.That(controls.MoveDeadZone, Is.EqualTo(0.25f));
                Assert.Throws<ArgumentOutOfRangeException>(() => controls.MoveDeadZone = 1f);
                Assert.Throws<ArgumentOutOfRangeException>(() => controls.MoveDeadZone = -0.1f);
                Assert.Throws<ArgumentOutOfRangeException>(() => controls.MoveDeadZone = float.NaN);
                Assert.That(controls.MoveDeadZone, Is.EqualTo(0.25f));
            }
        }

        [Test]
        public void RefusesInputActionsItCannotUse()
        {
            Assert.Throws<FormatException>(() => Controls.Load("{ not json"));
            Assert.Throws<ArgumentException>(() => Controls.Load("{ \"name\": \"Empty\", \"maps\": [] }"));
            Assert.Throws<ArgumentNullException>(() => Controls.Load(null));
            Assert.Throws<ArgumentNullException>(() => new Controls(null));
        }

        [Test]
        public void RefusesAMapThatLacksAnAction()
        {
            var json = ShippedInput()
                .Replace("\"name\": \"Confirm\"", "\"name\": \"Talk\"")
                .Replace("\"action\": \"Confirm\"", "\"action\": \"Talk\"");

            var error = Assert.Throws<ArgumentException>(() => Controls.Load(json));

            Assert.That(error.Message, Does.Contain("Confirm"));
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

        private static string ShippedInput()
        {
            var path = DataFiles.ResourcePathOf(DataFiles.InputActionsFile);
            var json = Resources.Load<TextAsset>(path);
            Assert.That(json, Is.Not.Null, "Resources/" + path + ".json");
            return json.text;
        }
    }
}
