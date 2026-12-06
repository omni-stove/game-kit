using System;
using System.Collections.Generic;

namespace GameKit.Core
{
    public sealed class RosterMember
    {
        private readonly AbilitySlot[] _abilities;

        public RosterMember(string id, int maxHealth, IReadOnlyList<AbilitySpec> abilities)
            : this(id, maxHealth, maxHealth, abilities)
        {
        }

        public RosterMember(string id, int maxHealth, int health, IReadOnlyList<AbilitySpec> abilities)
        {
            Id = SpecLists.Id(id, nameof(id));
            if (maxHealth <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(maxHealth), maxHealth, "maxHealth must be positive");
            }

            if (health < 0 || health > maxHealth)
            {
                throw new ArgumentOutOfRangeException(nameof(health), health, "health must be between 0 and maxHealth");
            }

            if (abilities == null)
            {
                throw new ArgumentNullException(nameof(abilities));
            }

            _abilities = new AbilitySlot[abilities.Count];
            for (var i = 0; i < _abilities.Length; i++)
            {
                if (abilities[i] == null)
                {
                    throw new ArgumentException("abilities[" + i + "] must not be null", nameof(abilities));
                }

                _abilities[i] = new AbilitySlot(abilities[i]);
            }

            MaxHealth = maxHealth;
            Health = health;
        }

        public event Action HealthChanged;

        public string Id { get; }

        public int MaxHealth { get; }

        public int Health { get; private set; }

        public bool IsDown => Health == 0;

        // 交代のたびに作り直すとクールダウンと回数が捨てられるので、メンバーが同じ枠を持ち続け、使う側にはこのインスタンスを渡す。
        public IReadOnlyList<AbilitySlot> Abilities => _abilities;

        // HP は出ている間は使う側 (shooter の Damageable) が減らすので、ここでは増減を計算せず、その結果を流し込む口だけを持つ。
        public void SetHealth(int health)
        {
            if (health < 0 || health > MaxHealth)
            {
                throw new ArgumentOutOfRangeException(nameof(health), health, "health must be between 0 and MaxHealth");
            }

            if (health == Health)
            {
                return;
            }

            Health = health;
            HealthChanged?.Invoke();
        }

        internal void TickAbilities(float deltaSeconds)
        {
            foreach (var slot in _abilities)
            {
                slot.Tick(deltaSeconds);
            }
        }
    }
}
