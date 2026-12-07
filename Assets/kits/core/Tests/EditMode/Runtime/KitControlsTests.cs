using System;
using NUnit.Framework;
using UnityEngine.InputSystem;
using Object = UnityEngine.Object;

namespace GameKit.Runtime.Tests
{
    public sealed class KitControlsTests
    {
        private const string MapName = "Play";

        private const string Json =
            "{ \"name\": \"Kit\", \"maps\": [ "
            + "{ \"name\": \"Menu\", \"actions\": [ { \"name\": \"Back\", \"type\": \"Button\" } ], \"bindings\": [] }, "
            + "{ \"name\": \"Play\", \"actions\": [ "
            + "{ \"name\": \"Move\", \"type\": \"Value\", \"expectedControlType\": \"Vector2\" }, "
            + "{ \"name\": \"Jump\", \"type\": \"Button\" }, "
            + "{ \"name\": \"Taunt\", \"type\": \"Button\" } ], "
            + "\"bindings\": [ { \"path\": \"<Keyboard>/space\", \"action\": \"Jump\" } ] } ] }";

        private static readonly string[] _names = { "Move", "Jump" };

        private KitControls _controls;
        private InputActionAsset _asset;

        [TearDown]
        public void TearDown()
        {
            _controls?.Dispose();
            _controls = null;
            if (_asset != null)
            {
                Object.DestroyImmediate(_asset);
                _asset = null;
            }
        }

        [Test]
        public void LoadFindsTheMapAndTheActions()
        {
            _controls = KitControls.Load(Json, MapName, _names);

            Assert.That(_controls.MapName, Is.EqualTo(MapName));
            Assert.That(_controls.Map.name, Is.EqualTo(MapName));
            Assert.That(_controls.ActionNames, Is.EqualTo(_names));
            Assert.That(_controls.Actions.name, Is.EqualTo("Kit"));
            Assert.That(_controls.Find("Jump").name, Is.EqualTo("Jump"));
            Assert.That(_controls["Move"].name, Is.EqualTo("Move"));
            Assert.That(_controls.Find("Jump").actionMap, Is.SameAs(_controls.Map));
        }

        [Test]
        public void AnActionOutsideTheListCanStillBeFound()
        {
            _controls = KitControls.Load(Json, MapName, _names);

            Assert.That(_controls.Find("Taunt").name, Is.EqualTo("Taunt"));
        }

        [Test]
        public void AnActionOfAnotherMapIsNotFound()
        {
            _controls = KitControls.Load(Json, MapName, _names);

            Assert.Throws<ArgumentException>(() => _controls.Find("Back"));
            Assert.Throws<ArgumentException>(() => _controls.Find(""));
        }

        [Test]
        public void TheNamesAreCopied()
        {
            var names = new[] { "Move", "Jump" };
            _controls = KitControls.Load(Json, MapName, names);
            names[0] = "Changed";

            Assert.That(_controls.ActionNames[0], Is.EqualTo("Move"));
        }

        [Test]
        public void AMissingMapIsRefused()
        {
            var error = Assert.Throws<ArgumentException>(() => KitControls.Load(Json, "Drive", _names));

            Assert.That(error.Message, Does.StartWith("the input actions have no map 'Drive'"));
            Assert.That(error.ParamName, Is.EqualTo("actions"));
        }

        [Test]
        public void AMissingActionIsRefused()
        {
            var error = Assert.Throws<ArgumentException>(() => KitControls.Load(Json, MapName, new[] { "Move", "Dash" }));

            Assert.That(error.Message, Does.StartWith("the map 'Play' has no action 'Dash'"));
        }

        [Test]
        public void BrokenJsonIsAFormatException()
        {
            Assert.Throws<FormatException>(() => KitControls.Load("not json", MapName, _names));
            Assert.Throws<ArgumentNullException>(() => KitControls.Load(null, MapName, _names));
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase(" ")]
        public void AnEmptyMapNameIsRefused(string mapName)
        {
            _asset = InputActionsJson.Parse(Json);

            var error = Assert.Throws<ArgumentException>(() => new KitControls(_asset, mapName, _names));
            Assert.That(error.ParamName, Is.EqualTo("mapName"));
        }

        [Test]
        public void EmptyOrMissingActionNamesAreRefused()
        {
            _asset = InputActionsJson.Parse(Json);

            Assert.Throws<ArgumentNullException>(() => new KitControls(_asset, MapName, null));
            Assert.Throws<ArgumentException>(() => new KitControls(_asset, MapName, new[] { "Move", "" }));
            Assert.Throws<ArgumentNullException>(() => new KitControls(null, MapName, _names));
        }

        [Test]
        public void AnEmptyListOfNamesOnlyNeedsTheMap()
        {
            _controls = KitControls.Load(Json, MapName, Array.Empty<string>());

            Assert.That(_controls.ActionNames, Is.Empty);
        }

        [Test]
        public void EnableAndDisableTurnTheMapOnAndOff()
        {
            _controls = KitControls.Load(Json, MapName, _names);
            Assert.That(_controls.IsEnabled, Is.False);

            _controls.Enable();
            Assert.That(_controls.IsEnabled, Is.True);
            Assert.That(_controls.Map.enabled, Is.True);
            Assert.That(_controls.Actions.FindActionMap("Menu", true).enabled, Is.False, "only the kit's map is enabled");

            _controls.Disable();
            Assert.That(_controls.IsEnabled, Is.False);
        }

        [Test]
        public void DisposeDisablesAndDestroysTheActions()
        {
            _controls = KitControls.Load(Json, MapName, _names);
            var actions = _controls.Actions;
            _controls.Enable();

            _controls.Dispose();

            Assert.That(_controls.IsDisposed, Is.True);
            Assert.That(_controls.IsEnabled, Is.False);
            Assert.That(actions == null, Is.True);
        }

        [Test]
        public void AfterDisposeNothingTurnsTheMapBackOn()
        {
            _controls = KitControls.Load(Json, MapName, _names);
            _controls.Dispose();

            Assert.DoesNotThrow(() => _controls.Enable());
            Assert.DoesNotThrow(() => _controls.Disable());
            Assert.DoesNotThrow(() => _controls.Dispose());
            Assert.That(_controls.IsEnabled, Is.False);
        }

        [Test]
        public void TheGivenAssetIsKeptAsIs()
        {
            _asset = InputActionsJson.Parse(Json);

            _controls = new KitControls(_asset, MapName, _names);

            Assert.That(_controls.Actions, Is.SameAs(_asset));
        }
    }
}
