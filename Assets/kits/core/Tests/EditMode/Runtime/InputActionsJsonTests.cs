using System;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;

namespace GameKit.Runtime.Tests
{
    public sealed class InputActionsJsonTests
    {
        private const string ValidJson =
            "{ \"name\": \"Sample\", \"maps\": [ { \"name\": \"Play\", "
            + "\"actions\": [ { \"name\": \"Jump\", \"type\": \"Button\" } ], "
            + "\"bindings\": [ { \"path\": \"<Keyboard>/space\", \"action\": \"Jump\" } ] } ] }";

        private InputActionAsset _parsed;

        [TearDown]
        public void TearDown()
        {
            if (_parsed != null)
            {
                UnityEngine.Object.DestroyImmediate(_parsed);
                _parsed = null;
            }
        }

        [Test]
        public void ReadsTheMapsActionsAndBindingsOfValidJson()
        {
            _parsed = InputActionsJson.Parse(ValidJson);

            Assert.That(_parsed, Is.Not.Null);
            Assert.That(_parsed.name, Is.EqualTo("Sample"));
            var map = _parsed.FindActionMap("Play", false);
            Assert.That(map, Is.Not.Null);
            var jump = map.FindAction("Jump", false);
            Assert.That(jump, Is.Not.Null);
            Assert.That(jump.type, Is.EqualTo(InputActionType.Button));
            Assert.That(jump.bindings.Count, Is.EqualTo(1));
            Assert.That(jump.bindings[0].path, Is.EqualTo("<Keyboard>/space"));
        }

        [Test]
        public void RefusesNull()
        {
            var error = Assert.Throws<ArgumentNullException>(() => InputActionsJson.Parse(null));

            Assert.That(error.ParamName, Is.EqualTo("json"));
        }

        [Test]
        public void TurnsBrokenJsonIntoAFormatExceptionThatKeepsTheCause()
        {
            var error = Assert.Throws<FormatException>(() => InputActionsJson.Parse("not json"));

            Assert.That(error.Message, Does.StartWith("the input actions could not be read: "));
            Assert.That(error.InnerException, Is.Not.Null);
            Assert.That(error.Message, Does.EndWith(error.InnerException.Message));
        }
    }
}
