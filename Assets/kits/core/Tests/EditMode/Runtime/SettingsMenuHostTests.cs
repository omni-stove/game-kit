using System;
using System.Collections.Generic;
using System.Linq;
using GameKit.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using Object = UnityEngine.Object;

namespace GameKit.Runtime.Tests
{
    // ゲームの Input Actions と本物の設定に頼らないよう、アクションマップをテストの中で組み、テスト用の頭の文字列で保存する。
    public sealed class SettingsMenuHostTests
    {
        private const string MapName = "Hero";
        private const string PrefixA = "GameKit.Tests.SettingsMenuA";
        private const string PrefixB = "GameKit.Tests.SettingsMenuB";
        private const string ReboundPath = "<Keyboard>/g";

        private static readonly RebindSlot FireKey = new RebindSlot("Fire", InputDeviceKind.KeyboardMouse);

        private readonly List<GameObject> _objects = new List<GameObject>();
        private readonly List<SettingsMenuHost> _hosts = new List<SettingsMenuHost>();

        private float _timeScaleBefore;
        private IPauseState _pauseBefore;
        private VolumeSettings _volumeBefore;
        private AppliedControlSettingsOptions _controlOptionsBefore;
        private ControlSettings _controlsBefore;
        private InputActionAsset _asset;
        private InputAction _fire;
        private InputAction _walk;
        private InputAction _pause;
        private InputAction _use;
        private InputAction _navigate;
        private SettingsMenuSpec _spec;

        [SetUp]
        public void SetUp()
        {
            _timeScaleBefore = Time.timeScale;
            _pauseBefore = TimeScaleArbiter.Pause;
            _volumeBefore = AppliedVolumeSettings.Current;
            _controlOptionsBefore = AppliedControlSettings.Options;
            _controlsBefore = AppliedControlSettings.Current;
            DeleteSaved();

            _asset = ScriptableObject.CreateInstance<InputActionAsset>();
            _asset.name = "SettingsMenuHostTestActions";
            _asset.AddControlScheme(PlayerBindings.KeyboardMouseGroup);
            _asset.AddControlScheme(PlayerBindings.GamepadGroup);
            var hero = _asset.AddActionMap(MapName);
            _fire = hero.AddAction("Fire", InputActionType.Button);
            _fire.AddBinding("<Keyboard>/f", groups: PlayerBindings.KeyboardMouseGroup);
            _fire.AddBinding("<Gamepad>/rightTrigger", groups: PlayerBindings.GamepadGroup);
            _walk = hero.AddAction("Walk", InputActionType.Value);
            _walk.AddBinding("<Gamepad>/leftStick", groups: PlayerBindings.GamepadGroup);
            _pause = hero.AddAction("Pause", InputActionType.Button);
            _pause.AddBinding("<Keyboard>/escape", groups: PlayerBindings.KeyboardMouseGroup);
            _use = hero.AddAction("Use", InputActionType.Button);
            _use.AddBinding("<Keyboard>/e", groups: PlayerBindings.KeyboardMouseGroup);
            var ui = _asset.AddActionMap("Menu");
            _navigate = ui.AddAction("Navigate", InputActionType.Value);
            _navigate.AddBinding("<Gamepad>/dpad", groups: PlayerBindings.GamepadGroup);

            _fire.Enable();
            _walk.Enable();
            _pause.Enable();
            _navigate.Enable();

            _spec = new SettingsMenuSpec(keepEnabled: new[] { MapName + "/Pause" });
        }

        [TearDown]
        public void TearDown()
        {
            foreach (var host in _hosts)
            {
                if (host != null)
                {
                    host.Close();
                }
            }

            foreach (var go in _objects)
            {
                if (go != null)
                {
                    Object.DestroyImmediate(go);
                }
            }

            _objects.Clear();
            _hosts.Clear();
            Object.DestroyImmediate(_asset);
            DeleteSaved();
            TimeScaleArbiter.Pause = _pauseBefore;
            Time.timeScale = _timeScaleBefore;
            AppliedVolumeSettings.Apply(_volumeBefore);
            AppliedControlSettings.Configure(_controlOptionsBefore);
            AppliedControlSettings.Apply(_controlsBefore);
        }

