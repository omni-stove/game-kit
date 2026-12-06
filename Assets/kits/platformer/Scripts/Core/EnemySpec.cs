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
            Id = ExitSpec.Required(id, nameof(id));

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

        // 歩く・追う速さ。0 なら動かない。
        public float MoveSpeed { get; }

        // 触れた自機が受けるダメージ。0 なら触れても何も起きない。
        public int ContactDamage { get; }

        // 撃つ弾の速さ。撃つかどうかは動きの木 (shoot) が決める。
        public float ShotSpeed { get; }

        public int ShotDamage { get; }

        // 撃ってから次に撃てるまでの秒数。
        public float ShotCooldownSeconds { get; }

        // 弾が消えるまでに進む長さ。
        public float ShotRange { get; }

        // 弾の当たりの四角の 1 辺。
        public float ShotSize { get; }
    }
}
