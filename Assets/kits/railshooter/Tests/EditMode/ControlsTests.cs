using System;
using System.Linq;
using NUnit.Framework;
using RailShooter.Runtime;
using UnityEngine;
using UnityEngine.InputSystem;

namespace RailShooter.Tests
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
                Assert.That(frame.Aim, Is.EqualTo(System.Numerics.Vector2.Zero));
                Assert.That(frame.Shot || frame.Roll || frame.Boost || frame.Brake, Is.False);
            }
        }

        // キーボードとマウス、ゲームパッドのどちらでも全部の操作ができるかを見る。
        [TestCase("<Keyboard>")]
        [TestCase("<Gamepad>")]
        public void EveryActionIsBoundOnTheDevice(string device)
        {
            var json = Resources.Load<TextAsset>(ResourcePaths.InputActionsPath);

            using (var controls = Controls.Load(json.text))
            {
                foreach (var name in Controls.ActionNames)
                {
                    var action = controls.Actions.FindAction(Controls.MapName + "/" + name, true);
                    var bound = false;
                    foreach (var binding in action.bindings)
                    {
                        bound |= binding.path != null && binding.path.StartsWith(device, StringComparison.Ordinal);
                    }

                    Assert.That(bound, Is.True, name + " on " + device);
                }
            }
        }

        [Test]
        public void TheAimFollowsTheMouse()
        {
            var json = Resources.Load<TextAsset>(ResourcePaths.InputActionsPath);

            using (var controls = Controls.Load(json.text))
            {
                var mouse = false;
                foreach (var binding in controls.Aim.bindings)
                {
                    mouse |= binding.path == "<Mouse>/delta";
                }

                Assert.That(mouse, Is.True);
                Assert.That(controls.Shot.bindings, Has.Some.Matches<InputBinding>(b => b.path == "<Mouse>/leftButton"));
            }
        }

        // パッドの Start は、遊んでいる間はポーズ、終わった後はやり直しに使うので、両方に割り当てる。
        [Test]
        public void PauseIsEscapeAndTheStartButtonThatAlsoRestarts()
        {
            var json = Resources.Load<TextAsset>(ResourcePaths.InputActionsPath);

            using (var controls = Controls.Load(json.text))
            {
                Assert.That(Controls.PauseAction, Is.EqualTo(GameKit.Runtime.KitHostOptions.DefaultPauseActionName), "the kit host finds Pause by its name");
                Assert.That(controls.Pause.bindings.Select(b => b.path), Is.EquivalentTo(new[] { "<Keyboard>/escape", "<Gamepad>/start" }));
                Assert.That(controls.Restart.bindings.Select(b => b.path), Has.Member("<Gamepad>/start"));
                Assert.That(controls.Restart.bindings.Select(b => b.path), Has.No.Member("<Keyboard>/escape"));
            }
        }

        [Test]
        public void RefusesInputActionsItCannotUse()
        {
            Assert.Throws<FormatException>(() => Controls.Load("{ not json"));
            Assert.Throws<ArgumentException>(() => Controls.Load("{ \"name\": \"Empty\", \"maps\": [] }"));
            Assert.Throws<ArgumentException>(() => Controls.Load(
                "{ \"name\": \"Partial\", \"maps\": [ { \"name\": \"RailShooter\", \"actions\": [ { \"name\": \"Move\", \"type\": \"Value\" } ], \"bindings\": [] } ] }"));
            Assert.Throws<ArgumentNullException>(() => Controls.Load(null));
            Assert.Throws<ArgumentNullException>(() => new Controls(null));
        }

        [Test]
        public void EveryKitJsonIsInResources()
        {
            foreach (var path in new[]
            {
                ResourcePaths.TuningPath,
                ResourcePaths.PathsPath,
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
        public void DisposingTwiceIsHarmless()
        {
            var controls = Controls.Load(Resources.Load<TextAsset>(ResourcePaths.InputActionsPath).text);
            controls.Enable();

            controls.Dispose();

            Assert.DoesNotThrow(() => controls.Dispose());
            Assert.DoesNotThrow(() => controls.Enable(), "a disposed map is not turned on again");
        }
    }
}
