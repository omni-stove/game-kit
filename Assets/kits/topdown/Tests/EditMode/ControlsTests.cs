using System;
using NUnit.Framework;
using TopDown.Runtime;
using UnityEngine;

namespace TopDown.Tests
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

                Assert.That(controls.Read().Move, Is.EqualTo(System.Numerics.Vector2.Zero), "nothing is pressed while the map is off");
            }
        }

        [Test]
        public void RefusesInputActionsItCannotUse()
        {
            Assert.Throws<FormatException>(() => Controls.Load("{ not json"));
            Assert.Throws<ArgumentException>(() => Controls.Load("{ \"name\": \"Empty\", \"maps\": [] }"));
            Assert.Throws<ArgumentNullException>(() => Controls.Load(null));
        }

        [Test]
        public void AMapWithoutAKitActionIsRefusedByItsName()
        {
            const string json = "{ \"name\": \"NoRestart\", \"maps\": [ { \"name\": \"TopDown\", \"actions\": [ "
                + "{ \"name\": \"Move\", \"type\": \"Value\", \"expectedControlType\": \"Vector2\" }, "
                + "{ \"name\": \"Dodge\", \"type\": \"Button\" }, { \"name\": \"Attack\", \"type\": \"Button\" } ], \"bindings\": [] } ] }";

            var refused = Assert.Throws<ArgumentException>(() => Controls.Load(json));

            Assert.That(refused.Message, Does.Contain("the map '" + Controls.MapName + "' has no action '" + Controls.RestartAction + "'"));
        }

        [Test]
        public void DisposedControlsCanBeDisposedAndSwitchedAgain()
        {
            var controls = Controls.Load(Resources.Load<TextAsset>(ResourcePaths.InputActionsPath).text);
            var actions = controls.Actions;
            controls.Enable();

            controls.Dispose();

            Assert.That(actions == null, Is.True, "the parsed input actions are destroyed");
            Assert.DoesNotThrow(controls.Enable);
            Assert.DoesNotThrow(controls.Disable);
            Assert.DoesNotThrow(controls.Dispose);
        }

        [Test]
        public void EveryKitJsonIsInResources()
        {
            foreach (var path in new[]
            {
                ResourcePaths.TuningPath,
                ResourcePaths.StaminaPath,
                ResourcePaths.EnemiesPath,
                ResourcePaths.BehaviorsPath,
                ResourcePaths.RoomsPath,
                ResourcePaths.InputActionsPath,
            })
            {
                Assert.That(Resources.Load<TextAsset>(path), Is.Not.Null, path);
            }
        }
    }
}
