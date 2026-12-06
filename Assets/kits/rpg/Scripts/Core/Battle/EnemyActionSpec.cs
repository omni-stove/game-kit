using System;
using GameKit.Core;

namespace Rpg.Core
{
    // 条件の HP は最大 HP に対する割合で、両端を含む。untilTurn が 0 なら何ターン目まででも選ぶ。
    public sealed class EnemyActionSpec
    {
        public const float DefaultWeight = 1f;
        public const float DefaultMinHpFraction = 0f;
        public const float DefaultMaxHpFraction = 1f;
        public const int DefaultFromTurn = 1;
        public const int DefaultUntilTurn = 0;

        public EnemyActionSpec(
            BattleCommand command,
            string skillId = null,
            float weight = DefaultWeight,
            float minHpFraction = DefaultMinHpFraction,
            float maxHpFraction = DefaultMaxHpFraction,
            int fromTurn = DefaultFromTurn,
            int untilTurn = DefaultUntilTurn)
        {
            Command = SpecGuard.Defined(command, nameof(command));

            // 敵は所持品を持たず、逃げると勝ち負けの付かないまま戦闘が終わるので、選べるのは攻撃・スキル・防御だけにする。
            if (command == BattleCommand.Item || command == BattleCommand.Escape)
            {
                throw new ArgumentException(nameof(command) + " must be " + BattleCommand.Attack + ", " + BattleCommand.Skill + " or " + BattleCommand.Guard, nameof(command));
            }

            SkillId = SpecGuard.ReferenceId(skillId);
            if (command == BattleCommand.Skill && SkillId.Length == 0)
            {
                throw new ArgumentException(nameof(skillId) + " must name a skill when " + nameof(command) + " is " + command, nameof(skillId));
            }

            // スキルを使わない行動に書いた Id は読まれないので、効くと思わせないよう断る。
            if (command != BattleCommand.Skill && SkillId.Length > 0)
            {
                throw new ArgumentException(nameof(skillId) + " must be empty when " + nameof(command) + " is " + command, nameof(skillId));
            }

            Weight = SpecGuard.PositiveFinite(weight, nameof(weight));
            MinHpFraction = SpecGuard.Fraction(minHpFraction, nameof(minHpFraction));
            MaxHpFraction = SpecGuard.Fraction(maxHpFraction, nameof(maxHpFraction));
            if (MaxHpFraction < MinHpFraction)
            {
                throw new ArgumentOutOfRangeException(nameof(maxHpFraction), maxHpFraction, nameof(maxHpFraction) + " must not be below " + nameof(minHpFraction));
            }

            FromTurn = SpecGuard.AtLeast(fromTurn, 1, nameof(fromTurn));
            UntilTurn = SpecGuard.NonNegative(untilTurn, nameof(untilTurn));
            if (UntilTurn != 0 && UntilTurn < FromTurn)
            {
                throw new ArgumentOutOfRangeException(nameof(untilTurn), untilTurn, nameof(untilTurn) + " must be 0 or not below " + nameof(fromTurn));
            }
        }

        public BattleCommand Command { get; }

        public string SkillId { get; }

        public float Weight { get; }

        public float MinHpFraction { get; }

        public float MaxHpFraction { get; }

        public int FromTurn { get; }

        public int UntilTurn { get; }

        public bool Allows(float hpFraction, int turn)
        {
            return hpFraction >= MinHpFraction
                && hpFraction <= MaxHpFraction
                && turn >= FromTurn
                && (UntilTurn == 0 || turn <= UntilTurn);
        }
    }
}
