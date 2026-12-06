using System;
using System.Collections.Generic;
using GameKit.Core;

namespace Shmup.Core
{
    public static class EnemyJson
    {
        public const string ResourcePath = "Shmup/enemies";

        public const string EnemiesItem = "enemies";

        public const string IdItem = "id";
        public const string NameKeyItem = "nameKey";
        public const string VisualIdItem = "visualId";
        public const string RadiusItem = "radius";
        public const string SpeedItem = "speed";
        public const string ScoreItem = "score";
        public const string HealthItem = "health";
        public const string PatternIdItem = "patternId";
        public const string RestItem = "rest";
        public const string PhasesItem = "phases";

        public const string SecondsItem = "seconds";

        private const string _kind = "shmup enemy JSON";

        public static IReadOnlyList<string> ItemNames { get; } = new[] { EnemiesItem };

        public static IReadOnlyList<string> EnemyItemNames { get; } = new[]
        {
            IdItem, NameKeyItem, VisualIdItem, RadiusItem, SpeedItem, ScoreItem, HealthItem, PatternIdItem, RestItem, PhasesItem,
        };

        public static IReadOnlyList<string> PhaseItemNames { get; } = new[] { HealthItem, PatternIdItem, SecondsItem, RestItem };

        // 1 段だけの敵を短く書けるよう、health・patternId・rest を種類に直に書けば 1 段として読む。段を分けるボスは phases に並べる。
        private static readonly string[] _singlePhaseItems = { HealthItem, PatternIdItem, RestItem };

        // enemies を書かなければ、空の一覧ではなく既定の種類と読む。空にすると stage.json の敵がどれも引けず、内容ごと既定値に戻ってしまうため。
        public static EnemyCatalog Parse(string text, string sourceName)
        {
            return SpecJsonReader.Read(text, sourceName, _kind, ItemNames, fields =>
            {
                var kinds = SpecJsonReader.ReadList(fields, EnemiesItem, EnemyItemNames, ReadKind);
                if (kinds == null)
                {
                    return EnemyCatalog.Default;
                }

                var ids = new HashSet<string>(StringComparer.Ordinal);
                for (var i = 0; i < kinds.Count; i++)
                {
                    if (!ids.Add(kinds[i].Id))
                    {
                        throw fields.Rejected(fields.ElementPath(EnemiesItem, i) + "." + IdItem, "id '" + kinds[i].Id + "' is used by more than one enemy kind");
                    }
                }

                return SpecJsonReader.Build(fields, ItemNames, () => new EnemyCatalog(kinds));
            });
        }

        private static EnemySpec ReadKind(ServerDataJson.Fields fields)
        {
            var id = SpecJsonReader.RequireText(fields, IdItem);
            List<PhaseSpec> phases;
            if (fields.Has(PhasesItem))
            {
                // 両方を書くとどちらを使うか分からないので、黙ってどちらかを捨てずに断る。
                foreach (var item in _singlePhaseItems)
                {
                    if (fields.Has(item))
                    {
                        throw fields.Rejected(fields.ItemPath(item), "'" + item + "' goes inside each of the phases when '" + PhasesItem + "' is written");
                    }
                }

                phases = SpecJsonReader.ReadList(fields, PhasesItem, PhaseItemNames, ReadPhase);
            }
            else
            {
                phases = new List<PhaseSpec>
                {
                    new PhaseSpec(
                        fields.ReadInt(HealthItem, PhaseSpec.DefaultHealth),
                        fields.ReadString(PatternIdItem, null),
                        PhaseSpec.DefaultSeconds,
                        fields.ReadFloat(RestItem, PhaseSpec.DefaultRest)),
                };
            }

            return new EnemySpec(
                id,
                phases,
                fields.ReadString(NameKeyItem, null),
                fields.ReadString(VisualIdItem, null),
                fields.ReadFloat(RadiusItem, EnemySpec.DefaultRadius),
                fields.ReadFloat(SpeedItem, EnemySpec.DefaultSpeed),
                fields.ReadInt(ScoreItem, EnemySpec.DefaultScore));
        }

        private static PhaseSpec ReadPhase(ServerDataJson.Fields fields)
        {
            return new PhaseSpec(
                fields.ReadInt(HealthItem, PhaseSpec.DefaultHealth),
                fields.ReadString(PatternIdItem, null),
                fields.ReadFloat(SecondsItem, PhaseSpec.DefaultSeconds),
                fields.ReadFloat(RestItem, PhaseSpec.DefaultRest));
        }
    }
}
