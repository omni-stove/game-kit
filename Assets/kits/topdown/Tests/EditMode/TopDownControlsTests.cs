using System;
using NUnit.Framework;
using TopDown.Runtime;
using UnityEngine;

namespace TopDown.Tests
{
    public sealed class TopDownControlsTests
    {
        [Test]
        public void TheKitInputActionsHaveEveryAction()
        {
            var json = Resources.Load<TextAsset>(TopDownResources.InputActionsPath);
            Assert.That(json, Is.Not.Null, "Resources/" + TopDownResources.InputActionsPath + ".json");

            using (var controls = TopDownControls.Load(json.text))
            {
                foreach (var name in TopDownControls.ActionNames)
                {
                    Assert.That(controls.Actions.FindAction(TopDownControls.MapName + "/" + name, false), Is.Not.Null, name);
                }

                Assert.That(controls.Read().Move, Is.EqualTo(System.Numerics.Vector2.Zero), "nothing is pressed while the map is off");
            }
        }

        [Test]
        public void RefusesInputActionsItCannotUse()
        {
            Assert.Throws<FormatException>(() => TopDownControls.Load("{ not json"));
            Assert.Throws<ArgumentException>(() => TopDownControls.Load("{ \"name\": \"Empty\", \"maps\": [] }"));
            Assert.Throws<ArgumentNullException>(() => TopDownControls.Load(null));
        }

        [Test]
        public void EveryKitJsonIsInResources()
        {
            foreach (var path in new[]
            {
                TopDownResources.TuningPath,
                TopDownResources.StaminaPath,
                TopDownResources.EnemiesPath,
                TopDownResources.BehaviorsPath,
                TopDownResources.RoomsPath,
                TopDownResources.InputActionsPath,
            })
            {
                Assert.That(Resources.Load<TextAsset>(path), Is.Not.Null, path);
            }
        }
    }
}
