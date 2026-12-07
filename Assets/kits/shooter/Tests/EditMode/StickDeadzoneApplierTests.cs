using System;
using System.Collections.Generic;
using GameKit.Core;
using GameKit.Runtime;
using NUnit.Framework;
using Shooter.Core;
using Shooter.Runtime;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Shooter.Tests.EditMode
{
    // core の StickDeadzoneApplier が shooter のアクションとキー設定 (PlayerBindings) の上書きを壊さないことを見る。
    // プロジェクト全体のアクションと本物の設定を壊さないよう、アセットは写しを使い、キーはテストごとに変える。
    public sealed class StickDeadzoneApplierTests
    {
        private static readonly RebindSlot ReloadKey = new RebindSlot("Reload", InputDeviceKind.KeyboardMouse);
        private static readonly RebindSlot ReloadPad = new RebindSlot("Reload", InputDeviceKind.Gamepad);

        private readonly List<InputActionAsset> _assets = new List<InputActionAsset>();
        private InputBindingOverridesStore _store;

        [SetUp]
        public void SetUp()
        {
            _store = new InputBindingOverridesStore("Shooter.Tests.StickDeadzoneApplier." + Guid.NewGuid().ToString("N"));
        }

        [TearDown]
        public void TearDown()
        {
            PlayerPrefs.DeleteKey(_store.Key);
            PlayerPrefs.Save();
            foreach (var asset in _assets)
            {
                ProjectActionsClone.Destroy(asset);
            }

            _assets.Clear();
        }

        [Test]
        public void ApplyPutsTheProcessorOnBothSticksOfTheProjectActionsOnly()
        {
            var asset = NewAsset();

            var changed = StickDeadzoneApplier.Apply(asset, 0.25f);

            Assert.That(changed, Is.GreaterThanOrEqualTo(2));
            Assert.That(LeftStick(asset).overrideProcessors, Is.EqualTo("stickDeadzone(min=0.25)"));
            Assert.That(RightStick(asset).overrideProcessors, Is.EqualTo("stickDeadzone(min=0.25)"));

            foreach (var map in asset.actionMaps)
            {
                foreach (var binding in map.bindings)
                {
                    if (!StickDeadzoneApplier.IsStickBinding(binding))
                    {
                        Assert.That(binding.overrideProcessors, Is.Null, $"{binding.action} {binding.path} is not a stick");
                    }
                }
            }
        }

        [Test]
        public void ApplyKeepsTheRebindsAndTheStickOverrides()
        {
            var bindings = new PlayerBindings(NewAsset());
            bindings.ApplyOverride(ReloadKey, "<Keyboard>/f");
            bindings.ApplyOverride(ReloadPad, "<Gamepad>/buttonNorth");
            var move = bindings.Asset.FindAction(InputActionPaths.Move);
            var stickIndex = IndexOf(move, StickDeadzoneApplier.LeftStickPath);
            move.ApplyBindingOverride(stickIndex, new InputBinding { overridePath = StickDeadzoneApplier.LeftStickPath, overrideInteractions = "press" });

            StickDeadzoneApplier.Apply(bindings.Asset, 0.3f);

            Assert.That(bindings.PathOf(ReloadKey), Is.EqualTo("<Keyboard>/f"));
            Assert.That(bindings.PathOf(ReloadPad), Is.EqualTo("<Gamepad>/buttonNorth"));
            var stick = move.bindings[stickIndex];
            Assert.That(stick.overridePath, Is.EqualTo(StickDeadzoneApplier.LeftStickPath));
            Assert.That(stick.overrideInteractions, Is.EqualTo("press"));
            Assert.That(stick.overrideProcessors, Is.EqualTo("stickDeadzone(min=0.3)"));
        }

        [Test]
        public void RebindingAfterApplyKeepsTheDeadzone()
        {
            var bindings = new PlayerBindings(NewAsset());
            StickDeadzoneApplier.Apply(bindings.Asset, 0.3f);

            bindings.ApplyOverride(ReloadKey, "<Keyboard>/f");

            Assert.That(LeftStick(bindings.Asset).overrideProcessors, Is.EqualTo("stickDeadzone(min=0.3)"));
            Assert.That(RightStick(bindings.Asset).overrideProcessors, Is.EqualTo("stickDeadzone(min=0.3)"));
            Assert.That(bindings.PathOf(ReloadKey), Is.EqualTo("<Keyboard>/f"));
        }

        [Test]
        public void ApplyingAfterLoadingSavedRebindsKeepsBoth()
        {
            var saved = new PlayerBindings(NewAsset());
            saved.ApplyOverride(ReloadKey, "<Keyboard>/f");
            _store.Save(saved.Asset);

            // 起動し直したときと同じく、デッドゾーンを付けたあとで保存した上書きを読み込み、読み直しで外れた processor を付け直す。
            var restarted = new PlayerBindings(NewAsset());
            StickDeadzoneApplier.Apply(restarted.Asset, 0.2f);
            Assert.That(_store.Load(restarted.Asset), Is.True);
            Assert.That(LeftStick(restarted.Asset).overrideProcessors, Is.Null, "loading replaces every override");

            StickDeadzoneApplier.Apply(restarted.Asset, 0.2f);

            Assert.That(restarted.PathOf(ReloadKey), Is.EqualTo("<Keyboard>/f"));
            Assert.That(LeftStick(restarted.Asset).overrideProcessors, Is.EqualTo("stickDeadzone(min=0.2)"));
            Assert.That(RightStick(restarted.Asset).overrideProcessors, Is.EqualTo("stickDeadzone(min=0.2)"));
        }

        [Test]
        public void ApplyingReplacesAStaleDeadzoneThatWasSavedWithTheRebinds()
        {
            var saved = new PlayerBindings(NewAsset());
            saved.ApplyOverride(ReloadKey, "<Keyboard>/f");
            StickDeadzoneApplier.Apply(saved.Asset, 0.1f);
            _store.Save(saved.Asset);

            var restarted = new PlayerBindings(NewAsset());
            _store.Load(restarted.Asset);
            StickDeadzoneApplier.Apply(restarted.Asset, 0.35f);

            Assert.That(restarted.PathOf(ReloadKey), Is.EqualTo("<Keyboard>/f"));
            Assert.That(LeftStick(restarted.Asset).overrideProcessors, Is.EqualTo("stickDeadzone(min=0.35)"));
        }

        [Test]
        public void RemoveKeepsTheRebinds()
        {
            var bindings = new PlayerBindings(NewAsset());
            bindings.ApplyOverride(ReloadKey, "<Keyboard>/f");
            StickDeadzoneApplier.Apply(bindings.Asset, 0.3f);

            StickDeadzoneApplier.Remove(bindings.Asset);

            Assert.That(LeftStick(bindings.Asset).overrideProcessors, Is.Null);
            Assert.That(bindings.PathOf(ReloadKey), Is.EqualTo("<Keyboard>/f"));
        }

        [Test]
        public void SavingAfterRemovingWithoutRebindsDeletesTheKey()
        {
            var asset = NewAsset();
            StickDeadzoneApplier.Apply(asset, 0.3f);
            StickDeadzoneApplier.Remove(asset);

            _store.Save(asset);

            Assert.That(_store.HasSaved, Is.False);
        }

        private InputActionAsset NewAsset()
        {
            var asset = ProjectActionsClone.Create();
            _assets.Add(asset);
            return asset;
        }

        private static InputBinding LeftStick(InputActionAsset asset)
        {
            var move = asset.FindAction(InputActionPaths.Move);
            return move.bindings[IndexOf(move, StickDeadzoneApplier.LeftStickPath)];
        }

        private static InputBinding RightStick(InputActionAsset asset)
        {
            var look = asset.FindAction(InputActionPaths.Look);
            return look.bindings[IndexOf(look, StickDeadzoneApplier.RightStickPath)];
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
