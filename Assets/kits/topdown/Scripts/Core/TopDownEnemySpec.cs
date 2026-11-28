using System;
using GameKit.Core;

namespace TopDown.Core
{
    // 敵の種類。名前・見た目・動きは表示の文や型を持たず、キーの文字列 (nameKey・visualId・behaviorId) で引かせる。
    public sealed class TopDownEnemySpec
    {
        public const int DefaultMaxHealth = 50;
        public const float DefaultRadius = 0.45f;
        public const float DefaultHeight = 1.6f;
        public const float DefaultMoveSpeed = 3f;
        public const float DefaultAttackRange = 1.4f;
        public const float DefaultAttackArcDegrees = 90f;
        public const int DefaultAttackDamage = 10;
        public const float DefaultAttackWindupSeconds = 0.45f;
        public const float DefaultAttackCooldownSeconds = 1.2f;

        public static readonly TopDownAttackSpec DefaultAttack = new TopDownAttackSpec(
            DefaultAttackRange, DefaultAttackArcDegrees, DefaultAttackDamage, DefaultAttackWindupSeconds, DefaultAttackCooldownSeconds);

        public TopDownEnemySpec(
            string id,
            string behaviorId = null,
            string nameKey = null,
            string visualId = null,
            int maxHealth = DefaultMaxHealth,
            float radius = DefaultRadius,
            float height = DefaultHeight,
            float moveSpeed = DefaultMoveSpeed,
            TopDownAttackSpec attack = null)
        {
            Id = SpecGuard.ReferenceId(id);
            if (Id.Length == 0)
            {
                throw new ArgumentException("id must not be empty", nameof(id));
            }

            // 動きを書かなければ種類と同じ Id の木を使う。種類ごとに木を 1 本書く素直な形を、書き足しなしで通すため。
            var behavior = SpecGuard.ReferenceId(behaviorId);
            BehaviorId = behavior.Length == 0 ? Id : behavior;
            NameKey = SpecGuard.NameKey(nameKey);
            VisualId = SpecGuard.ReferenceId(visualId);
            MaxHealth = SpecGuard.AtLeast(maxHealth, 1, nameof(maxHealth));
            Radius = SpecGuard.PositiveFinite(radius, nameof(radius));
            Height = SpecGuard.PositiveFinite(height, nameof(height));
            if (Height < Radius * 2f)
            {
                throw new ArgumentOutOfRangeException(nameof(height), height, "height must be at least twice radius");
            }

            MoveSpeed = SpecGuard.NonNegativeFinite(moveSpeed, nameof(moveSpeed));
            Attack = attack ?? DefaultAttack;
        }

        public string Id { get; }

        public string BehaviorId { get; }

        public string NameKey { get; }

        public string VisualId { get; }

        public int MaxHealth { get; }

        public float Radius { get; }

        public float Height { get; }

        public float MoveSpeed { get; }

        public TopDownAttackSpec Attack { get; }
    }
}
