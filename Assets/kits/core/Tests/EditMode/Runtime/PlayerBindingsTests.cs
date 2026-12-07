using System;
using System.Linq;
using GameKit.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;

namespace GameKit.Runtime.Tests
{
    // ゲームの Input Actions に頼らないよう、割り当てを持つアクションマップをテストの中で組む。
    public sealed class PlayerBindingsTests
    {
        private const string MapName = "Hero";

        private static readonly RebindSlot FireKey = new RebindSlot("Fire", InputDeviceKind.KeyboardMouse);
        private static readonly RebindSlot FirePad = new RebindSlot("Fire", InputDeviceKind.Gamepad);
        private static readonly RebindSlot UseKey = new RebindSlot("Use", InputDeviceKind.KeyboardMouse);
        private static readonly RebindSlot WalkUpKey = new RebindSlot("Walk", InputDeviceKind.KeyboardMouse, "up");

        private InputActionAsset _asset;
        private PlayerBindingsOptions _options;
        private PlayerBindings _bindings;

        [SetUp]
        public void SetUp()
        {
            _asset = ScriptableObject.CreateInstance<InputActionAsset>();
            _asset.name = "TestActions";
            _asset.AddControlScheme(PlayerBindings.KeyboardMouseGroup);
            _asset.AddControlScheme(PlayerBindings.GamepadGroup);
            var map = _asset.AddActionMap(MapName);

            var walk = map.AddAction("Walk", InputActionType.Value);
            walk.AddCompositeBinding("2DVector")
                .With("up", "<Keyboard>/w", PlayerBindings.KeyboardMouseGroup)
                .With("down", "<Keyboard>/s", PlayerBindings.KeyboardMouseGroup)
                .With("left", "<Keyboard>/a", PlayerBindings.KeyboardMouseGroup)
                .With("right", "<Keyboard>/d", PlayerBindings.KeyboardMouseGroup);
            walk.AddBinding("<Gamepad>/leftStick", groups: PlayerBindings.GamepadGroup);

            var fire = map.AddAction("Fire", InputActionType.Button);
            fire.AddBinding("<Mouse>/leftButton", groups: PlayerBindings.KeyboardMouseGroup);
            fire.AddBinding("<Keyboard>/f", groups: PlayerBindings.KeyboardMouseGroup);
            fire.AddBinding("<Gamepad>/rightTrigger", groups: PlayerBindings.GamepadGroup);

            var use = map.AddAction("Use", InputActionType.Button);
            use.AddBinding("<Keyboard>/e", groups: PlayerBindings.KeyboardMouseGroup);
            use.AddBinding("<Gamepad>/buttonWest", groups: PlayerBindings.GamepadGroup);

            _options = new PlayerBindingsOptions(MapName);
            _bindings = new PlayerBindings(_asset, _options, KeySharingSpec.Default);
        }

        [TearDown]
        public void TearDown()
        {
            _bindings.Dispose();
            UnityEngine.Object.DestroyImmediate(_asset);
        }

        [Test]
        public void TheMapNameComesFromTheOptions()
        {
            Assert.That(_bindings.Map.name, Is.EqualTo(MapName));
            Assert.That(PlayerBindingsOptions.Default.MapName, Is.EqualTo("Player"));
            Assert.Throws<ArgumentException>(() => new PlayerBindings(_asset, PlayerBindingsOptions.Default, KeySharingSpec.Default));
        }

        [Test]
        public void WithoutListedSlotsTheRowsAreTheKeyboardPartsAndTheFirstButtonOfEachDevice()
        {
            var expected = new[]
            {
                WalkUpKey,
                new RebindSlot("Walk", InputDeviceKind.KeyboardMouse, "down"),
                new RebindSlot("Walk", InputDeviceKind.KeyboardMouse, "left"),
                new RebindSlot("Walk", InputDeviceKind.KeyboardMouse, "right"),
                new RebindSlot("Walk", InputDeviceKind.Gamepad),
                FireKey,
                FirePad,
                UseKey,
                new RebindSlot("Use", InputDeviceKind.Gamepad),
            };

            Assert.That(_bindings.RebindSlots, Is.EqualTo(expected));
            Assert.That(_bindings.PathOf(FireKey), Is.EqualTo("<Mouse>/leftButton"), "the first binding of the group");
        }