        [Test]
        public void OpeningStopsTimeAndGameInputAndClosingPutsBackWhatWasThereBefore()
        {
            var host = Create(PrefixA);
            Time.timeScale = 0.5f;
            TimeScaleArbiter.Pause = host;

            Assert.That(host.Open(), Is.True);

            Assert.That(host.IsOpen, Is.True);
            Assert.That(TimeScaleArbiter.IsPaused, Is.True);
            Assert.That(Time.timeScale, Is.EqualTo(PauseState.FrozenTimeScale));
            Assert.That(_fire.enabled, Is.False);
            Assert.That(_walk.enabled, Is.False);
            Assert.That(_pause.enabled, Is.True, "kept for closing the menu");
            Assert.That(_navigate.enabled, Is.True, "another map is left alone");
            Assert.That(host.State.SuspendedActions, Is.EquivalentTo(new[] { "Hero/Fire", "Hero/Walk" }));

            Assert.That(host.Close(), Is.True);

            Assert.That(host.IsOpen, Is.False);
            Assert.That(TimeScaleArbiter.IsPaused, Is.False);
            Assert.That(Time.timeScale, Is.EqualTo(0.5f));
            Assert.That(_fire.enabled, Is.True);
            Assert.That(_walk.enabled, Is.True);
            Assert.That(_pause.enabled, Is.True);
            Assert.That(_use.enabled, Is.False, "was not enabled before opening");
            Assert.That(host.WaitingForRelease, Is.Empty);
        }

        [Test]
        public void BackOnThePausePageClosesAndRestores()
        {
            var host = Create(PrefixA);
            var events = new List<string>();
            host.Opened += () => events.Add("opened");
            host.Closed += () => events.Add("closed");
            Time.timeScale = 1f;
            host.Open();

            Assert.That(host.Back(), Is.True);

            Assert.That(host.IsOpen, Is.False);
            Assert.That(host.Menu.IsOpen, Is.False);
            Assert.That(Time.timeScale, Is.EqualTo(1f));
            Assert.That(_fire.enabled, Is.True);
            Assert.That(events, Is.EqualTo(new[] { "opened", "closed" }));
        }

        [Test]
        public void ResumeClosesThroughTheMenu()
        {
            var host = Create(PrefixA);
            host.Open();
            Focus(host, "resume");

            Assert.That(host.Decide().Action, Is.EqualTo(SettingsMenuAction.Resumed));

            Assert.That(host.IsOpen, Is.False);
            Assert.That(_fire.enabled, Is.True);
        }

        [Test]
        public void AChangedValueTakesEffectAtOnceAndPageChangesAreAnnounced()
        {
            var host = Create(PrefixA);
            var pages = new List<string>();
            var values = new List<string>();
            host.PageChanged += (from, to) => pages.Add(from + "->" + to);
            host.ValueChanged += item => values.Add(item.Id);
            host.Open();
            Focus(host, "volume");
            host.Decide();
            Focus(host, "music");

            Assert.That(host.Adjust(-1), Is.True);

            Assert.That(AppliedVolumeSettings.Current.VolumePercent(VolumeChannel.Music), Is.EqualTo(VolumeSettings.VolumeRange.Max - SettingsMenuSpec.DefaultVolumeStep));
            Assert.That(pages, Is.EqualTo(new[] { "Pause->Volume" }));
            Assert.That(values, Is.EqualTo(new[] { "music" }));
            Assert.That(PlayerPrefs.HasKey(Keys(PrefixA).Volume), Is.False, "saved only when leaving the page");

            host.Back();

            Assert.That(PlayerPrefs.HasKey(Keys(PrefixA).Volume), Is.True);
        }

        [Test]
        public void SavedVolumeAndBindingsAreStillThereAfterReloading()
        {
            var host = Create(PrefixA, instantRebind: true);
            host.Open();
            Focus(host, "volume");
            host.Decide();
            Focus(host, "master");
            host.Adjust(-1);
            host.Adjust(-1);
            host.Back();
            Focus(host, "bindings");
            host.Decide();
            Focus(host, "binding.Fire.keyboardMouse");
            Assert.That(host.Decide().Action, Is.EqualTo(SettingsMenuAction.AwaitingBinding));
            host.Close();

            var keys = Keys(PrefixA);
            var expectedMaster = VolumeSettings.VolumeRange.Max - (2 * SettingsMenuSpec.DefaultVolumeStep);
            Assert.That(new VolumeSettingsStore(keys.Volume, VolumeSettings.Default).Load().VolumePercent(VolumeChannel.Master), Is.EqualTo(expectedMaster));
            Assert.That(new InputBindingOverridesStore(keys.Bindings).HasSaved, Is.True);

            _asset.RemoveAllBindingOverrides();
            AppliedVolumeSettings.Apply(VolumeSettings.Default);
            var reloaded = Create(PrefixA);

            Assert.That(reloaded.Menu.Volume.VolumePercent(VolumeChannel.Master), Is.EqualTo(expectedMaster));
            Assert.That(AppliedVolumeSettings.Current.VolumePercent(VolumeChannel.Master), Is.EqualTo(expectedMaster));
            Assert.That(_fire.bindings[0].effectivePath, Is.EqualTo(ReboundPath));
        }

