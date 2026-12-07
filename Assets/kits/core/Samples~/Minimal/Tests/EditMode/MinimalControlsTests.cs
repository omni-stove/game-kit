using System;
using System.Linq;
using GameKit.Core;
using GameKit.Runtime;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;

namespace GameKit.Samples.Minimal.Tests
{
    public sealed class MinimalControlsTests
    {
        private string _key;
        private MinimalControls _controls;

        [SetUp]
        public void SetUp()
        {
            _key = "GameKit.Minimal.Tests.Bindings." + Guid.NewGuid().ToString("N");
        }

        [TearDown]
        public void TearDown()
        {
            _controls?.Dispose();
            _controls = null;
            PlayerPrefs.DeleteKey(_key);
            PlayerPrefs.Save();
        }

        [Test]
        public void TheSampleInputActionsHaveEveryActionTheSampleReads()
        {
            _controls = MinimalControls.Load(SampleJson(), _key);

            foreach (var name in MinimalControls.ActionNames)
            {
                Assert.That(_controls.Actions.FindAction(MinimalControls.MapName + "/" + name, false), Is.Not.Null, name);
            }

            Assert.That(_controls.Move.expectedControlType, Is.EqualTo("Vector2"));
            var attack = _controls.Attack;
            var index = MinimalControls.KeyboardBindingIndex(attack);
            Assert.That(attack.bindings[index].path, Is.EqualTo("<Keyboard>/j"));
            Assert.That(_controls.DisplayOf(attack), Is.Not.Empty);
            Assert.That(_controls.DisplayOf(_controls.Move), Is.Not.Empty);
            Assert.That(_controls.Store.HasSaved, Is.False);
        }

        [Test]
        public void EveryBindingHasAFixedIdSoSavedOverridesFindItAgain()
        {
            var first = MinimalControls.Parse(SampleJson());
            var second = MinimalControls.Parse(SampleJson());
            try
            {
                var firstMap = first.FindActionMap(MinimalControls.MapName, true);
                var secondMap = second.FindActionMap(MinimalControls.MapName, true);
                Assert.That(secondMap.bindings.Count, Is.EqualTo(firstMap.bindings.Count));
                for (var i = 0; i < firstMap.bindings.Count; i++)
                {
                    Assert.That(firstMap.bindings[i].id, Is.Not.EqualTo(Guid.Empty));
                    Assert.That(secondMap.bindings[i].id, Is.EqualTo(firstMap.bindings[i].id));
                }
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(first);
                UnityEngine.Object.DestroyImmediate(second);
            }
        }

        [Test]
        public void ASavedOverrideIsReadOnTheNextStartAndResetGoesBackToTheDefault()
        {
            _controls = MinimalControls.Load(SampleJson(), _key);
            var index = MinimalControls.KeyboardBindingIndex(_controls.Attack);
            _controls.Attack.ApplyBindingOverride(index, "<Keyboard>/k");
            _controls.Store.Save(_controls.Actions);
            _controls.Dispose();

            _controls = MinimalControls.Load(SampleJson(), _key);

            Assert.That(_controls.Store.HasSaved, Is.True);
            Assert.That(_controls.Attack.bindings[index].effectivePath, Is.EqualTo("<Keyboard>/k"));

            _controls.RestoreDefaultBindings();

            Assert.That(_controls.Attack.bindings[index].effectivePath, Is.EqualTo("<Keyboard>/j"));
            Assert.That(_controls.Store.HasSaved, Is.False);
            Assert.That(PlayerPrefs.HasKey(_key), Is.False);
        }

        [Test]
        public void MuteHasAKeyAndAGamepadButton()
        {
            _controls = MinimalControls.Load(SampleJson(), _key);

            var mute = _controls.Mute;
            Assert.That(mute.bindings[MinimalControls.KeyboardBindingIndex(mute)].path, Is.EqualTo("<Keyboard>/m"));
            Assert.That(_controls.DisplayOf(mute, InputDeviceKind.KeyboardMouse), Is.Not.Empty);
            Assert.That(_controls.DisplayOf(mute, InputDeviceKind.Gamepad), Is.Not.Empty);
            Assert.That(_controls.DisplayOf(_controls.Rebind, InputDeviceKind.Gamepad), Is.Empty, "rebinding is keyboard only");
            Assert.That(MinimalControls.GroupOf(InputDeviceKind.Gamepad), Is.EqualTo(MinimalControls.GamepadGroup));
            Assert.That(MinimalControls.GroupOf(InputDeviceKind.Touch), Is.EqualTo("Touch"));
            Assert.That(_controls.DisplayOf(mute, InputDeviceKind.Touch), Is.Empty, "the sample binds nothing to touch");
            Assert.Throws<ArgumentOutOfRangeException>(() => MinimalControls.GroupOf((InputDeviceKind)99));
        }

