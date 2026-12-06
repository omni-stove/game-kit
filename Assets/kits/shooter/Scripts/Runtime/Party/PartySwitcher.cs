using System;
using System.Collections.Generic;
using System.Globalization;
using GameKit.Core;
using Shooter.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Shooter.Runtime
{
    // キャラごとに体を作って入れ替えないのは、カメラ・入力・HUD がつないだ部品を付け直さずに済ませるため。出ているキャラの中身を 1 つの体へ流し込む。
    [DisallowMultipleComponent]
    public sealed class PartySwitcher : MonoBehaviour
    {
        public const string LogTag = "[Party]";

        public const float DefaultHandoffSeconds = 0.3f;

        public const string VisualRootName = "CharacterVisual";

        public const string ControlHandedOffReason = "ControlHandedOff";

        public const string DefeatedLog = LogTag + " defeated";

        // PlayerBindings の Player マップは数字の 1〜4 と多くの文字キーを使い、ゲームパッドのボタンも埋まっているので、キーボードの空いている 5〜8 と p だけを既定にする。
        private static readonly string[] _defaultMemberBindings = { "<Keyboard>/5", "<Keyboard>/6", "<Keyboard>/7", "<Keyboard>/8" };

        private static readonly string[] _defaultNextBindings = { "<Keyboard>/p" };

        [SerializeField, Tooltip("編成するキャラの並び。0 番を出して始める")]
        private CharacterDefinition[] _characters = Array.Empty<CharacterDefinition>();

        [SerializeField, Tooltip("編成の調整値 (roster の JSON)。空なら Resources の Tuning/roster.json、それも無ければ既定の値")]
        private TextAsset _rosterTuning;

        [SerializeField, Min(0f), Tooltip("交代の演出の秒数。この間は動きと射撃を止める")]
        private float _handoffSeconds = DefaultHandoffSeconds;

        [SerializeField, Tooltip("次のキャラへ替える入力 (Input System のパス)")]
        private string[] _nextBindings = (string[])_defaultNextBindings.Clone();

        [SerializeField, Tooltip("並びの i 番目のキャラへ替える入力 (Input System のパス)。i 番目の要素が i 番目のキャラに当たる")]
        private string[] _memberBindings = (string[])_defaultMemberBindings.Clone();

        private readonly Dictionary<string, CarriedWeapons> _carried = new Dictionary<string, CarriedWeapons>(StringComparer.Ordinal);
        private CharacterDefinition[] _built = Array.Empty<CharacterDefinition>();
        private PlayerController _mover;
        private WeaponController _weapons;
        private Damageable _damageable;
        private AbilityHost _abilities;
        private PlayerMockBody _mockBody;
        private MotorSettings _baseMotorSettings;
        private GameObject _visual;
        private bool _hidMockBody;
        private int _appliedIndex = -1;
        private RosterSwap? _pendingSwap;
        private bool _applying;
        private float _handoffRemaining;
        private bool _holding;
        private InputAction _nextAction;
        private InputAction[] _memberActions = Array.Empty<InputAction>();

        // Roster.Swapped を直に聞かせないのは、体へ流し込み終える前に知らせると、聞いた側 (HUD など) が前のキャラの武器や体力を読むため。
        public event Action<RosterSwap> Swapped;

        public static IReadOnlyList<string> DefaultMemberBindings => _defaultMemberBindings;

        public static IReadOnlyList<string> DefaultNextBindings => _defaultNextBindings;

        public Roster Roster { get; private set; }

        public bool IsBound => _mover != null && _weapons != null && _damageable != null;

        public bool IsBuilt => Roster != null;

        public IReadOnlyList<CharacterDefinition> Characters
        {
            get => _characters ?? Array.Empty<CharacterDefinition>();
            set => _characters = value != null ? Copy(value) : Array.Empty<CharacterDefinition>();
        }

        public TextAsset RosterTuning
        {
            get => _rosterTuning;
            set => _rosterTuning = value;
        }

        public float HandoffSeconds
        {
            get => _handoffSeconds;
            set
            {
                if (!(value >= 0f) || float.IsInfinity(value))
                {
                    throw new ArgumentOutOfRangeException(nameof(value), value, "handoff seconds must be a non-negative finite number");
                }

                _handoffSeconds = value;
            }
        }

        public IReadOnlyList<string> NextBindings
        {
            get => _nextBindings ?? Array.Empty<string>();
            set
            {
                _nextBindings = value != null ? Copy(value) : Array.Empty<string>();
                RebuildActionsIfCreated();
            }
        }

        public IReadOnlyList<string> MemberBindings
        {
            get => _memberBindings ?? Array.Empty<string>();
            set
            {
                _memberBindings = value != null ? Copy(value) : Array.Empty<string>();
                RebuildActionsIfCreated();
            }
        }

        public int AppliedIndex => _appliedIndex;

        public CharacterDefinition AppliedCharacter => _appliedIndex >= 0 ? _built[_appliedIndex] : null;

        public bool IsHandingOff => _holding;

        public float HandoffRemaining => _handoffRemaining;

        public GameObject Visual => _visual;

        public static string FormatBuiltLog(Roster roster)
        {
            if (roster == null)
            {
                throw new ArgumentNullException(nameof(roster));
            }

            var ids = new string[roster.Members.Count];
            for (var i = 0; i < ids.Length; i++)
            {
                ids[i] = roster.Members[i].Id;
            }

            return string.Format(
                CultureInfo.InvariantCulture,
                "{0} roster members={1} active={2} cooldown={3:0.0} auto-swap={4}",
                LogTag,
                string.Join(",", ids),
                roster.Active.Id,
                roster.Spec.SwapCooldownSeconds,
                roster.Spec.AutoSwapOnDown ? "true" : "false");
        }

        public static string FormatSwappedLog(RosterSwap swap)
        {
            if (!swap.Succeeded)
            {
                throw new ArgumentException("the swap did not succeed", nameof(swap));
            }

            return $"{LogTag} swapped from={swap.Outgoing.Id} to={swap.Incoming.Id} forced={(swap.Forced ? "true" : "false")}";
        }

        public static string FormatRefusedLog(string target, RosterSwapRefusal reason, float cooldownRemaining)
        {
            var line = FormatRefusedLog(target, reason.ToString());
            if (reason == RosterSwapRefusal.Cooldown)
            {
                line += " wait=" + cooldownRemaining.ToString("0.0", CultureInfo.InvariantCulture);
            }

            return line;
        }

        public static string FormatRefusedLog(string target, string reason)
        {
            return $"{LogTag} swap refused to={(string.IsNullOrEmpty(target) ? "-" : target)} reason={reason}";
        }

        public static string FormatDownLog(RosterMember member)
        {
            if (member == null)
            {
                throw new ArgumentNullException(nameof(member));
            }

            return $"{LogTag} down id={member.Id}";
        }

        // 編成を作った後に体を差し替えると、取っておいた残弾と体力が別の体に流れるので、作る前にだけ受ける。
        public void Bind(PlayerController mover, WeaponController weapons, Damageable damageable, AbilityHost abilities = null, PlayerMockBody mockBody = null)
        {
            if (mover == null)
            {
                throw new ArgumentNullException(nameof(mover));
            }

            if (weapons == null)
            {
                throw new ArgumentNullException(nameof(weapons));
            }

            if (damageable == null)
            {
                throw new ArgumentNullException(nameof(damageable));
            }

            if (Roster != null)
            {
                throw new InvalidOperationException("the roster is already built; bind the player before building it");
            }

            UnsubscribeDamageable();
            _mover = mover;
            _weapons = weapons;
            _damageable = damageable;
            _abilities = abilities;
            _mockBody = mockBody;
            _baseMotorSettings = mover.MotorSettings;
            _damageable.Died += OnDied;
            _damageable.HealthReset += OnHealthReset;
        }

        public void Build()
        {
            Build(Characters, ReadRosterSpec());
        }

        public void Build(IReadOnlyList<CharacterDefinition> characters, RosterSpec spec)
        {
            if (characters == null)
            {
                throw new ArgumentNullException(nameof(characters));
            }

            if (spec == null)
            {
                throw new ArgumentNullException(nameof(spec));
            }

            if (!IsBound)
            {
                throw new InvalidOperationException("bind the player before building the roster");
            }

            if (!_weapons.IsInitialized)
            {
                throw new InvalidOperationException($"the weapon controller '{_weapons.name}' is not initialized");
            }

            if (Roster != null)
            {
                throw new InvalidOperationException("the roster is already built");
            }

            if (characters.Count == 0)
            {
                throw new CharacterDefinitionException("the roster has no characters");
            }

            var built = new CharacterDefinition[characters.Count];
            var members = new RosterMember[characters.Count];
            for (var i = 0; i < built.Length; i++)
            {
                // 破棄されたアセットや参照切れも Unity の == null で拾う。
                if (characters[i] == null)
                {
                    throw new CharacterDefinitionException($"character #{i} is empty");
                }

                built[i] = characters[i];
                members[i] = built[i].ToMember();
            }

            Roster roster;
            try
            {
                roster = new Roster(spec, members);
            }
            catch (ArgumentException e)
            {
                throw new CharacterDefinitionException($"the roster is invalid: {e.Message}", e);
            }

            _built = built;
            _carried.Clear();
            Roster = roster;
            roster.Swapped += OnRosterSwapped;
            roster.MemberDowned += OnMemberDowned;
            roster.Defeated += OnDefeated;
            Apply(roster.ActiveIndex);
            Debug.Log(FormatBuiltLog(roster), this);
        }

        public RosterSwap TrySwap(int index)
        {
            RequireBuilt();
            var swap = Roster.TrySwap(index);
            if (!swap.Succeeded)
            {
                var target = index >= 0 && index < Roster.Members.Count
                    ? Roster.Members[index].Id
                    : index.ToString(CultureInfo.InvariantCulture);
                Debug.Log(FormatRefusedLog(target, swap.Refusal, Roster.SwapCooldownRemaining), this);
            }

            return swap;
        }

        public RosterSwap TrySwap(string characterId)
        {
            if (characterId == null)
            {
                throw new ArgumentNullException(nameof(characterId));
            }

            RequireBuilt();
            var swap = Roster.TrySwap(characterId);
            if (!swap.Succeeded)
            {
                Debug.Log(FormatRefusedLog(characterId, swap.Refusal, Roster.SwapCooldownRemaining), this);
            }

            return swap;
        }

        // 隣のメンバーをそのまま Roster に渡さないのは、隣が倒れていると断られ、その先に立っているメンバーへ替えられなくなるため。
        public RosterSwap TrySwapNext()
        {
            RequireBuilt();
            var count = Roster.Members.Count;
            for (var step = 1; step < count; step++)
            {
                var index = (Roster.ActiveIndex + step) % count;
                if (!Roster.Members[index].IsDown)
                {
                    return TrySwap(index);
                }
            }

            return TrySwap((Roster.ActiveIndex + 1) % count);
        }

        public void Tick(float deltaSeconds)
        {
            if (!(deltaSeconds >= 0f) || float.IsInfinity(deltaSeconds))
            {
                throw new ArgumentOutOfRangeException(nameof(deltaSeconds), deltaSeconds, "deltaSeconds must not be negative and must be finite");
            }

            if (Roster == null)
            {
                return;
            }

            Roster.Tick(deltaSeconds);

            // 流し込む前に進めるのは、倒れて替えた体の演出を、替えたフレームの分だけ短くしないため。
            if (_holding)
            {
                _handoffRemaining = Math.Max(0f, _handoffRemaining - deltaSeconds);
                if (_handoffRemaining <= 0f)
                {
                    EndHandoff();
                }
            }

            if (_appliedIndex != Roster.ActiveIndex)
            {
                var swap = _pendingSwap;
                Apply(Roster.ActiveIndex);
                StartHandoff();
                if (swap.HasValue)
                {
                    Swapped?.Invoke(swap.Value);
                }
            }
        }

        private void Start()
        {
            if (Roster == null)
            {
                if (!IsBound && !TryBindFromHierarchy())
                {
                    enabled = false;
                    return;
                }

                try
                {
                    Build();
                }
                catch (Exception e) when (e is CharacterDefinitionException || e is InvalidOperationException)
                {
                    Debug.LogError($"{LogTag} '{name}' could not build the roster: {e.Message}", this);
                    enabled = false;
                    return;
                }
            }

            CreateActions();
        }

        private void OnEnable()
        {
            EnableActions();
        }

        private void OnDisable()
        {
            DisableActions();
            EndHandoff();
        }

        private void OnDestroy()
        {
            DisposeActions();
            EndHandoff();
            UnsubscribeDamageable();
            if (Roster != null)
            {
                Roster.Swapped -= OnRosterSwapped;
                Roster.MemberDowned -= OnMemberDowned;
                Roster.Defeated -= OnDefeated;
            }

            DestroyVisual();
        }

        private void Update()
        {
            if (Roster == null)
            {
                return;
            }

            ReadInput();
            Tick(Time.deltaTime);
        }

        private bool TryBindFromHierarchy()
        {
            var mover = GetComponent<PlayerController>();
            var weapons = GetComponentInChildren<WeaponController>(true);
            var damageable = GetComponent<Damageable>();
            if (mover == null || weapons == null || damageable == null)
            {
                Debug.LogError(
                    $"{LogTag} '{name}' needs a PlayerController, a WeaponController and a Damageable on the player to swap characters",
                    this);
                return false;
            }

            Bind(mover, weapons, damageable, GetComponent<AbilityHost>(), GetComponent<PlayerMockBody>());
            return true;
        }

        private RosterSpec ReadRosterSpec()
        {
            var asset = _rosterTuning != null ? _rosterTuning : Resources.Load<TextAsset>(RosterJson.ResourcePath);
            return asset == null ? RosterSpec.Default : KitTuning.Read(asset.text, asset.name, RosterJson.Parse, RosterSpec.Default);
        }

        private void Apply(int index)
        {
            var character = _built[index];
            var member = Roster.Members[index];
            _pendingSwap = null;
            _applying = true;
            try
            {
                if (_appliedIndex >= 0 && _appliedIndex != index)
                {
                    KeepOutgoing(_appliedIndex);
                }

                _weapons.SwitchSeconds = character.Loadout.SwitchSeconds;
                _weapons.ReplaceDefinitions(character.WeaponDefinitions());
                if (_carried.TryGetValue(member.Id, out var carried))
                {
                    _weapons.RestoreLoadout(carried.Ammo, carried.EquippedWeaponId);
                }

                // 体力を戻すと Damageable.HealthReset で AbilityHost が付いている枠を満たし直すので、
                // 出ていくキャラの枠を外してから体力を戻し、出てくるキャラの枠はその後に付けて、どちらの残りのクールダウンも捨てない。
                if (_abilities != null)
                {
                    _abilities.Equip(Array.Empty<AbilityDefinition>(), null);
                }

                _mover.UseMotorSettings(character.MotorSettings != null ? character.MotorSettings : _baseMotorSettings);
                _damageable.MaxHealth = member.MaxHealth;
                _damageable.RestoreHealth(Math.Max(1, member.Health));
                if (_abilities != null)
                {
                    _abilities.Equip(character.AbilityDefinitions(), character.SlotsFor(member));
                }

                ApplyVisual(character);
                _appliedIndex = index;
            }
            finally
            {
                _applying = false;
            }
        }

        private void KeepOutgoing(int index)
        {
            var member = Roster.Members[index];
            var weapon = _weapons.Weapon;
            _carried[member.Id] = new CarriedWeapons(_weapons.SnapshotAmmo(), weapon != null ? weapon.Spec.Id : null);
            member.SetHealth(_damageable.IsDead ? 0 : Math.Min(_damageable.Health.Current, member.MaxHealth));
        }

        private void ApplyVisual(CharacterDefinition character)
        {
            DestroyVisual();
            var prefab = character.VisualPrefab;
            if (prefab != null)
            {
                _visual = VisualPrefab.Instantiate(prefab, transform, VisualRootName, stripColliders: true);
                VisualPrefab.SetLayer(_visual, gameObject.layer);

                // CharacterAnimator のリグが先に仮の体を隠していることがあるので、自分で隠したときだけ後で戻す。
                if (_mockBody != null && _mockBody.ShowsBody)
                {
                    _mockBody.ShowsBody = false;
                    _hidMockBody = true;
                }

                // ViewRig は視点を変えたときにしか体の描き方を直さないので、一人称で足した見た目が視界を塞がないよう今の視点で揃える。
                var rig = GetComponent<ViewRig>();
                if (rig != null)
                {
                    rig.ApplyBodyVisibility(true);
                }

                return;
            }

            if (_mockBody == null)
            {
                return;
            }

            if (_hidMockBody)
            {
                _mockBody.ShowsBody = true;
                _hidMockBody = false;
            }

            _mockBody.BodyTint = character.BodyColor;
        }

        private void DestroyVisual()
        {
            if (_visual == null)
            {
                _visual = null;
                return;
            }

            if (Application.isPlaying)
            {
                Destroy(_visual);
            }
            else
            {
                DestroyImmediate(_visual);
            }

            _visual = null;
        }

        private void StartHandoff()
        {
            if (!(_handoffSeconds > 0f))
            {
                EndHandoff();
                return;
            }

            _handoffRemaining = _handoffSeconds;
            if (_holding)
            {
                return;
            }

            _mover.Handoff.Claim(this);
            _weapons.Holster.Claim(this);
            _holding = true;
        }

        private void EndHandoff()
        {
            _handoffRemaining = 0f;
            if (!_holding)
            {
                return;
            }

            _holding = false;
            if (_mover != null)
            {
                _mover.Handoff.Release(this);
            }

            if (_weapons != null)
            {
                _weapons.Holster.Release(this);
            }
        }

        private void OnRosterSwapped(RosterSwap swap)
        {
            Debug.Log(FormatSwappedLog(swap), this);

            // Died の知らせの中で体力を戻すと、後に並んだ購読者 (倒れている間の操作の取り上げなど) が起き上がった体に走るので、次の Tick で流し込む。
            if (swap.Forced)
            {
                _pendingSwap = swap;
                return;
            }

            Apply(Roster.ActiveIndex);
            StartHandoff();
            Swapped?.Invoke(swap);
        }

        private void OnMemberDowned(RosterMember member)
        {
            Debug.Log(FormatDownLog(member), this);
        }

        private void OnDefeated()
        {
            Debug.Log(DefeatedLog, this);
        }

        private void OnDied(Damageable dead)
        {
            if (Roster == null || _appliedIndex < 0)
            {
                return;
            }

            Roster.Members[_appliedIndex].SetHealth(0);
        }

        // モードのリスポーンなどで体だけが起き上がり編成が倒れたままだと、次に倒れても自動の交代も全滅の知らせも起きないので、出ているキャラも起き上がらせる。
        private void OnHealthReset(Health health)
        {
            if (_applying || Roster == null || _appliedIndex < 0 || health == null)
            {
                return;
            }

            var member = Roster.Members[_appliedIndex];
            member.SetHealth(Math.Min(health.Current, member.MaxHealth));
        }

        private void UnsubscribeDamageable()
        {
            // 破棄済みでも C# のオブジェクトは残っているので、購読は外せる。
            if (!ReferenceEquals(_damageable, null))
            {
                _damageable.Died -= OnDied;
                _damageable.HealthReset -= OnHealthReset;
            }
        }

        private void RequireBuilt()
        {
            if (Roster == null)
            {
                throw new InvalidOperationException("the roster is not built");
            }
        }

        private void ReadInput()
        {
            if (_nextAction != null && _nextAction.WasPressedThisFrame())
            {
                RequestSwap(-1);
                return;
            }

            for (var i = 0; i < _memberActions.Length; i++)
            {
                if (_memberActions[i] != null && _memberActions[i].WasPressedThisFrame())
                {
                    RequestSwap(i);
                    return;
                }
            }
        }

        private void RequestSwap(int index)
        {
            // 乗り物の座席などが操作を引き取っている間に替えると、降りたときに別のキャラになっているので断る。倒れているときは手で替えられるよう通す。
            if (!_damageable.IsDead && _mover.Handoff.IsHandedOff && !_mover.Handoff.IsHeldBy(this))
            {
                var target = index >= 0 && index < Roster.Members.Count ? Roster.Members[index].Id : null;
                Debug.Log(FormatRefusedLog(target, ControlHandedOffReason), this);
                return;
            }

            if (index < 0)
            {
                TrySwapNext();
            }
            else
            {
                TrySwap(index);
            }
        }

        private void CreateActions()
        {
            DisposeActions();
            _nextAction = CreateAction("PartyNext", NextBindings);
            var members = MemberBindings;
            _memberActions = new InputAction[members.Count];
            for (var i = 0; i < members.Count; i++)
            {
                _memberActions[i] = CreateAction("PartyMember" + (i + 1).ToString(CultureInfo.InvariantCulture), new[] { members[i] });
            }

            if (isActiveAndEnabled)
            {
                EnableActions();
            }
        }

        private void RebuildActionsIfCreated()
        {
            if (_nextAction != null)
            {
                CreateActions();
            }
        }

        private static InputAction CreateAction(string actionName, IReadOnlyList<string> paths)
        {
            var action = new InputAction(actionName, InputActionType.Button);
            foreach (var path in paths)
            {
                if (!string.IsNullOrWhiteSpace(path))
                {
                    action.AddBinding(path.Trim());
                }
            }

            return action;
        }

        private void EnableActions()
        {
            _nextAction?.Enable();
            foreach (var action in _memberActions)
            {
                action?.Enable();
            }
        }

        private void DisableActions()
        {
            _nextAction?.Disable();
            foreach (var action in _memberActions)
            {
                action?.Disable();
            }
        }

        private void DisposeActions()
        {
            _nextAction?.Dispose();
            _nextAction = null;
            foreach (var action in _memberActions)
            {
                action?.Dispose();
            }

            _memberActions = Array.Empty<InputAction>();
        }

        private static T[] Copy<T>(IReadOnlyList<T> source)
        {
            var copy = new T[source.Count];
            for (var i = 0; i < copy.Length; i++)
            {
                copy[i] = source[i];
            }

            return copy;
        }

        private readonly struct CarriedWeapons
        {
            public CarriedWeapons(IReadOnlyList<WeaponAmmo> ammo, string equippedWeaponId)
            {
                Ammo = ammo;
                EquippedWeaponId = equippedWeaponId;
            }

            public IReadOnlyList<WeaponAmmo> Ammo { get; }

            public string EquippedWeaponId { get; }
        }
    }
}
