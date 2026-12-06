using GameKit.Core;

namespace Brawler.Core
{
    // 引数名を JSON の項目名と同じにするのは、SpecJsonReader が断った引数名からどの項目の誤りかを示すため。
    public sealed class EnemySpec
    {
        public const int DefaultHealth = 30;
        public const string DefaultAttack = MoveCatalog.DefaultLightId;
        public const float DefaultSpeedScale = 0.6f;
        public const bool DefaultGrabbable = true;
        public const int DefaultScore = 100;
        public const int DefaultAttackInterval = 60;

        public EnemySpec(
            string id,
            int health = DefaultHealth,
            string attack = DefaultAttack,
            float speedScale = DefaultSpeedScale,
            bool grabbable = DefaultGrabbable,
            int score = DefaultScore,
            int attackInterval = DefaultAttackInterval,
            string nameKey = null)
        {
            Id = SpecLists.Id(id, nameof(id));
            Health = SpecGuard.AtLeast(health, 1, nameof(health));
            Attack = SpecLists.Id(attack, nameof(attack));
            SpeedScale = SpecGuard.PositiveFinite(speedScale, nameof(speedScale));
            Grabbable = grabbable;
            Score = SpecGuard.NonNegative(score, nameof(score));
            AttackInterval = SpecGuard.AtLeast(attackInterval, 1, nameof(attackInterval));
            NameKey = SpecGuard.NameKey(nameKey);
        }

        public string Id { get; }

        public int Health { get; }

        public string Attack { get; }

        // 速さを直に書かせず調整値への倍率にするのは、調整値の歩く速さを変えたときに敵が自機より速くならないようにするため。
        public float SpeedScale { get; }

        public bool Grabbable { get; }

        public int Score { get; }

        // 権利を持つ敵が切れ目なく殴り続けると自機が抜け出せないので、技を出してから次を出すまでこのフレーム数だけ空ける。
        public int AttackInterval { get; }

        public string NameKey { get; }
    }
}
