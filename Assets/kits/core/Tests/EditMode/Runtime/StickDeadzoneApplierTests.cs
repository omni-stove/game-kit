using System;
using System.Collections.Generic;
using GameKit.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using Object = UnityEngine.Object;

namespace GameKit.Runtime.Tests
{
    public sealed class StickDeadzoneApplierTests
    {
        private readonly List<Object> _created = new List<Object>();

        [TearDown]
        public void TearDown()
        {
            for (var i = _created.Count - 1; i >= 0; i--)
            {
                if (_created[i] != null)
                {
                    Object.DestroyImmediate(_created[i]);
                }
            }

            _created.Clear();
        }

        [TestCase(null, 0.2f, "stickDeadzone(min=0.2)")]
        [TestCase("", 0.125f, "stickDeadzone(min=0.125)")]
        [TestCase(null, 0.5f, "stickDeadzone(min=0.5)")]
        [TestCase(null, 0.001f, "stickDeadzone(min=0.001)")]
        [TestCase(null, 0f, "stickDeadzone(min=0.0001)")]
        [TestCase("invertVector2", 0.3f, "stickDeadzone(min=0.3),invertVector2")]
        [TestCase("invertVector2, stickDeadzone(min=0.1,max=0.9) ,scaleVector2(x=2,y=3)", 0.3f, "stickDeadzone(min=0.3,max=0.9),invertVector2,scaleVector2(x=2,y=3)")]
        [TestCase("StickDeadzone", 0.4f, "stickDeadzone(min=0.4)")]
        [TestCase("stickDeadzone(max=0.85)", 0f, "stickDeadzone(min=0.0001,max=0.85)")]
        [TestCase("stickDeadzone( MAX = 0.8 , min=0.2)", 0.25f, "stickDeadzone(min=0.25,max=0.8)")]
        [TestCase("stickDeadzone(min=0.1,max=0.9)", 0.9f, "stickDeadzone(min=0.9)")]
        [TestCase("stickDeadzone(min=0.1,max=0)", 0.2f, "stickDeadzone(min=0.2)")]
        [TestCase("stickDeadzone(min=0.1,max=abc)", 0.2f, "stickDeadzone(min=0.2)")]
        public void ProcessorsPutTheDeadzoneFirstAndReplaceAnEarlierOne(string baseProcessors, float deadzone, string expected)
        {
            Assert.That(StickDeadzoneApplier.ProcessorsFor(baseProcessors, deadzone), Is.EqualTo(expected));
        }

