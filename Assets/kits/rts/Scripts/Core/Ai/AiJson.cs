using System;
using System.Collections.Generic;
using GameKit.Core;

namespace Rts.Core
{
    public static class AiJson
    {
        public const string DefaultDifficultyIdItem = "defaultDifficultyId";
        public const string DifficultiesItem = "difficulties";

        public const string ReactionSecondsItem = "reactionSeconds";
        public const string BuildOrderItem = "buildOrder";
        public const string UnitMixItem = "unitMix";
        public const string ScoutUnitIdItem = "scoutUnitId";
        public const string ScoutSecondsItem = "scoutSeconds";
        public const string AttackArmySizeItem = "attackArmySize";
        public const string AttackIntervalSecondsItem = "attackIntervalSeconds";
        public const string AttackTargetItem = "attackTarget";
        public const string RetreatHealthItem = "retreatHealth";
        public const string DefendRadiusItem = "defendRadius";
        public const string RallyDistanceItem = "rallyDistance";

        public const string UnitIdItem = "unitId";
        public const string WeightItem = "weight";

        private const string _kind = "rts ai JSON";

        public static IReadOnlyList<string> ItemNames { get; } = new[] { DefaultDifficultyIdItem, DifficultiesItem };

        // 項目名はコンストラクターの引数名にそろえ、値の検査で断られた項目を ParamName から示せるようにする。
        public static IReadOnlyList<string> DifficultyItemNames { get; } = new[]
        {
            RtsJson.IdItem, RtsJson.NameKeyItem, ReactionSecondsItem, BuildOrderItem, UnitMixItem, ScoutUnitIdItem, ScoutSecondsItem,
            AttackArmySizeItem, AttackIntervalSecondsItem, AttackTargetItem, RetreatHealthItem, DefendRadiusItem, RallyDistanceItem,
        };

        public static IReadOnlyList<string> MixItemNames { get; } = new[] { UnitIdItem, WeightItem };

        // ユニット・建物の一覧を受け取り、知らない Id をこのファイルの場所を添えて断る。難しさの一覧を書かなければ既定の一覧を使う。
        public static AiSpec Parse(string text, string sourceName, Catalog<UnitSpec> units, Catalog<BuildingSpec> buildings)
        {
            _ = units ?? throw new ArgumentNullException(nameof(units));
            _ = buildings ?? throw new ArgumentNullException(nameof(buildings));

            return SpecJsonReader.Read(text, sourceName, _kind, ItemNames, fields =>
            {
                var defaultDifficulty = fields.ReadString(DefaultDifficultyIdItem, AiSpec.DefaultDifficultyId);
                var difficulties = RtsJson.ReadCatalog(
                    fields,
                    DifficultiesItem,
                    DifficultyItemNames,
                    ReadDifficulty,
                    difficulty => difficulty.Id,
                    AiDifficultySpec.Create,
                    AiSpec.DefaultDifficulties);
                var spec = SpecJsonReader.Build(fields, ItemNames, () => new AiSpec(defaultDifficulty, difficulties));
                var problem = AiCheck.Find(spec, units, buildings);
                if (problem != null)
                {
                    throw fields.Rejected(fields.ItemPath(problem.Path), problem.Message);
                }

                return spec;
            });
        }

        // 読めなければ既定値に戻す。調整値の誤りで遊べなくならないよう止めずに続け、誤りは problems に残す。
        // 既定値が内容に合わなくても既定値を返すのは、合わない Id を EnemyAi を作るときに断らせ、AI を使わないゲームを止めないため。
        public static AiSpec Read(ContentSource source, Content content, ICollection<string> problems)
        {
            _ = content ?? throw new ArgumentNullException(nameof(content));
            _ = problems ?? throw new ArgumentNullException(nameof(problems));

            if (!source.Found)
            {
                problems.Add(Log.SourceMissing(source.Name));
            }
            else
            {
                try
                {
                    return Parse(source.Text, source.Name, content.Units, content.Buildings);
                }
                catch (TuningJsonException e)
                {
                    problems.Add(Log.SourceRejected(e.Message));
                }
            }

            var problem = AiCheck.Find(AiSpec.Default, content.Units, content.Buildings);
            if (problem != null)
            {
                problems.Add(Log.Tag + " the built-in ai does not fit the content (" + problem.Path + ": " + problem.Message + ")");
            }

            return AiSpec.Default;
        }

        private static AiDifficultySpec ReadDifficulty(ServerDataJson.Fields fields)
        {
            var target = AiDifficultySpec.DefaultAttackTarget;
            var node = fields.Find(AttackTargetItem);
            if (node != null)
            {
                var name = fields.ToName(fields.ItemPath(AttackTargetItem), node, AiDifficultySpec.AttackTargetNames);
                target = (AiAttackTarget)IndexOf(AiDifficultySpec.AttackTargetNames, name);
            }

            var buildOrder = SpecJsonReader.ReadStrings(fields, BuildOrderItem);
            var unitMix = SpecJsonReader.ReadList(fields, UnitMixItem, MixItemNames, ReadMix);
            CheckUniqueMix(fields, unitMix);

            return new AiDifficultySpec(
                SpecJsonReader.RequireText(fields, RtsJson.IdItem),
                fields.ReadString(RtsJson.NameKeyItem, null),
                fields.ReadFloat(ReactionSecondsItem, AiDifficultySpec.DefaultReactionSeconds),
                buildOrder,
                unitMix,
                fields.ReadString(ScoutUnitIdItem, AiDifficultySpec.DefaultScoutUnitId),
                fields.ReadFloat(ScoutSecondsItem, AiDifficultySpec.DefaultScoutSeconds),
                fields.ReadInt(AttackArmySizeItem, AiDifficultySpec.DefaultAttackArmySize),
                fields.ReadFloat(AttackIntervalSecondsItem, AiDifficultySpec.DefaultAttackIntervalSeconds),
                target,
                fields.ReadFloat(RetreatHealthItem, AiDifficultySpec.DefaultRetreatHealth),
                fields.ReadFloat(DefendRadiusItem, AiDifficultySpec.DefaultDefendRadius),
                fields.ReadFloat(RallyDistanceItem, AiDifficultySpec.DefaultRallyDistance));
        }

        private static AiMixSpec ReadMix(ServerDataJson.Fields fields)
        {
            return new AiMixSpec(SpecJsonReader.RequireText(fields, UnitIdItem).Trim(), fields.ReadFloat(WeightItem, AiMixSpec.DefaultWeight));
        }

        // Id の重なりは、2 つ目の要素の Id を場所として断る。AiDifficultySpec に任せると、どの要素かが分からなくなるため。
        private static void CheckUniqueMix(ServerDataJson.Fields fields, List<AiMixSpec> mix)
        {
            if (mix == null)
            {
                return;
            }

            var ids = new HashSet<string>(StringComparer.Ordinal);
            for (var i = 0; i < mix.Count; i++)
            {
                if (!ids.Add(mix[i].UnitId))
                {
                    throw fields.Rejected(
                        fields.ElementPath(UnitMixItem, i) + "." + UnitIdItem, "id '" + mix[i].UnitId + "' is used by more than one entry of " + UnitMixItem);
                }
            }
        }

        private static int IndexOf(IReadOnlyList<string> names, string name)
        {
            for (var i = 0; i < names.Count; i++)
            {
                if (string.Equals(names[i], name, StringComparison.Ordinal))
                {
                    return i;
                }
            }

            return -1;
        }
    }
}