        [TestCase(MinimalControls.EquipAction, "<Keyboard>/e", "<Gamepad>/dpad/right")]
        [TestCase(MinimalControls.CraftAction, "<Keyboard>/f", "<Gamepad>/dpad/down")]
        [TestCase(MinimalControls.DestinationAction, "<Keyboard>/t", "<Gamepad>/dpad/left")]
        [TestCase(MinimalControls.TravelAction, "<Keyboard>/g", "<Gamepad>/leftShoulder")]
        public void TheGearAndTravelActionsHaveAKeyAndAPadButton(string name, string key, string pad)
        {
            _controls = MinimalControls.Load(SampleJson(), _key);

            var action = _controls.Actions.FindAction(MinimalControls.MapName + "/" + name, true);
            Assert.That(action.bindings[MinimalControls.KeyboardBindingIndex(action)].path, Is.EqualTo(key));
            Assert.That(action.bindings.Select(b => b.path), Has.Member(pad));
            Assert.That(_controls.DisplayOf(action, InputDeviceKind.KeyboardMouse), Is.Not.Empty);
            Assert.That(_controls.DisplayOf(action, InputDeviceKind.Gamepad), Is.Not.Empty);
        }

        [Test]
        public void ResettingTheBindingsSaysTheyChanged()
        {
            _controls = MinimalControls.Load(SampleJson(), _key);
            var changes = 0;
            _controls.BindingsChanged += () => changes++;

            _controls.RestoreDefaultBindings();

            Assert.That(changes, Is.EqualTo(1));
        }

        [Test]
        public void TheSampleKeepsItsOwnBindingsKey()
        {
            Assert.That(MinimalControls.DefaultBindingsKey, Is.Not.EqualTo(InputBindingOverridesStore.DefaultKey));
        }

        [Test]
        public void NothingIsReadWhileTheActionsAreOff()
        {
            _controls = MinimalControls.Load(SampleJson(), _key);

            var input = _controls.Read();

            Assert.That(input.Move, Is.EqualTo(System.Numerics.Vector2.Zero));
            Assert.That(input.Jump, Is.False);
            Assert.That(input.Attack, Is.False);
            Assert.That(_controls.IsRebinding, Is.False);
        }

        [Test]
        public void TheMapIsHeldByTheCoreControlsWhichAreEnabledAndDisposedWithIt()
        {
            _controls = MinimalControls.Load(SampleJson(), _key);
            var kit = _controls.Kit;

            Assert.That(kit.MapName, Is.EqualTo(MinimalControls.MapName));
            Assert.That(kit.ActionNames, Is.EqualTo(MinimalControls.ActionNames));
            Assert.That(kit.Actions, Is.SameAs(_controls.Actions));
            Assert.That(kit[MinimalControls.AttackAction], Is.SameAs(_controls.Attack));

            _controls.Enable();
            Assert.That(kit.IsEnabled, Is.True);
            _controls.Disable();
            Assert.That(kit.IsEnabled, Is.False);

            var actions = _controls.Actions;
            _controls.Dispose();
            Assert.That(kit.IsDisposed, Is.True);
            Assert.That(actions == null, Is.True, "the parsed actions are destroyed with the controls");
            _controls.Enable();
            Assert.That(kit.IsEnabled, Is.False);
        }

        [Test]
        public void RefusesActionsItCannotUse()
        {
            Assert.Throws<FormatException>(() => MinimalControls.Parse("not json"));
            Assert.Throws<ArgumentNullException>(() => MinimalControls.Parse(null));
            Assert.Throws<ArgumentException>(() => MinimalControls.Load(
                "{ \"name\": \"Other\", \"maps\": [ { \"name\": \"Other\", \"actions\": [], \"bindings\": [] } ] }", _key));
            Assert.Throws<ArgumentException>(() => MinimalControls.Load(
                "{ \"name\": \"Few\", \"maps\": [ { \"name\": \"Minimal\", \"actions\": [ { \"name\": \"Move\", \"type\": \"Value\" } ], \"bindings\": [] } ] }", _key));
            Assert.Throws<ArgumentNullException>(() => new MinimalControls(null, new InputBindingOverridesStore(_key)));
            Assert.Throws<ArgumentNullException>(() => MinimalControls.KeyboardBindingIndex(null));
        }

        private static string SampleJson()
        {
            var asset = Resources.Load<TextAsset>(MinimalResources.InputActionsPath);
            Assert.That(asset, Is.Not.Null, "Resources/" + MinimalResources.InputActionsPath + ".json");
            return asset.text;
        }
    }
}
