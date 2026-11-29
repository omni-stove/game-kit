using GameKit.Core;

namespace GameKit.Samples.Minimal
{
    public static class MinimalFactions
    {
        public const string PlayerId = "minimal.player";
        public const string EnemyId = "minimal.enemy";
        public const string AllyId = "minimal.ally";

        public static FactionTable Default { get; } = new FactionTable(
            new[]
            {
                new FactionSpec(PlayerId),
                new FactionSpec(EnemyId),
                new FactionSpec(AllyId),
            },
            new[]
            {
                new FactionRelationRule(PlayerId, EnemyId, FactionRelation.Hostile),
                new FactionRelationRule(PlayerId, AllyId, FactionRelation.Friendly),
            });
    }
}
