using GameKit.Core;

namespace Platformer.Core
{
    // 敵の種類。名前・見た目・動きは表示の文や型を持たず、キーの文字列 (nameKey・visualId・behaviorId) で引かせる。
    // 引数名を JSON の項目名と同じにするのは、SpecJsonReader が断った引数名からどの項目の誤りかを示すため。
    public sealed class EnemySpec
    {
        public const int DefaultMaxHealth = 2;
        public const float DefaultWidth = 0.9f;
        public const float DefaultHeight = 0.9f;
        public const float DefaultMoveSpeed = 2f;
        public const int DefaultContactDamage = 1;
        public const float DefaultShotSpeed = 7f;
        public const int DefaultShotDamage = 1;
        public const float DefaultShotCooldownSeconds = 1.5f;
        public const float DefaultShotRange = 12f;
        public const float DefaultShotSize = 0.3f;

        public EnemySpec(
            string id,
            string behaviorId = null,
            string nameKey = null,
            string visualId = null,
            int maxHealth = DefaultMaxHealth,
            float width = DefaultWidth,
            float height = DefaultHeight,
            float moveSpeed = DefaultMoveSpeed,
            int contactDamage = DefaultContactDamage,
            float shotSpeed = DefaultShotSpeed,
            int shotDamage = DefaultShotDamage,
            float shotCooldownSeconds = DefaultShotCooldownSeconds,
            float shotRange = DefaultShotRange,
            float shotSize = DefaultShotSize)
        {
            Id = SpecGuard.RequiredReferenceId(id, nameof(id));

            // 動きを書かなければ種類と同じ Id の木を使う。種類ごとに木を 1 本書く素直な形を、書き足しなしで通すため。
            var behavior = SpecGuard.ReferenceId(behaviorId);
            BehaviorId = behavior.Length == 0 ? Id : behavior;
            NameKey = SpecGuard.NameKey(nameKey);
            VisualId = SpecGuard.ReferenceId(visualId);
            MaxHealth = SpecGuard.AtLeast(maxHealth, 1, nameof(maxHealth));
            Width = SpecGuard.PositiveFinite(width, nameof(width));
            Height = SpecGuard.PositiveFinite(height, nameof(height));
            MoveSpeed = SpecGuard.NonNegativeFinite(moveSpeed, nameof(moveSpeed));
            ContactDamage = SpecGuard.NonNegative(contactDamage, nameof(contactDamage));
            ShotSpeed = SpecGuard.PositiveFinite(shotSpeed, nameof(shotSpeed));
            ShotDamage = SpecGuard.NonNegative(shotDamage, nameof(shotDamage));
            ShotCooldownSeconds = SpecGuard.NonNegativeFinite(shotCooldownSeconds, nameof(shotCooldownSeconds));
            ShotRange = SpecGuard.PositiveFinite(shotRange, nameof(shotRange));
            ShotSize = SpecGuard.PositiveFinite(shotSize, nameof(shotSize));
        }

        public string Id { get; }

        public string BehaviorId { get; }

        public string NameKey { get; }

        public string VisualId { get; }

        public int MaxHealth { get; }

        public float Width { get; }

        public float Height { get; }

        public float MoveSpeed { get; }

        public int ContactDamage { get; }

        public float ShotSpeed { get; }

        public int ShotDamage { get; }

        public float ShotCooldownSeconds { get; }

        public float ShotRange { get; }

        public float ShotSize { get; }
    }
}