        [Test]
        public void TwoKitsWithDifferentPrefixesKeepTheirOwnSettings()
        {
            var a = Create(PrefixA, instantRebind: true);
            a.Open();
            Focus(a, "volume");
            a.Decide();
            Focus(a, "effects");
            a.Adjust(-1);
            a.Back();
            Focus(a, "bindings");
            a.Decide();
            Focus(a, "binding.Fire.keyboardMouse");
            a.Decide();
            a.Close();

            _asset.RemoveAllBindingOverrides();
            var b = Create(PrefixB);

            Assert.That(b.Menu.Volume.VolumePercent(VolumeChannel.Effects), Is.EqualTo(VolumeSettings.VolumeRange.Default));
            Assert.That(_fire.bindings[0].effectivePath, Is.EqualTo("<Keyboard>/f"));
            Assert.That(PlayerPrefs.HasKey(Keys(PrefixB).Volume), Is.False);
            Assert.That(PlayerPrefs.HasKey(Keys(PrefixB).Bindings), Is.False);

            b.Open();
            Focus(b, "volume");
            b.Decide();
            Focus(b, "music");
            b.Adjust(-1);
            b.Close();

            var savedA = new VolumeSettingsStore(Keys(PrefixA).Volume, VolumeSettings.Default).Load();
            var savedB = new VolumeSettingsStore(Keys(PrefixB).Volume, VolumeSettings.Default).Load();
            Assert.That(savedA.VolumePercent(VolumeChannel.Effects), Is.LessThan(VolumeSettings.VolumeRange.Default));
            Assert.That(savedA.VolumePercent(VolumeChannel.Music), Is.EqualTo(VolumeSettings.VolumeRange.Default));
            Assert.That(savedB.VolumePercent(VolumeChannel.Effects), Is.EqualTo(VolumeSettings.VolumeRange.Default));
            Assert.That(savedB.VolumePercent(VolumeChannel.Music), Is.LessThan(VolumeSettings.VolumeRange.Default));

            var againA = Create(PrefixA);
            Assert.That(againA.Menu.Volume.VolumePercent(VolumeChannel.Effects), Is.EqualTo(savedA.VolumePercent(VolumeChannel.Effects)));
            Assert.That(_fire.bindings[0].effectivePath, Is.EqualTo(ReboundPath));
        }

        [Test]
        public void TheKeysNeverFallBackToTheShooterDefaults()
        {
            var host = Create(PrefixA);

            Assert.That(host.Keys.Volume, Does.StartWith(PrefixA + "."));
            Assert.That(host.Keys.Controls, Is.Not.EqualTo(ControlSettingsStore.DefaultKey));
            Assert.That(host.Keys.Bindings, Is.Not.EqualTo(InputBindingOverridesStore.DefaultKey));
            Assert.Throws<ArgumentNullException>(() => new SettingsMenuHostOptions(null));
            Assert.Throws<ArgumentException>(() => new SettingsMenuHostOptions(string.Empty));
        }

        [Test]
        public void AnOverlappingBindingIsShownAsAConflict()
        {
            var host = Create(PrefixA, instantRebind: true, reboundPath: "<Keyboard>/e");
            host.Open();
            Focus(host, "bindings");
            host.Decide();
            Focus(host, "binding.Fire.keyboardMouse");

            host.Decide();

            var conflicts = host.Menu.ConflictsOf(FireKey);
            Assert.That(conflicts.Select(c => c.ActionName), Is.EqualTo(new[] { "Use" }));
            Assert.That(host.Menu.LastRebind.Conflicts.Select(c => c.ActionName), Is.EqualTo(new[] { "Use" }));
        }

        [Test]
        public void ResettingTheBindingsPageRemovesTheOverrides()
        {
            var host = Create(PrefixA, instantRebind: true);
            host.Open();
            Focus(host, "bindings");
            host.Decide();
            Focus(host, "binding.Fire.keyboardMouse");
            host.Decide();
            Focus(host, "reset");

            Assert.That(host.Decide().Action, Is.EqualTo(SettingsMenuAction.Reset));
            host.Back();

            Assert.That(_fire.bindings[0].effectivePath, Is.EqualTo("<Keyboard>/f"));
            Assert.That(new InputBindingOverridesStore(Keys(PrefixA).Bindings).HasSaved, Is.False);
        }

