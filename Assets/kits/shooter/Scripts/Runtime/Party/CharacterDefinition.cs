using System;
using System.Collections.Generic;
using GameKit.Core;
using UnityEngine;

namespace Shooter.Runtime
{
    [CreateAssetMenu(fileName = "Character", menuName = "Shooter/Character Definition")]
    public sealed class CharacterDefinition : ScriptableObject
    {
        public const int DefaultMaxHealth = Damageable.DefaultMaxHealth;

        // アセットの名前で補わないのは、ファイル名を変えただけで編成の引き先や保存が別のキャラを指すようになるため。
        [SerializeField, Tooltip("編成と交代で引く識別子。ログと保存にも使う。空なら編成に入れられない")]
        private string _id = string.Empty;

        [SerializeField, Tooltip("表示名のキー。文言は表示側が引く")]
        private string _nameKey = string.Empty;

        [SerializeField, Min(1), Tooltip("最大体力")]
        private int _maxHealth = DefaultMaxHealth;

        [SerializeField, Tooltip("持つ武器と能力の組み合わせ")]
        private LoadoutDefinition _loadout;

        [SerializeField, Tooltip("移動の調整値。空ならシーンのプレイヤーの調整値のまま")]
        private MotorSettings _motorSettings;

        [SerializeField, Tooltip("体の見た目。空なら仮の体 (PlayerMockBody) を Body Color の色で描く")]
        private GameObject _visualPrefab;

        [SerializeField, Tooltip("見た目が空のときの仮の体の色")]
        private Color _bodyColor = PlayerMockBody.BodyColor;

        public string Id
        {
            get => _id ?? string.Empty;
            set => _id = value ?? string.Empty;
        }

        public string NameKey
        {
            get => _nameKey;
            set => _nameKey = value ?? string.Empty;
        }

        public int MaxHealth
        {
            get => _maxHealth;
            set => _maxHealth = value;
        }

        public LoadoutDefinition Loadout
        {
            get => _loadout;
            set => _loadout = value;
        }

        public MotorSettings MotorSettings
        {
            get => _motorSettings;
            set => _motorSettings = value;
        }

        public GameObject VisualPrefab
        {
            get => _visualPrefab;
            set => _visualPrefab = value;
        }

        public Color BodyColor
        {
            get => _bodyColor;
            set => _bodyColor = value;
        }

        public IReadOnlyList<WeaponDefinition> WeaponDefinitions()
        {
            var loadout = RequireLoadout();
            try
            {
                loadout.ToSpecs();
            }
            catch (WeaponDefinitionException e)
            {
                throw new CharacterDefinitionException($"character '{SourceName()}' has an invalid loadout: {e.Message}", e);
            }

            var slots = loadout.Slots;
            var weapons = new WeaponDefinition[slots.Count];
            for (var i = 0; i < weapons.Length; i++)
            {
                weapons[i] = slots[i].Weapon;
            }

            return weapons;
        }

        // 空の要素は AbilityHost のその枠を空にするので詰めずに残し、枠の数を超えた分は付けられないので外す。
        public IReadOnlyList<AbilityDefinition> AbilityDefinitions()
        {
            var abilities = RequireLoadout().Abilities;
            var count = Math.Min(abilities.Count, AbilityHost.SlotCount);
            var result = new AbilityDefinition[count];
            for (var i = 0; i < count; i++)
            {
                // 破棄されたアセットや参照切れも Unity の == null で空として扱う。
                result[i] = abilities[i] != null ? abilities[i] : null;
            }

            return result;
        }

        // 交代の途中で投げて半端な体を残さないよう、編成を作るときに使うものをすべて確かめる。
        public RosterMember ToMember()
        {
            var source = SourceName();
            if (string.IsNullOrWhiteSpace(Id))
            {
                throw new CharacterDefinitionException($"character '{source}' has no id");
            }

            if (_maxHealth <= 0)
            {
                throw new CharacterDefinitionException($"character '{source}' max health must be positive (got {_maxHealth})");
            }

            WeaponDefinitions();
            if (_motorSettings != null)
            {
                try
                {
                    MotorSettings.Resolve(_motorSettings);
                }
                catch (ArgumentOutOfRangeException e)
                {
                    throw new CharacterDefinitionException($"character '{source}' has invalid motor settings: {e.Message}", e);
                }
            }

            var specs = new List<AbilitySpec>();
            foreach (var ability in AbilityDefinitions())
            {
                if (ability == null)
                {
                    continue;
                }

                try
                {
                    specs.Add(ability.ToSpec());
                }
                catch (AbilityDefinitionException e)
                {
                    throw new CharacterDefinitionException($"character '{source}': {e.Message}", e);
                }
            }

            try
            {
                return new RosterMember(Id, _maxHealth, specs);
            }
            catch (ArgumentException e)
            {
                throw new CharacterDefinitionException($"character '{source}' is invalid: {e.Message}", e);
            }
        }

        // メンバーは空の枠を持たない (RosterMember は null の能力を断る) ので、定義の並びに合わせて空の所へ null を挟み直す。
        public IReadOnlyList<AbilitySlot> SlotsFor(RosterMember member)
        {
            if (member == null)
            {
                throw new ArgumentNullException(nameof(member));
            }

            var definitions = AbilityDefinitions();
            var slots = new AbilitySlot[definitions.Count];
            var next = 0;
            for (var i = 0; i < slots.Length; i++)
            {
                if (definitions[i] == null)
                {
                    continue;
                }

                if (next >= member.Abilities.Count)
                {
                    throw new CharacterDefinitionException($"character '{SourceName()}' has more abilities than member '{member.Id}' holds");
                }

                slots[i] = member.Abilities[next++];
            }

            return slots;
        }

        private LoadoutDefinition RequireLoadout()
        {
            // 破棄されたアセットや参照切れも Unity の == null で拾う。
            if (_loadout == null)
            {
                throw new CharacterDefinitionException($"character '{SourceName()}' has no loadout");
            }

            return _loadout;
        }

        private string SourceName()
        {
            return string.IsNullOrEmpty(name) ? "(unnamed character)" : name;
        }
    }
}
