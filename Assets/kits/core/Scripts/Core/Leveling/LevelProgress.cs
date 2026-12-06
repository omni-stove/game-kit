using System;

namespace GameKit.Core
{
    public sealed class LevelProgress
    {
        public LevelProgress(LevelCurveSpec curve, long experience = 0L)
        {
            Curve = curve ?? throw new ArgumentNullException(nameof(curve));
            if (experience < 0L)
            {
                throw new ArgumentOutOfRangeException(nameof(experience), experience, nameof(experience) + " must not be negative");
            }

            // 上限を下げた版で古い保存を読んでも読み込みを止めないよう、断らずに上限の分へ詰める。
            Experience = Math.Min(experience, curve.TotalExperienceFor(curve.MaxLevel));
            Level = curve.LevelFor(Experience);
        }

        public event Action<int, int> LevelChanged;

        public LevelCurveSpec Curve { get; }

        public int Level { get; private set; }

        public long Experience { get; private set; }

        public bool IsMaxLevel => Level == Curve.MaxLevel;

        public long ExperienceToNextLevel => IsMaxLevel ? 0L : Curve.TotalExperienceFor(Level + 1) - Experience;

        public int AddExperience(long amount)
        {
            if (amount < 0L)
            {
                throw new ArgumentOutOfRangeException(nameof(amount), amount, nameof(amount) + " must not be negative");
            }

            // 上限に着いた後も貯めると、上限を上げた版で読み直したときに一度に何段も上がるので、上限の分で止める。
            var cap = Curve.TotalExperienceFor(Curve.MaxLevel);
            Experience = amount >= cap - Experience ? cap : Experience + amount;
            var from = Level;
            Level = Curve.LevelFor(Experience);
            if (Level != from)
            {
                LevelChanged?.Invoke(from, Level);
            }

            return Level - from;
        }
    }
}
