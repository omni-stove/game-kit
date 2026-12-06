using System;
using System.Collections.Generic;
using GameKit.Core;
using UnityEngine;

namespace Shooter.Runtime
{
    [Serializable]
    public sealed class DamagePartSettings
    {
        // Unity は float? を保存できないので、「書いていない」を負の値で表す。
        public const float SameBrokenMultiplier = -1f;

        [SerializeField, Tooltip("部位の Id。この Damageable の Hitbox の Part Id に書く")]
        private string _id = string.Empty;

        [SerializeField, Min(0f), Tooltip("この部位に当たったときにダメージに掛ける倍率 (2 で倍、0.5 で半分)")]
        private float _multiplier = DamagePart.DefaultMultiplier;

        [SerializeField, Min(0), Tooltip("壊れるまでに受けるダメージ。0 なら壊れない")]
        private int _durability = DamagePart.DefaultDurability;

        [SerializeField, Tooltip("壊れた後に掛ける倍率。負なら Multiplier のまま")]
        private float _brokenMultiplier = SameBrokenMultiplier;

        public DamagePartSettings()
        {
        }

        public DamagePartSettings(string id, float multiplier, int durability = DamagePart.DefaultDurability, float brokenMultiplier = SameBrokenMultiplier)
        {
            _id = id ?? string.Empty;
            _multiplier = multiplier;
            _durability = durability;
            _brokenMultiplier = brokenMultiplier;
        }

        public string Id { get => _id ?? string.Empty; set => _id = value ?? string.Empty; }

        public float Multiplier { get => _multiplier; set => _multiplier = value; }

        public int Durability { get => _durability; set => _durability = value; }

        public float BrokenMultiplier { get => _brokenMultiplier; set => _brokenMultiplier = value; }

        public DamagePart ToSpec()
        {
            return new DamagePart(Id, _multiplier, _durability, _brokenMultiplier < 0f ? (float?)null : _brokenMultiplier);
        }

        public static DamagePartSet ToSet(IReadOnlyList<DamagePartSettings> settings)
        {
            if (settings == null || settings.Count == 0)
            {
                return DamagePartSet.None;
            }

            var parts = new DamagePart[settings.Count];
            for (var i = 0; i < parts.Length; i++)
            {
                var entry = settings[i] ?? throw new ArgumentException(nameof(settings) + " must not contain null", nameof(settings));
                parts[i] = entry.ToSpec();
            }

            return new DamagePartSet(parts);
        }

        public static DamagePartSettings[] From(DamagePartSet set)
        {
            if (set == null)
            {
                throw new ArgumentNullException(nameof(set));
            }

            var settings = new DamagePartSettings[set.Parts.Count];
            for (var i = 0; i < settings.Length; i++)
            {
                var part = set.Parts[i];
                settings[i] = new DamagePartSettings(part.Id, part.Multiplier, part.Durability, part.BrokenMultiplier);
            }

            return settings;
        }
    }
}