        [Test]
        public void ListedSlotsAreTheRows()
        {
            var options = new PlayerBindingsOptions(MapName, new[] { UseKey, FireKey });
            using (var bindings = new PlayerBindings(_asset, options, KeySharingSpec.Default))
            {
                Assert.That(bindings.RebindSlots, Is.EqualTo(new[] { UseKey, FireKey }));
            }

            Assert.Throws<ArgumentException>(() => new PlayerBindingsOptions(MapName, new[] { UseKey, UseKey }));
            Assert.Throws<ArgumentException>(() => new PlayerBindingsOptions(MapName, new[] { default(RebindSlot) }));
            Assert.Throws<ArgumentException>(() => new PlayerBindingsOptions(" "));
        }

        [Test]
        public void ConfigureChangesWhatTheShortConstructorsUse()
        {
            var previous = PlayerBindings.Options;
            try
            {
                var options = new PlayerBindingsOptions(MapName, new[] { FireKey });
                PlayerBindings.Configure(options);

                Assert.That(PlayerBindings.MapName, Is.EqualTo(MapName));
                Assert.That(PlayerBindings.Slots, Is.EqualTo(new[] { FireKey }));
                using (var bindings = new PlayerBindings(_asset, KeySharingSpec.Default))
                {
                    Assert.That(bindings.Map.name, Is.EqualTo(MapName));
                    Assert.That(bindings.RebindSlots, Is.EqualTo(new[] { FireKey }));
                }

                PlayerBindings.Configure(new PlayerBindingsOptions(MapName));
                Assert.That(PlayerBindings.Slots, Is.Empty, "nothing listed, so the rows come from the map");
                Assert.Throws<ArgumentNullException>(() => PlayerBindings.Configure(null));
            }
            finally
            {
                PlayerBindings.Configure(previous);
            }
        }

        [Test]
        public void AKeyUsedByAnotherActionOrACompositePartIsAConflict()
        {
            var onUse = _bindings.FindConflicts(FireKey, "<Keyboard>/e");
            var onWalk = _bindings.FindConflicts(FireKey, "<Keyboard>/w");

            Assert.That(onUse.Select(c => c.ActionName), Is.EqualTo(new[] { "Use" }));
            Assert.That(onUse[0].Part, Is.Null);
            Assert.That(onWalk.Select(c => c.ActionName), Is.EqualTo(new[] { "Walk" }));
            Assert.That(onWalk[0].Part, Is.EqualTo("up"));
            Assert.That(_bindings.FindConflicts(FireKey, "<keyboard>/E").Count, Is.EqualTo(1), "paths are compared ignoring case");
            Assert.That(_bindings.FindConflicts(FireKey, "<Keyboard>/m"), Is.Empty);
            Assert.That(_bindings.FindConflicts(FireKey, null), Is.Empty);
        }

        [Test]
        public void TheOtherBindingOfTheSameActionStillCounts()
        {
            // F も Fire に付いているが行は左クリックなので、F へ替えると同じアクションの 2 つ目と重なる。
            Assert.That(_bindings.FindConflicts(FireKey, "<Keyboard>/f").Select(c => c.ActionName), Is.EqualTo(new[] { "Fire" }));
        }

        [Test]
        public void AnActionAllowedToShareAKeyIsNotAConflict()
        {
            var sharing = new KeySharingSpec(new[] { new KeySharingRule(new[] { "Fire", "Use" }, "Use") });
            using (var bindings = new PlayerBindings(_asset, _options, sharing))
            {
                Assert.That(bindings.Sharing, Is.SameAs(sharing));
                Assert.That(bindings.FindConflicts(FireKey, "<Keyboard>/e"), Is.Empty);
                Assert.That(bindings.FindConflicts(UseKey, "<Mouse>/leftButton"), Is.Empty, "the rule works from either side");
                Assert.That(bindings.FindConflicts(FireKey, "<Keyboard>/w").Select(c => c.ActionName), Is.EqualTo(new[] { "Walk" }));
            }
        }

        [Test]
        public void OverridesChangeOnlyTheirSlotAndCanBeRestoredOrReset()
        {
            _bindings.ApplyOverride(FireKey, "<Keyboard>/g");

            Assert.That(_bindings.PathOf(FireKey), Is.EqualTo("<Keyboard>/g"));
            Assert.That(_bindings.IsOverridden(FireKey), Is.True);
            Assert.That(_bindings.PathOf(FirePad), Is.EqualTo("<Gamepad>/rightTrigger"));
            Assert.That(_bindings.HasOverrides, Is.True);
            Assert.That(_bindings.FindConflicts(UseKey, "<Keyboard>/g").Select(c => c.ActionName), Is.EqualTo(new[] { "Fire" }));

            _bindings.RestoreOverride(FireKey, null);
            Assert.That(_bindings.PathOf(FireKey), Is.EqualTo("<Mouse>/leftButton"));

            _bindings.ApplyOverride(WalkUpKey, "<Keyboard>/i");
            _bindings.ResetAll();
            Assert.That(_bindings.HasOverrides, Is.False);
            Assert.That(_bindings.PathOf(WalkUpKey), Is.EqualTo("<Keyboard>/w"));
        }

