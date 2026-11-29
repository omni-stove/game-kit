using System.Collections.Generic;

namespace GameKit.Core
{
    public sealed class AchievementSpec
    {
        // 既定はどのジャンルにもある統計 (キル・試合・勝利) だけにし、ジャンルの統計を指す実績はゲームが JSON に書く。
        public static IReadOnlyList<AchievementDefinition> DefaultAchievements { get; } = new[]
        {
            new AchievementDefinition("first-blood", "achievement.first-blood", "achievement.first-blood.description", PlayerStat.Kills, 1),
            new AchievementDefinition("veteran", "achievement.veteran", "achievement.veteran.description", PlayerStat.MatchesPlayed, 25),
            new AchievementDefinition("victor", "achievement.victor", "achievement.victor.description", PlayerStat.MatchesWon, 10),
        };

        public static AchievementSpec Default { get; } = new AchievementSpec();

        public AchievementSpec(IReadOnlyList<AchievementDefinition> achievements = null)
        {
            Achievements = achievements == null ? DefaultAchievements : SpecLists.UniqueById(achievements, a => a.Id, nameof(achievements));
        }

        public IReadOnlyList<AchievementDefinition> Achievements { get; }

        public AchievementDefinition Find(string id)
        {
            return SpecLists.FindById(Achievements, a => a.Id, id);
        }
    }

    public sealed class AchievementDefinition
    {
        public const bool DefaultHidden = false;

        // stat は PlayerStat の Id か、ゲームが数える統計の Id。知らない Id も断らないのは、数えるのがゲームの記録係だから。
        public AchievementDefinition(string id, string nameKey, string descriptionKey, string stat, int target, bool hidden = DefaultHidden)
        {
            Id = SpecLists.Id(id, nameof(id));
            DisplayNameKey = SpecGuard.NameKey(nameKey);
            DescriptionKey = SpecGuard.NameKey(descriptionKey);
            Stat = PlayerStat.Require(stat, nameof(stat));
            Target = SpecGuard.AtLeast(target, 1, nameof(target));
            Hidden = hidden;
        }

        public string Id { get; }

        public string DisplayNameKey { get; }

        public string DescriptionKey { get; }

        public string Stat { get; }

        public int Target { get; }

        public bool Hidden { get; }
    }
}
