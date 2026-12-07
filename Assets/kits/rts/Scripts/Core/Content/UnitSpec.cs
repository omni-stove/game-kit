using System.Collections.Generic;
using GameKit.Core;

namespace Rts.Core
{
    // ユニットの種類。攻撃・採集・生産の値は、それを足す命令や仕組みが自分のデータで持つ。ここには、どの命令にも要る体の値だけを置く。
    public sealed class UnitSpec
    {
        public const string WorkerId = "worker";
        public const string SoldierId = "soldier";
        public const string ArcherId = "archer";
        public const string RiderId = "rider";

        public const int DefaultMaxHealth = 50;
        public const float DefaultSpeed = 2.5f;
        public const float DefaultRadius = 0.35f;

        public UnitSpec(
            string id,
            string nameKey = null,
            string visualId = null,
            int maxHealth = DefaultMaxHealth,
            float speed = DefaultSpeed,
            float radius = DefaultRadius)
        {
            Id = SpecLists.Id(id, nameof(id));
            NameKey = SpecGuard.NameKey(nameKey);
            VisualId = SpecGuard.ReferenceId(visualId);
            MaxHealth = SpecGuard.AtLeast(maxHealth, 1, nameof(maxHealth));
            Speed = SpecGuard.NonNegativeFinite(speed, nameof(speed));

            // 半径がマスの半分を超えると、1 マスの通り道を抜けられなくなる。
            if (!(radius > 0f && radius <= 0.5f))
            {
                throw new System.ArgumentOutOfRangeException(nameof(radius), radius, nameof(radius) + " must be greater than 0 and at most 0.5 (half a cell)");
            }

            Radius = radius;
        }

        public static IdTable<UnitSpec> Defaults { get; } = Create(new[]
        {
            new UnitSpec(WorkerId, "rts.unit.worker", "rts.unit.worker", maxHealth: 40, speed: 2.5f, radius: 0.3f),
            new UnitSpec(SoldierId, "rts.unit.soldier", "rts.unit.soldier", maxHealth: 60, speed: 2.75f, radius: 0.35f),
            new UnitSpec(ArcherId, "rts.unit.archer", "rts.unit.archer", maxHealth: 45, speed: 2.5f, radius: 0.3f),
            new UnitSpec(RiderId, "rts.unit.rider", "rts.unit.rider", maxHealth: 90, speed: 4f, radius: 0.4f),
        });

        public string Id { get; }

        public string NameKey { get; }

        public string VisualId { get; }

        public int MaxHealth { get; }

        // 1 秒に進むマスの数。
        public float Speed { get; }

        // マスの幅を 1 とした体の半径。
        public float Radius { get; }

        public static IdTable<UnitSpec> Create(IReadOnlyList<UnitSpec> units)
        {
            return new IdTable<UnitSpec>(units, unit => unit.Id, UnitsJson.UnitsItem, false);
        }
    }
}
