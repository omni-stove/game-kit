using System;
using System.Collections.Generic;
using System.Linq;
using GameKit.Core;
using GameKit.Runtime;
using NUnit.Framework;
using Shooter.Core;
using Shooter.Editor;
using Shooter.Runtime;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Shooter.Tests.EditMode
{
    public sealed class PartySwitcherTests
    {
        private const string _scoutId = "scout";
        private const string _tankId = "tank";
        private const int _scoutHealth = 100;
        private const int _tankHealth = 150;
        private const float _dashCooldown = 4f;
        private const float _handoff = 0.3f;

        private static readonly GameRules _on = GameRules.Default.WithActions(ActionRules.Default.WithAbilities(Abilities.On));
        private static readonly Color _scoutColor = new Color(0.9f, 0.3f, 0.2f);
        private static readonly Color _tankColor = new Color(0.2f, 0.3f, 0.9f);

        private readonly List<Object> _created = new List<Object>();
        private readonly List<RosterSwap> _swaps = new List<RosterSwap>();
        private InputAction _move;
        private InputAction _sprint;
        private InputAction _crouch;
        private InputAction _jump;
        private InputAction _attack;
        private InputAction _reload;
        private GameObject _body;
        private PlayerController _mover;
        private WeaponController _weapons;
        private Damageable _damageable;
        private AbilityHost _abilities;
        private PlayerMockBody _mockBody;
        private PartySwitcher _switcher;
        private WeaponDefinition _rifle;
        private WeaponDefinition _handgun;
        private NullAbilityDefinition _dash;
        private NullAbilityDefinition _heal;
        private MotorSettings _scoutMotor;
        private MotorSettings _tankMotor;
        private CharacterDefinition _scout;
        private CharacterDefinition _tank;

        [SetUp]
        public void SetUp()
        {
            GameSignals.ResetAll();
            _move = new InputAction("Move", InputActionType.Value, expectedControlType: "Vector2");
            _sprint = new InputAction("Sprint", InputActionType.Button);
            _crouch = new InputAction("Crouch", InputActionType.Button);
            _jump = new InputAction("Jump", InputActionType.Button);
            _attack = new InputAction("Attack", InputActionType.Button);
            _reload = new InputAction("Reload", InputActionType.Button);

            _rifle = Track(ScriptableObject.CreateInstance<WeaponDefinition>());
            _rifle.name = "Rifle";
            WeaponAssets.Configure(_rifle, TestWeapons.RifleSpec());
            _handgun = Track(ScriptableObject.CreateInstance<WeaponDefinition>());
            _handgun.name = "Handgun";
            WeaponAssets.Configure(_handgun, TestWeapons.HandgunSpec());

            _dash = Ability("dash", _dashCooldown);
            _heal = Ability("heal", 6f);

            _scoutMotor = Track(ScriptableObject.CreateInstance<MotorSettings>());
            _tankMotor = Track(ScriptableObject.CreateInstance<MotorSettings>());
            _tankMotor.AirJumps = 1;

            _scout = Character(_scoutId, _scoutHealth, Loadout(_rifle, WeaponCategory.AssaultRifle, _dash), _scoutMotor, _scoutColor);

            // 空の能力の枠を挟み、メンバーの枠が定義の並びに合わせて付くことも確かめる。
            _tank = Character(_tankId, _tankHealth, Loadout(_handgun, WeaponCategory.Handgun, null, _heal), _tankMotor, _tankColor);

            _body = Track(new GameObject("PartyPlayer"));
            var controller = _body.AddComponent<CharacterController>();
            controller.height = 2f;
            controller.radius = 0.5f;
            controller.center = Vector3.zero;
            var eye = new GameObject(GameBootstrap.EyeName).transform;
            eye.SetParent(_body.transform, false);
            eye.localPosition = new Vector3(0f, 0.6f, 0f);
            var camera = eye.gameObject.AddComponent<Camera>();

            var look = _body.AddComponent<FirstPersonLook>();
            _mover = _body.AddComponent<PlayerController>();
            _mover.Initialize(controller, look, _move, _sprint, _crouch, _jump, MotorSpec.Default);

            _weapons = eye.gameObject.AddComponent<WeaponController>();
            _weapons.Initialize(camera.transform, _attack, _reload, _rifle);

            _damageable = _body.AddComponent<Damageable>();
            _damageable.Initialize("PartyPlayer", Damageable.DefaultMaxHealth);
            _abilities = _body.AddComponent<AbilityHost>();
            _abilities.Configure(_on);
            _mockBody = _body.AddComponent<PlayerMockBody>();

            _switcher = _body.AddComponent<PartySwitcher>();
            _switcher.HandoffSeconds = _handoff;
            _switcher.Bind(_mover, _weapons, _damageable, _abilities, _mockBody);
            _switcher.Swapped += _swaps.Add;
        }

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
            _swaps.Clear();
            _move.Dispose();
            _sprint.Dispose();
            _crouch.Dispose();
            _jump.Dispose();
            _attack.Dispose();
            _reload.Dispose();
            GameSignals.ResetAll();
        }

        [Test]
        public void BuildingPutsTheFirstCharacterOnTheBodyWithoutAHandoff()
        {
            Build();

            Assert.That(_switcher.Roster.Active.Id, Is.EqualTo(_scoutId));
            Assert.That(_switcher.AppliedCharacter, Is.SameAs(_scout));
            Assert.That(_weapons.Weapon.Spec.Id, Is.EqualTo(TestWeapons.RifleId));
            Assert.That(_abilities.Definition(0), Is.SameAs(_dash));
            Assert.That(_abilities.Slot(0), Is.SameAs(_switcher.Roster.Members[0].Abilities[0]));
            Assert.That(_damageable.MaxHealth, Is.EqualTo(_scoutHealth));
            Assert.That(_damageable.Health.Current, Is.EqualTo(_scoutHealth));
            Assert.That(_mover.MotorSettings, Is.SameAs(_scoutMotor));
            Assert.That(_mockBody.BodyTint, Is.EqualTo(_scoutColor));
            Assert.That(_mover.Handoff.IsHandedOff, Is.False);
            Assert.That(_weapons.IsHolstered, Is.False);
        }

        [Test]
        public void SwappingChangesTheWeaponsAbilitiesHealthAndMotor()
        {
            Build();

            LogAssert.Expect(LogType.Log, "[Party] swapped from=scout to=tank forced=false");
            var swap = _switcher.TrySwap(1);

            Assert.That(swap.Succeeded, Is.True);
            Assert.That(_switcher.AppliedCharacter, Is.SameAs(_tank));
            Assert.That(_weapons.Weapon.Spec.Id, Is.EqualTo(TestWeapons.HandgunId));
            Assert.That(_weapons.HeldDefinitions, Is.EqualTo(new[] { _handgun }));
            Assert.That(_weapons.Weapon.AmmoInMagazine, Is.EqualTo(12), "a character's first time out starts with full magazines");
            Assert.That(_abilities.Definition(0), Is.Null);
            Assert.That(_abilities.Definition(1), Is.SameAs(_heal));
            Assert.That(_abilities.Slot(1), Is.SameAs(_switcher.Roster.Members[1].Abilities[0]));
            Assert.That(_damageable.MaxHealth, Is.EqualTo(_tankHealth));
            Assert.That(_damageable.Health.Current, Is.EqualTo(_tankHealth));
            Assert.That(_mover.MotorSettings, Is.SameAs(_tankMotor));
            Assert.That(_mover.Spec.AirJumps, Is.EqualTo(1));
            Assert.That(_mockBody.BodyTint, Is.EqualTo(_tankColor));
            Assert.That(_swaps.Select(s => s.Incoming.Id), Is.EqualTo(new[] { _tankId }));
        }

        [Test]
        public void SwappingBackRestoresTheAmmoHealthAndCooldownLeft()
        {
            Build();
            _weapons.RestoreLoadout(new[] { new WeaponAmmo(TestWeapons.RifleId, 7, 20) }, null);
            _damageable.TakeDamage(30);
            Assert.That(_abilities.TryUse(0), Is.True);
            Assert.That(_abilities.Slot(0).CooldownRemaining, Is.EqualTo(_dashCooldown));

            _switcher.TrySwap(_tankId);
            _damageable.TakeDamage(50);
            _switcher.Tick(1f);
            _switcher.TrySwap(_scoutId);

            Assert.That(_weapons.Weapon.Spec.Id, Is.EqualTo(TestWeapons.RifleId));
            Assert.That(_weapons.Weapon.AmmoInMagazine, Is.EqualTo(7));
            Assert.That(_weapons.Weapon.ReserveAmmo, Is.EqualTo(20));
            Assert.That(_damageable.MaxHealth, Is.EqualTo(_scoutHealth));
            Assert.That(_damageable.Health.Current, Is.EqualTo(70));
            Assert.That(_abilities.Slot(0), Is.SameAs(_switcher.Roster.Members[0].Abilities[0]));
            Assert.That(_abilities.Slot(0).Charges, Is.Zero);
            Assert.That(_abilities.Slot(0).CooldownRemaining, Is.EqualTo(_dashCooldown - 1f).Within(1e-4f), "the bench kept counting down");

            _switcher.Tick(1f);
            _switcher.TrySwap(_tankId);
            Assert.That(_damageable.Health.Current, Is.EqualTo(_tankHealth - 50));
            Assert.That(_switcher.Roster.Members[0].Health, Is.EqualTo(70));
        }

        [Test]
        public void TheControlIsHandedOffDuringTheSwapEffect()
        {
            Build();

            _switcher.TrySwap(1);
            Assert.That(_mover.Handoff.IsHandedOff, Is.True);
            Assert.That(_weapons.IsHolstered, Is.True);
            Assert.That(_switcher.IsHandingOff, Is.True);

            _switcher.Tick(0.2f);
            Assert.That(_mover.Handoff.IsHandedOff, Is.True);
            Assert.That(_weapons.IsHolstered, Is.True);

            _switcher.Tick(0.2f);
            Assert.That(_mover.Handoff.IsHandedOff, Is.False);
            Assert.That(_weapons.IsHolstered, Is.False);
            Assert.That(_switcher.IsHandingOff, Is.False);
        }

        [Test]
        public void NoHandoffSecondsSwapsWithoutHoldingTheControl()
        {
            _switcher.HandoffSeconds = 0f;
            Build();

            _switcher.TrySwap(1);

            Assert.That(_mover.Handoff.IsHandedOff, Is.False);
            Assert.That(_weapons.IsHolstered, Is.False);
            Assert.Throws<ArgumentOutOfRangeException>(() => _switcher.HandoffSeconds = -1f);
        }

        [Test]
        public void TheNextCharacterTakesOverWhenTheActiveOneFalls()
        {
            Build();

            LogAssert.Expect(LogType.Log, "[Party] down id=scout");
            LogAssert.Expect(LogType.Log, "[Party] swapped from=scout to=tank forced=true");
            _damageable.Kill();

            Assert.That(_switcher.Roster.Members[0].IsDown, Is.True);
            Assert.That(_switcher.Roster.ActiveIndex, Is.EqualTo(1));
            Assert.That(_switcher.AppliedIndex, Is.EqualTo(0), "the body is handed over on the next tick, after every Died listener ran");

            _switcher.Tick(0f);

            Assert.That(_switcher.AppliedCharacter, Is.SameAs(_tank));
            Assert.That(_damageable.IsDead, Is.False);
            Assert.That(_damageable.Health.Current, Is.EqualTo(_tankHealth));
            Assert.That(_weapons.Weapon.Spec.Id, Is.EqualTo(TestWeapons.HandgunId));
            Assert.That(_mover.Handoff.IsHandedOff, Is.True);
            Assert.That(_swaps.Single().Forced, Is.True);

            LogAssert.Expect(LogType.Log, "[Party] swap refused to=scout reason=Down");
            Assert.That(_switcher.TrySwap(0).Refusal, Is.EqualTo(RosterSwapRefusal.Down));
        }

        [Test]
        public void WithoutTheAutoSwapTheFallenCharacterStaysUntilSwappedByHand()
        {
            Build(new RosterSpec(swapCooldownSeconds: 5f, autoSwapOnDown: false));
            _switcher.TrySwap(1);
            _switcher.Tick(5f);
            Assert.That(_switcher.TrySwap(0).Succeeded, Is.True);
            Assert.That(_switcher.Roster.SwapCooldownRemaining, Is.GreaterThan(0f));

            _damageable.Kill();
            _switcher.Tick(0f);
            Assert.That(_switcher.AppliedCharacter, Is.SameAs(_scout));
            Assert.That(_damageable.IsDead, Is.True);

            var swap = _switcher.TrySwap(1);

            Assert.That(swap.Succeeded, Is.True, "a fallen character can be swapped out during the cooldown");
            Assert.That(_damageable.IsDead, Is.False);
            Assert.That(_damageable.Health.Current, Is.EqualTo(_tankHealth));
        }

        [Test]
        public void WhenEveryoneFallsTheRosterIsDefeatedAndTheBodyStaysDown()
        {
            Build();
            _damageable.Kill();
            _switcher.Tick(0f);

            LogAssert.Expect(LogType.Log, "[Party] down id=tank");
            LogAssert.Expect(LogType.Log, PartySwitcher.DefeatedLog);
            _damageable.Kill();
            _switcher.Tick(0f);

            Assert.That(_switcher.Roster.IsDefeated, Is.True);
            Assert.That(_switcher.AppliedCharacter, Is.SameAs(_tank));
            Assert.That(_damageable.IsDead, Is.True);
        }

        [Test]
        public void RespawningTheBodyStandsTheActiveCharacterBackUp()
        {
            Build();
            _damageable.Kill();
            _switcher.Tick(0f);
            _damageable.Kill();
            Assert.That(_switcher.Roster.IsDefeated, Is.True);

            _damageable.ResetHealth();

            Assert.That(_switcher.Roster.IsDefeated, Is.False);
            Assert.That(_switcher.Roster.Members[1].Health, Is.EqualTo(_tankHealth));
            Assert.That(_switcher.Roster.Members[0].IsDown, Is.True);
        }

        [Test]
        public void RefusedSwapsAreLoggedWithTheReason()
        {
            Build(new RosterSpec(swapCooldownSeconds: 5f));

            LogAssert.Expect(LogType.Log, "[Party] swap refused to=scout reason=AlreadyActive");
            Assert.That(_switcher.TrySwap(0).Refusal, Is.EqualTo(RosterSwapRefusal.AlreadyActive));

            LogAssert.Expect(LogType.Log, "[Party] swap refused to=7 reason=UnknownMember");
            Assert.That(_switcher.TrySwap(7).Refusal, Is.EqualTo(RosterSwapRefusal.UnknownMember));

            LogAssert.Expect(LogType.Log, "[Party] swap refused to=nobody reason=UnknownMember");
            Assert.That(_switcher.TrySwap("nobody").Refusal, Is.EqualTo(RosterSwapRefusal.UnknownMember));

            _switcher.TrySwap(1);
            _switcher.Tick(1f);
            LogAssert.Expect(LogType.Log, "[Party] swap refused to=scout reason=Cooldown wait=4.0");
            Assert.That(_switcher.TrySwap(0).Refusal, Is.EqualTo(RosterSwapRefusal.Cooldown));
            Assert.That(_switcher.AppliedCharacter, Is.SameAs(_tank));
        }

        [Test]
        public void SwapNextSkipsTheFallen()
        {
            var third = Character("medic", 80, Loadout(_rifle, WeaponCategory.AssaultRifle), null, Color.white);
            Build(new[] { _scout, _tank, third }, new RosterSpec(swapCooldownSeconds: 0f, autoSwapOnDown: false));
            _switcher.TrySwap(1);
            _damageable.Kill();

            Assert.That(_switcher.TrySwapNext().Incoming.Id, Is.EqualTo("medic"));
            Assert.That(_switcher.TrySwapNext().Incoming.Id, Is.EqualTo(_scoutId));
            Assert.That(_switcher.TrySwapNext().Incoming.Id, Is.EqualTo("medic"), "the fallen tank is skipped");
        }

        [Test]
        public void ACharacterWithoutMotorSettingsKeepsThePlayersOwn()
        {
            _tank.MotorSettings = null;
            var own = Track(ScriptableObject.CreateInstance<MotorSettings>());
            _mover.UseMotorSettings(own);
            var switcher = Rebind();
            switcher.Build(new[] { _scout, _tank }, new RosterSpec(swapCooldownSeconds: 0f));

            switcher.TrySwap(1);

            Assert.That(_mover.MotorSettings, Is.SameAs(own));
        }

        [Test]
        public void AVisualPrefabReplacesTheMockBodyAndGoesAwayOnTheWayBack()
        {
            var prefab = Track(GameObject.CreatePrimitive(PrimitiveType.Cube));
            prefab.name = "TankLook";
            _tank.VisualPrefab = prefab;
            Build();

            _switcher.TrySwap(1);

            var visual = _switcher.Visual;
            Assert.That(visual, Is.Not.Null);
            Assert.That(visual.name, Is.EqualTo(PartySwitcher.VisualRootName));
            Assert.That(visual.transform.parent, Is.SameAs(_body.transform));
            Assert.That(visual.GetComponentsInChildren<Collider>(true), Is.Empty, "the look must not block shots or movement");
            Assert.That(_mockBody.ShowsBody, Is.False);

            _switcher.Tick(1f);
            _switcher.TrySwap(0);

            Assert.That(visual == null, Is.True);
            Assert.That(_switcher.Visual, Is.Null);
            Assert.That(_mockBody.ShowsBody, Is.True);
            Assert.That(_mockBody.BodyTint, Is.EqualTo(_scoutColor));
        }

        [Test]
        public void BuildRefusesBrokenCharacters()
        {
            var noLoadout = Character("ghost", 100, null, null, Color.white);
            var twin = Character(_scoutId, 100, Loadout(_rifle, WeaponCategory.AssaultRifle), null, Color.white);
            var broken = Character("broken", 0, Loadout(_rifle, WeaponCategory.AssaultRifle), null, Color.white);
            var wrongSlot = Character("wrong", 100, Loadout(_handgun, WeaponCategory.AssaultRifle), null, Color.white);

            // アセットの名前があっても、Id の代わりにはしない。
            var nameless = Character("nameless", 100, Loadout(_rifle, WeaponCategory.AssaultRifle), null, Color.white);
            nameless.Id = string.Empty;
            Assert.That(nameless.Id, Is.Empty);

            Assert.Throws<CharacterDefinitionException>(() => _switcher.Build(new[] { _scout, nameless }, RosterSpec.Default));
            Assert.Throws<CharacterDefinitionException>(() => _switcher.Build(Array.Empty<CharacterDefinition>(), RosterSpec.Default));
            Assert.Throws<CharacterDefinitionException>(() => _switcher.Build(new[] { _scout, null }, RosterSpec.Default));
            Assert.Throws<CharacterDefinitionException>(() => _switcher.Build(new[] { _scout, noLoadout }, RosterSpec.Default));
            Assert.Throws<CharacterDefinitionException>(() => _switcher.Build(new[] { _scout, twin }, RosterSpec.Default));
            Assert.Throws<CharacterDefinitionException>(() => _switcher.Build(new[] { broken }, RosterSpec.Default));
            Assert.Throws<CharacterDefinitionException>(() => _switcher.Build(new[] { wrongSlot }, RosterSpec.Default));
            Assert.Throws<CharacterDefinitionException>(() => _switcher.Build(new[] { _scout, _tank }, new RosterSpec(maxMembers: 1)));
            Assert.That(_switcher.IsBuilt, Is.False);
            Assert.That(_weapons.Weapon.Spec.Id, Is.EqualTo(TestWeapons.RifleId), "nothing was put on the body");

            Build();
            Assert.Throws<InvalidOperationException>(() => _switcher.Build(new[] { _scout }, RosterSpec.Default));
            Assert.Throws<InvalidOperationException>(() => _switcher.Bind(_mover, _weapons, _damageable));
        }

        [Test]
        public void SwappingBeforeBuildingIsRefused()
        {
            Assert.Throws<InvalidOperationException>(() => _switcher.TrySwap(0));
            Assert.Throws<InvalidOperationException>(() => _switcher.TrySwapNext());
            Assert.DoesNotThrow(() => _switcher.Tick(0.1f));
            Assert.Throws<ArgumentOutOfRangeException>(() => _switcher.Tick(-1f));
        }

        [Test]
        public void TheDefaultKeysAreFreeInThePlayerMap()
        {
            Assert.That(_switcher.MemberBindings, Is.EqualTo(PartySwitcher.DefaultMemberBindings));
            Assert.That(_switcher.NextBindings, Is.EqualTo(PartySwitcher.DefaultNextBindings));

            var asset = ProjectActionsClone.Create();
            try
            {
                var map = asset.FindActionMap(PlayerBindings.MapName);
                foreach (var path in PartySwitcher.DefaultMemberBindings.Concat(PartySwitcher.DefaultNextBindings))
                {
                    foreach (var action in map.actions)
                    {
                        foreach (var binding in action.bindings)
                        {
                            Assert.That(
                                string.Equals(binding.effectivePath, path, StringComparison.OrdinalIgnoreCase),
                                Is.False,
                                $"{action.name} already uses {path}");
                        }
                    }
                }
            }
            finally
            {
                ProjectActionsClone.Destroy(asset);
            }
        }

        [Test]
        public void TheKeysCanBeReplacedByData()
        {
            _switcher.NextBindings = new[] { "<Gamepad>/select" };
            _switcher.MemberBindings = new[] { "<Keyboard>/f5", "<Keyboard>/f6" };

            Assert.That(_switcher.NextBindings, Is.EqualTo(new[] { "<Gamepad>/select" }));
            Assert.That(_switcher.MemberBindings, Is.EqualTo(new[] { "<Keyboard>/f5", "<Keyboard>/f6" }));
            Assert.That(PartySwitcher.DefaultNextBindings, Is.EqualTo(new[] { "<Keyboard>/p" }), "the defaults are not changed");
        }

        [Test]
        public void ReplaceDefinitionsSwapsTheWeaponsWithFullAmmoAndKeepsTheOldSetOnBadInput()
        {
            _weapons.RestoreLoadout(new[] { new WeaponAmmo(TestWeapons.RifleId, 3, 4) }, null);

            Assert.Throws<ArgumentException>(() => _weapons.ReplaceDefinitions(Array.Empty<WeaponDefinition>()));
            Assert.Throws<ArgumentException>(() => _weapons.ReplaceDefinitions(new WeaponDefinition[] { null }));
            Assert.Throws<ArgumentNullException>(() => _weapons.ReplaceDefinitions(null));
            Assert.That(_weapons.Weapon.AmmoInMagazine, Is.EqualTo(3));

            LogAssert.Expect(LogType.Log, $"{WeaponController.LoadoutReplacedLogPrefix} weapons={TestWeapons.HandgunId},{TestWeapons.RifleId}");
            _weapons.ReplaceDefinitions(new[] { _handgun, _rifle });

            Assert.That(_weapons.IsInitialized, Is.True);
            Assert.That(_weapons.HeldDefinitions, Is.EqualTo(new[] { _handgun, _rifle }));
            Assert.That(_weapons.Weapon.Spec.Id, Is.EqualTo(TestWeapons.HandgunId));
            Assert.That(_weapons.Weapon.AmmoInMagazine, Is.EqualTo(12));
            Assert.That(_weapons.Weapon.ReserveAmmo, Is.EqualTo(48));
        }

        [Test]
        public void TheLogLinesNameTheCharacters()
        {
            var roster = new Roster(new RosterSpec(swapCooldownSeconds: 1.5f, autoSwapOnDown: false), new[]
            {
                new RosterMember(_scoutId, 100, Array.Empty<AbilitySpec>()),
                new RosterMember(_tankId, 150, Array.Empty<AbilitySpec>()),
            });

            Assert.That(PartySwitcher.FormatBuiltLog(roster), Is.EqualTo("[Party] roster members=scout,tank active=scout cooldown=1.5 auto-swap=false"));
            Assert.That(PartySwitcher.FormatDownLog(roster.Members[1]), Is.EqualTo("[Party] down id=tank"));
            Assert.That(
                PartySwitcher.FormatRefusedLog(_tankId, RosterSwapRefusal.Cooldown, 0.26f),
                Is.EqualTo("[Party] swap refused to=tank reason=Cooldown wait=0.3"));
            Assert.That(
                PartySwitcher.FormatRefusedLog(null, PartySwitcher.ControlHandedOffReason),
                Is.EqualTo("[Party] swap refused to=- reason=ControlHandedOff"));
            Assert.That(
                PartySwitcher.FormatSwappedLog(roster.TrySwap(1)),
                Is.EqualTo("[Party] swapped from=scout to=tank forced=false"));
            Assert.Throws<ArgumentException>(() => PartySwitcher.FormatSwappedLog(roster.TrySwap(1)));
        }

        private void Build(RosterSpec spec = null)
        {
            Build(new[] { _scout, _tank }, spec ?? new RosterSpec(swapCooldownSeconds: 0f));
        }

        private void Build(IReadOnlyList<CharacterDefinition> characters, RosterSpec spec)
        {
            _switcher.Build(characters, spec);
        }

        private PartySwitcher Rebind()
        {
            Object.DestroyImmediate(_switcher);
            var switcher = _body.AddComponent<PartySwitcher>();
            switcher.Bind(_mover, _weapons, _damageable, _abilities, _mockBody);
            _switcher = switcher;
            return switcher;
        }

        private T Track<T>(T created)
            where T : Object
        {
            _created.Add(created);
            return created;
        }

        private NullAbilityDefinition Ability(string id, float cooldownSeconds)
        {
            var ability = Track(ScriptableObject.CreateInstance<NullAbilityDefinition>());
            ability.name = id;
            ability.Id = id;
            ability.MaxCharges = 1;
            ability.RechargeSeconds = 0f;
            ability.CooldownSeconds = cooldownSeconds;
            ability.WindupSeconds = 0f;
            return ability;
        }

        private LoadoutDefinition Loadout(WeaponDefinition weapon, WeaponCategory category, params AbilityDefinition[] abilities)
        {
            var loadout = Track(ScriptableObject.CreateInstance<LoadoutDefinition>());
            loadout.name = weapon.name + "Loadout";
            loadout.SetSlots(new[] { new LoadoutSlotDefinition(new[] { category }, weapon) });
            loadout.SetAbilities(abilities);
            loadout.SwitchSeconds = 0f;
            return loadout;
        }

        private CharacterDefinition Character(string id, int maxHealth, LoadoutDefinition loadout, MotorSettings motor, Color color)
        {
            var character = Track(ScriptableObject.CreateInstance<CharacterDefinition>());
            character.name = id;
            character.Id = id;
            character.NameKey = "character." + id;
            character.MaxHealth = maxHealth;
            character.Loadout = loadout;
            character.MotorSettings = motor;
            character.BodyColor = color;
            return character;
        }
    }
}