        [Test]
        public void OverridesSurviveASaveAndALoadIntoAFreshCopy()
        {
            _bindings.ApplyOverride(FireKey, "<Keyboard>/space");
            var json = _asset.SaveBindingOverridesAsJson();

            var restarted = UnityEngine.Object.Instantiate(_asset);
            try
            {
                restarted.RemoveAllBindingOverrides();
                restarted.LoadBindingOverridesFromJson(json);
                using (var reloaded = new PlayerBindings(restarted, _options, KeySharingSpec.Default))
                {
                    Assert.That(reloaded.PathOf(FireKey), Is.EqualTo("<Keyboard>/space"));
                    Assert.That(reloaded.PathOf(UseKey), Is.EqualTo("<Keyboard>/e"));
                }
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(restarted);
            }
        }

        [Test]
        public void StartRebindWaitsUntilCancelledAndLeavesTheBindingAlone()
        {
            var fire = _asset.FindActionMap(MapName).FindAction("Fire");
            fire.Enable();
            RebindResult result = null;

            Assert.That(_bindings.StartRebind(FireKey, r => result = r), Is.True);

            Assert.That(_bindings.IsRebinding, Is.True);
            Assert.That(_bindings.RebindingSlot, Is.EqualTo(FireKey));
            Assert.That(PlayerBindings.IsCapturingInput, Is.True);
            Assert.That(fire.enabled, Is.False, "an enabled action cannot be rebound");
            Assert.That(_bindings.StartRebind(FirePad, _ => { }), Is.False, "one at a time");

            _bindings.CancelRebind();

            Assert.That(result, Is.Not.Null);
            Assert.That(result.Completed, Is.False);
            Assert.That(result.Changed, Is.False);
            Assert.That(_bindings.IsRebinding, Is.False);
            Assert.That(PlayerBindings.IsCapturingInput, Is.False);
            Assert.That(fire.enabled, Is.True, "enabled again afterwards");
            Assert.That(_bindings.PathOf(FireKey), Is.EqualTo("<Mouse>/leftButton"));
        }

        [Test]
        public void ATemplateLayoutIsWrittenToEveryGamepadBindingAndFoundAgain()
        {
            var layout = new GamepadLayout("swapped", "layout.swapped", new[] { new GamepadLayoutBinding("Fire", "<Gamepad>/buttonSouth") });
            var swap = new GamepadSwap("none", "swap.none", Array.Empty<GamepadSwapPair>());
            var spec = new GamepadLayoutSpec(new[] { layout }, new[] { swap });

            Assert.That(_bindings.TryFindGamepadLayout(spec, out _, out _), Is.False);

            var changed = _bindings.ApplyGamepadLayout(layout, swap);

            Assert.That(changed, Is.GreaterThan(0));
            Assert.That(_bindings.PathOf(FirePad), Is.EqualTo("<Gamepad>/buttonSouth"));
            Assert.That(_bindings.TryFindGamepadLayout(spec, out var found, out var foundSwap), Is.True);
            Assert.That(found, Is.SameAs(layout));
            Assert.That(foundSwap, Is.SameAs(swap));
        }

        [Test]
        public void RejectsInvalidArguments()
        {
            Assert.Throws<ArgumentNullException>(() => new PlayerBindings(null, _options, KeySharingSpec.Default));
            Assert.Throws<ArgumentNullException>(() => new PlayerBindings(_asset, null, KeySharingSpec.Default));
            Assert.Throws<ArgumentNullException>(() => new PlayerBindings(_asset, _options, null));
            Assert.Throws<ArgumentNullException>(() => PlayerBindings.SlotsOf(null));
            Assert.Throws<ArgumentException>(() => _bindings.ApplyOverride(FireKey, string.Empty));
            Assert.Throws<ArgumentException>(() => _bindings.ApplyOverride(new RebindSlot("Nope", InputDeviceKind.Gamepad), "<Gamepad>/start"));
            Assert.Throws<ArgumentNullException>(() => _bindings.StartRebind(FireKey, null));
            Assert.That(_bindings.BindingIndexOf(new RebindSlot("Nope", InputDeviceKind.KeyboardMouse)), Is.EqualTo(-1));
            Assert.That(_bindings.Has(new RebindSlot("Walk", InputDeviceKind.Gamepad, "up")), Is.False);
        }
    }
}