        [Test]
        public void ProcessorsRejectAnOutOfRangeDeadzone()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => StickDeadzoneApplier.ProcessorsFor(null, -0.01f));
            Assert.Throws<ArgumentOutOfRangeException>(() => StickDeadzoneApplier.ProcessorsFor(null, 1f));
            Assert.Throws<ArgumentOutOfRangeException>(() => StickDeadzoneApplier.ProcessorsFor(null, float.NaN));
        }

        [Test]
        public void OnlyTheTwoGamepadSticksAreStickBindings()
        {
            Assert.That(StickDeadzoneApplier.IsStickBinding(new InputBinding("<Gamepad>/leftStick")), Is.True);
            Assert.That(StickDeadzoneApplier.IsStickBinding(new InputBinding("<gamepad>/RIGHTSTICK")), Is.True);
            Assert.That(StickDeadzoneApplier.IsStickBinding(new InputBinding("<Gamepad>/buttonSouth")), Is.False);
            Assert.That(StickDeadzoneApplier.IsStickBinding(new InputBinding("<Keyboard>/w")), Is.False);
            Assert.That(StickDeadzoneApplier.IsStickBinding(new InputBinding("<Gamepad>/leftStick") { isComposite = true }), Is.False);
        }

        [Test]
        public void ApplyPutsTheProcessorOnBothSticksOnly()
        {
            var asset = NewAsset();

            var changed = StickDeadzoneApplier.Apply(asset, 0.25f);

            Assert.That(changed, Is.EqualTo(2));
            Assert.That(Binding(asset, "Move", StickDeadzoneApplier.LeftStickPath).overrideProcessors, Is.EqualTo("stickDeadzone(min=0.25)"));
            Assert.That(Binding(asset, "Look", StickDeadzoneApplier.RightStickPath).overrideProcessors, Is.EqualTo("stickDeadzone(min=0.25)"));
            Assert.That(Binding(asset, "Move", StickDeadzoneApplier.LeftStickPath).effectiveProcessors, Is.EqualTo("stickDeadzone(min=0.25)"));
            Assert.That(Binding(asset, "Move", StickDeadzoneApplier.LeftStickPath).overridePath, Is.Null, "the stick keeps its own path");
            Assert.That(Binding(asset, "Jump", "<Gamepad>/buttonSouth").overrideProcessors, Is.Null);
            Assert.That(Binding(asset, "Look", "<Mouse>/delta").overrideProcessors, Is.Null);
        }

        [Test]
        public void ApplyKeepsTheProcessorsAlreadyOnTheStick()
        {
            var asset = NewAsset();

            StickDeadzoneApplier.Apply(asset, 0.3f);

            Assert.That(Binding(asset, "Look", StickDeadzoneApplier.RightStickPath).effectiveProcessors, Is.EqualTo("stickDeadzone(min=0.3),invertVector2(invertX=false)"));
        }

        [Test]
        public void ApplyingTheSameDeadzoneAgainChangesNothing()
        {
            var asset = NewAsset();
            StickDeadzoneApplier.Apply(asset, 0.25f);

            Assert.That(StickDeadzoneApplier.Apply(asset, 0.25f), Is.EqualTo(0));
        }

        [Test]
        public void ApplyingANewDeadzoneReplacesTheOldOne()
        {
            var asset = NewAsset();
            StickDeadzoneApplier.Apply(asset, 0.1f);

            Assert.That(StickDeadzoneApplier.Apply(asset, 0.4f), Is.EqualTo(2));
            Assert.That(Binding(asset, "Move", StickDeadzoneApplier.LeftStickPath).overrideProcessors, Is.EqualTo("stickDeadzone(min=0.4)"));
        }

        [Test]
        public void ApplyKeepsARebindOfTheStick()
        {
            var asset = NewAsset();
            var move = asset.FindAction("Move");
            var index = IndexOf(move, StickDeadzoneApplier.LeftStickPath);
            move.ApplyBindingOverride(index, new InputBinding { overridePath = StickDeadzoneApplier.LeftStickPath, overrideInteractions = "press" });

            StickDeadzoneApplier.Apply(asset, 0.3f);

            var stick = move.bindings[index];
            Assert.That(stick.overridePath, Is.EqualTo(StickDeadzoneApplier.LeftStickPath));
            Assert.That(stick.overrideInteractions, Is.EqualTo("press"));
            Assert.That(stick.overrideProcessors, Is.EqualTo("stickDeadzone(min=0.3)"));
        }

        [Test]
        public void RemoveTakesOffOnlyTheProcessor()
        {
            var asset = NewAsset();
            var look = asset.FindAction("Look");
            var index = IndexOf(look, StickDeadzoneApplier.RightStickPath);
            look.ApplyBindingOverride(index, new InputBinding { overridePath = StickDeadzoneApplier.RightStickPath });
            StickDeadzoneApplier.Apply(asset, 0.3f);

            Assert.That(StickDeadzoneApplier.Remove(asset), Is.EqualTo(2));

            var left = Binding(asset, "Move", StickDeadzoneApplier.LeftStickPath);
            Assert.That(left.overrideProcessors, Is.Null);
            Assert.That(left.overridePath, Is.Null);
            Assert.That(look.bindings[index].overrideProcessors, Is.Null);
            Assert.That(look.bindings[index].overridePath, Is.EqualTo(StickDeadzoneApplier.RightStickPath), "the rebind stays");
            Assert.That(StickDeadzoneApplier.Remove(asset), Is.EqualTo(0));
        }

        [Test]
        public void RefreshAppliesTheSettingsDeadzoneToTheGivenActions()
        {
            var asset = NewAsset();
            var applier = NewApplier();
            applier.Actions = asset;

            applier.Refresh(ControlSettings.Default.WithStickDeadzone(300));

            Assert.That(applier.AppliedActions, Is.SameAs(asset));
            Assert.That(Binding(asset, "Move", StickDeadzoneApplier.LeftStickPath).overrideProcessors, Is.EqualTo("stickDeadzone(min=0.3)"));

            applier.Refresh(ControlSettings.Default.WithStickDeadzone(0));

            Assert.That(Binding(asset, "Look", StickDeadzoneApplier.RightStickPath).overrideProcessors, Does.StartWith("stickDeadzone(min=0.0001)"));
        }

        [Test]
        public void TheDefaultSettingMatchesTheInputSystemDefault()
        {
            var asset = NewAsset();
            var applier = NewApplier();
            applier.Actions = asset;

            applier.Refresh(ControlSettings.Default);

            Assert.That(Binding(asset, "Move", StickDeadzoneApplier.LeftStickPath).overrideProcessors, Is.EqualTo("stickDeadzone(min=0.125)"));
        }

        [Test]
        public void RefreshingWithOtherActionsLeavesTheFirstOnesAlone()
        {
            var first = NewAsset();
            var second = NewAsset();
            var applier = NewApplier();
            applier.Actions = first;
            applier.Refresh(ControlSettings.Default.WithStickDeadzone(300));

            applier.Actions = second;
            applier.Refresh(ControlSettings.Default.WithStickDeadzone(300));

            Assert.That(applier.AppliedActions, Is.SameAs(second));
            Assert.That(Binding(first, "Move", StickDeadzoneApplier.LeftStickPath).overrideProcessors, Is.Null);
            Assert.That(Binding(second, "Move", StickDeadzoneApplier.LeftStickPath).overrideProcessors, Is.EqualTo("stickDeadzone(min=0.3)"));
        }

        [Test]
        public void RejectsInvalidArguments()
        {
            Assert.Throws<ArgumentNullException>(() => StickDeadzoneApplier.Apply(null, 0.1f));
            Assert.Throws<ArgumentNullException>(() => StickDeadzoneApplier.Remove(null));
            Assert.Throws<ArgumentOutOfRangeException>(() => StickDeadzoneApplier.Apply(NewAsset(), 1.5f));
            Assert.Throws<ArgumentNullException>(() => NewApplier().Refresh(null));
        }

        [Test]
        public void AnOutOfRangeDeadzoneLeavesEveryBindingAlone()
        {
            var asset = NewAsset();

            Assert.Throws<ArgumentOutOfRangeException>(() => StickDeadzoneApplier.Apply(asset, -1f));

            Assert.That(Binding(asset, "Move", StickDeadzoneApplier.LeftStickPath).overrideProcessors, Is.Null);
            Assert.That(Binding(asset, "Look", StickDeadzoneApplier.RightStickPath).overrideProcessors, Is.Null);
        }

        [Test]
        public void TheLogsKeepTheInputTagOfTheShooterKit()
        {
            Assert.That(StickDeadzoneLog.LogTag, Is.EqualTo("[Input]"));
            Assert.That(StickDeadzoneLog.Applied("Actions", 0.25f, 2), Is.EqualTo("[Input] stick deadzone 0.25 on 2 bindings of 'Actions'"));
            Assert.That(StickDeadzoneLog.Removed("Actions", 2), Is.EqualTo("[Input] removed the stick deadzone from 2 bindings of 'Actions'"));
        }

        private InputActionAsset NewAsset()
        {
            var asset = ScriptableObject.CreateInstance<InputActionAsset>();
            asset.name = "StickDeadzoneApplierTests";
            _created.Add(asset);
            var map = asset.AddActionMap("Player");
            var move = map.AddAction("Move", InputActionType.Value);
            move.AddBinding(StickDeadzoneApplier.LeftStickPath);
            move.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/w")
                .With("Down", "<Keyboard>/s")
                .With("Left", "<Keyboard>/a")
                .With("Right", "<Keyboard>/d");
            var look = map.AddAction("Look", InputActionType.Value);
            look.AddBinding(StickDeadzoneApplier.RightStickPath, processors: "invertVector2(invertX=false)");
            look.AddBinding("<Mouse>/delta");
            var jump = map.AddAction("Jump", InputActionType.Button);
            jump.AddBinding("<Gamepad>/buttonSouth");
            return asset;
        }

        private StickDeadzoneApplier NewApplier()
        {
            var go = new GameObject("StickDeadzoneApplierTests");
            _created.Add(go);
            return go.AddComponent<StickDeadzoneApplier>();
        }

        private static InputBinding Binding(InputActionAsset asset, string action, string path)
        {
            var found = asset.FindAction(action);
            return found.bindings[IndexOf(found, path)];
        }

        private static int IndexOf(InputAction action, string path)
        {
            var bindings = action.bindings;
            for (var i = 0; i < bindings.Count; i++)
            {
                if (string.Equals(bindings[i].path, path, StringComparison.OrdinalIgnoreCase))
                {
                    return i;
                }
            }

            Assert.Fail($"{action.name} has no binding for {path}");
            return -1;
        }
    }
}
