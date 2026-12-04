using System;
using System.Collections.Generic;
using GameKit.Core;
using UnityEngine;

namespace Shooter.Runtime
{
    // 能力値から引く耐性 (statId) は書かせない。被弾する側 (Damageable) は能力値の表を持たないので、書いても効かない値になる。
    [Serializable]
    public sealed class DamageResistanceSettings
    {
        [SerializeField, Tooltip("耐性を持つダメージの属性の Id (Resources/Tuning/damage-types の damageTypes の 1 つ)")]
        private string _damageTypeId = DamageTypeSpec.DefaultDamageTypeId;

        [SerializeField, Tooltip("Multiplier ならダメージに掛ける倍率 (0.5 で半分、0 で効かない)。Reduction ならダメージから引く量")]
        private DamageResistanceKind _kind = DamageResistanceKind.Multiplier;

        [SerializeField, Tooltip("倍率か引く量")]
        private float _value = DamageResistance.DefaultMultiplier;

        public DamageResistanceSettings()
        {
        }

        public DamageResistanceSettings(string damageTypeId, DamageResistanceKind kind, float value)
        {
            _damageTypeId = damageTypeId ?? string.Empty;
            _kind = kind;
            _value = value;
        }

        public string DamageTypeId { get => _damageTypeId ?? string.Empty; set => _damageTypeId = value ?? string.Empty; }

        public DamageResistanceKind Kind { get => _kind; set => _kind = value; }

        public float Value { get => _value; set => _value = value; }

        public DamageResistance ToSpec()
        {
            return new DamageResistance(DamageTypeId, _kind, _value);
        }

        public static DamageResistanceSet ToSet(IReadOnlyList<DamageResistanceSettings> settings)
        {
            if (settings == null || settings.Count == 0)
            {
                return DamageResistanceSet.None;
            }

            var resistances = new DamageResistance[settings.Count];
            for (var i = 0; i < resistances.Length; i++)
            {
                var entry = settings[i] ?? throw new ArgumentException(nameof(settings) + " must not contain null", nameof(settings));
                resistances[i] = entry.ToSpec();
            }

            return new DamageResistanceSet(resistances);
        }

        public static DamageResistanceSettings[] From(DamageResistanceSet set)
        {
            if (set == null)
            {
                throw new ArgumentNullException(nameof(set));
            }

            var settings = new DamageResistanceSettings[set.Resistances.Count];
            for (var i = 0; i < settings.Length; i++)
            {
                var resistance = set.Resistances[i];
                if (resistance.FromStat)
                {
                    throw new ArgumentException(
                        "the resistance to '" + resistance.DamageTypeId + "' reads the stat '" + resistance.StatId + "', which a Damageable has no stat sheet for",
                        nameof(set));
                }

                settings[i] = new DamageResistanceSettings(resistance.DamageTypeId, resistance.Kind, resistance.Value);
            }

            return settings;
        }
    }
}
