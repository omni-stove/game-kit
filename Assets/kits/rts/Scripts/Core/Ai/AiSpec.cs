using System;
using GameKit.Core;

namespace Rts.Core
{
    // AI の難しさの一覧と、ゲームが選ばなかったときの難しさ。
    public sealed class AiSpec
    {
        public const string EasyId = "easy";
        public const string NormalId = "normal";
        public const string HardId = "hard";
        public const string DefaultDifficultyId = NormalId;

        private static readonly string[] _hardBuildOrder = { BuildingSpec.BarracksId, BuildingSpec.BarracksId };

        public AiSpec(string defaultDifficultyId = DefaultDifficultyId, Catalog<AiDifficultySpec> difficulties = null)
        {
            Difficulties = difficulties ?? DefaultDifficulties;
            DefaultDifficulty = SpecLists.Id(defaultDifficultyId, nameof(defaultDifficultyId));
            if (!Difficulties.Contains(DefaultDifficulty))
            {
                throw new ArgumentException(
                    nameof(defaultDifficultyId) + " '" + DefaultDifficulty + "' is not in the difficulties (known: "
                    + string.Join(", ", RtsJson.IdsOf(Difficulties)) + ")",
                    nameof(defaultDifficultyId));
            }
        }

        public static Catalog<AiDifficultySpec> DefaultDifficulties { get; } = AiDifficultySpec.Create(new[]
        {
            new AiDifficultySpec(
                EasyId,
                "rts.ai.easy",
                reactionSeconds: 3f,
                unitMix: new[] { new AiMixSpec(UnitSpec.WorkerId, 3f), new AiMixSpec(UnitSpec.SoldierId, 1f) },
                scoutSeconds: 90f,
                attackArmySize: 3,
                attackIntervalSeconds: 240f,
                retreatHealth: 0.5f),
            new AiDifficultySpec(NormalId, "rts.ai.normal"),
            new AiDifficultySpec(
                HardId,
                "rts.ai.hard",
                reactionSeconds: 0.5f,
                buildOrder: _hardBuildOrder,
                unitMix: new[] { new AiMixSpec(UnitSpec.WorkerId, 1f), new AiMixSpec(UnitSpec.SoldierId, 3f) },
                scoutSeconds: 15f,
                attackArmySize: 5,
                attackIntervalSeconds: 30f,
                retreatHealth: 0.1f,
                defendRadius: 10f),
        });

        public static AiSpec Default { get; } = new AiSpec();

        public string DefaultDifficulty { get; }

        public Catalog<AiDifficultySpec> Difficulties { get; }

        // null なら既定の難しさ。
        public AiDifficultySpec Find(string difficultyId = null)
        {
            return Difficulties.Find(difficultyId ?? DefaultDifficulty);
        }
    }
}