        [Test]
        public void TheAutoPauserOpensTheMenuWithItsState()
        {
            var host = Create(PrefixA);
            var pauserObject = new GameObject("SettingsMenuHostTests.AutoPauser");
            _objects.Add(pauserObject);
            var pauser = pauserObject.AddComponent<AutoPauser>();
            pauser.Use(AutoPauseSpec.Default);
            host.Use(pauser);
            Time.timeScale = 1f;

            Assert.That(pauser.OnFocusChanged(false), Is.True);

            Assert.That(host.IsOpen, Is.True);
            Assert.That(host.Menu.IsOpen, Is.True);
            Assert.That(_fire.enabled, Is.False);
            Assert.That(Time.timeScale, Is.EqualTo(PauseState.FrozenTimeScale));

            host.Close();

            Assert.That(Time.timeScale, Is.EqualTo(1f));
            Assert.That(_fire.enabled, Is.True);
        }

        [Test]
        public void OpeningBeforeConfigureIsRefused()
        {
            var go = new GameObject("SettingsMenuHostTests.Unconfigured");
            _objects.Add(go);
            var host = go.AddComponent<SettingsMenuHost>();
            UnityEngine.TestTools.LogAssert.Expect(LogType.Error, SettingsMenuLog.NotConfigured(nameof(SettingsMenuHost.Open)));

            Assert.That(host.Open(), Is.False);
            Assert.That(host.IsOpen, Is.False);
            Assert.That(host.Close(), Is.False);
        }

        private static SettingsMenuKeys Keys(string prefix)
        {
            return new SettingsMenuKeys(prefix);
        }

        private static void DeleteSaved()
        {
            foreach (var prefix in new[] { PrefixA, PrefixB })
            {
                var keys = Keys(prefix);
                PlayerPrefs.DeleteKey(keys.Volume);
                PlayerPrefs.DeleteKey(keys.Controls);
                PlayerPrefs.DeleteKey(keys.Bindings);
            }

            PlayerPrefs.Save();
        }

        private static void Focus(SettingsMenuHost host, string id)
        {
            var items = host.Menu.Items;
            for (var i = 0; i < items.Count; i++)
            {
                if (items[i].Id == id)
                {
                    host.Select(i);
                    Assert.That(host.Menu.FocusedItem.Id, Is.EqualTo(id));
                    return;
                }
            }

            Assert.Fail("no item '" + id + "' on the " + host.Menu.Page + " page");
        }

        private SettingsMenuHost Create(string prefix, bool instantRebind = false, string reboundPath = ReboundPath)
        {
            var go = new GameObject("SettingsMenuHostTests." + prefix);
            _objects.Add(go);
            var host = go.AddComponent<SettingsMenuHost>();
            _hosts.Add(host);
            host.Use(_spec);
            var bindingOptions = new PlayerBindingsOptions(MapName);
            var rebinds = instantRebind ? new InstantRebinds(new PlayerBindings(_asset, bindingOptions, KeySharingSpec.Default), reboundPath) : null;
            host.Configure(new SettingsMenuHostOptions(prefix, _asset, bindingOptions, rebinds: rebinds));
            return host;
        }

        // 本物の入力待ちは機器からの入力が要るので、待ち始めたらすぐに決めた経路へ割り当てを変えて終える。
        private sealed class InstantRebinds : ISettingsMenuBindings
        {
            private readonly PlayerBindings _inner;
            private readonly string _path;

            public InstantRebinds(PlayerBindings inner, string path)
            {
                _inner = inner;
                _path = path;
            }

            public IReadOnlyList<RebindSlot> RebindSlots => _inner.RebindSlots;

            public bool StartRebind(RebindSlot slot, Action<RebindResult> finished)
            {
                var previousOverride = _inner.OverridePathOf(slot);
                var previous = _inner.PathOf(slot);
                _inner.ApplyOverride(slot, _path);
                finished(new RebindResult(slot, true, previousOverride, previous, _inner.PathOf(slot), _inner.FindConflicts(slot)));
                return true;
            }

            public void CancelRebind()
            {
                _inner.CancelRebind();
            }

            public void ResetAll()
            {
                _inner.ResetAll();
            }

            public IReadOnlyList<BindingConflict> FindConflicts(RebindSlot slot)
            {
                return _inner.FindConflicts(slot);
            }
        }
    }
}
