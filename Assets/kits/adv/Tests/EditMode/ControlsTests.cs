using System;
using Adv.Runtime;
using NUnit.Framework;
using UnityEngine;

namespace Adv.Tests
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
                Assert.That(controls.Read(), Is.Null, "nothing is pressed while the map is off");
            }
        }

        [Test]
        public void TheShippedInputActionsBindTheDocumentedKeys()
        {
            using (var controls = Controls.Load(ShippedInput()))
            {
                AssertBound(controls, Controls.AdvanceAction, "<Keyboard>/enter", "<Keyboard>/space", "<Mouse>/leftButton", "<Gamepad>/buttonSouth");
                AssertBound(controls, Controls.UpAction, "<Keyboard>/upArrow", "<Keyboard>/w", "<Gamepad>/dpad/up");
                AssertBound(controls, Controls.DownAction, "<Keyboard>/downArrow", "<Keyboard>/s", "<Gamepad>/dpad/down");
                AssertBound(controls, Controls.AutoAction, "<Keyboard>/a", "<Gamepad>/buttonNorth");
                AssertBound(controls, Controls.SkipAction, "<Keyboard>/ctrl", "<Gamepad>/rightShoulder");
                AssertBound(controls, Controls.BacklogAction, "<Keyboard>/l", "<Gamepad>/buttonWest");
                AssertBound(controls, Controls.CancelAction, "<Keyboard>/escape", "<Keyboard>/backspace", "<Gamepad>/buttonEast");
                AssertBound(controls, Controls.LeftAction, "<Keyboard>/leftArrow", "<Gamepad>/dpad/left");
                AssertBound(controls, Controls.RightAction, "<Keyboard>/rightArrow", "<Gamepad>/dpad/right");
                AssertBound(controls, Controls.ShakeAction, "<Keyboard>/x", "<Gamepad>/leftShoulder");
                AssertBound(controls, Controls.PresentAction, "<Keyboard>/e", "<Gamepad>/rightTrigger");
                AssertBound(controls, Controls.MenuAction, "<Keyboard>/tab", "<Gamepad>/start");
                AssertBound(controls, Controls.SystemAction, "<Keyboard>/m", "<Gamepad>/select");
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
                .Replace("\"name\": \"Backlog\"", "\"name\": \"History\"")
                .Replace("\"action\": \"Backlog\"", "\"action\": \"History\"");

            var error = Assert.Throws<ArgumentException>(() => Controls.Load(json));

            Assert.That(error.Message, Does.Contain("Backlog"));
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
            var json = Resources.Load<TextAsset>(ResourcePaths.InputActionsPath);
            Assert.That(json, Is.Not.Null, "Resources/" + ResourcePaths.InputActionsPath + ".json");
            return json.text;
        }
    }
}
