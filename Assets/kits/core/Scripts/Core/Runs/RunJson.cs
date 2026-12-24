using System.Collections.Generic;

namespace GameKit.Core
{
    public static class RunJson
    {
        public const string ResourcePath = "Tuning/run";

        public const string MapItem = "map";
        public const string RewardsItem = "rewards";
        public const string UnlocksItem = "unlocks";

        public const string LayerCountItem = "layerCount";
        public const string MinRoomsItem = "minRooms";
        public const string MaxRoomsItem = "maxRooms";
        public const string MaxLinksItem = "maxLinks";
        public const string KindsItem = "kinds";
        public const string StartKindItem = "startKind";
        public const string EndKindItem = "endKind";

        public const string OfferCountItem = "offerCount";
        public const string RaritiesItem = "rarities";
        public const string CandidatesItem = "candidates";

        public const string IdItem = "id";
        public const string WeightItem = "weight";
        public const string MinLayerItem = "minLayer";
        public const string MaxLayerItem = "maxLayer";
        public const string UnlockItem = "unlock";
        public const string RarityItem = "rarity";
        public const string MaxCountItem = "maxCount";
        public const string RequiresItem = "requires";
        public const string CostItem = "cost";

        private const string _kind = "run JSON";

        // 項目名はコンストラクターの引数名にそろえ、値の検査で断られた項目を ParamName から示せるようにする。
        public static IReadOnlyList<string> ItemNames { get; } = new[] { MapItem, RewardsItem, UnlocksItem };

        public static IReadOnlyList<string> MapItemNames { get; } = new[]
        {
            LayerCountItem, MinRoomsItem, MaxRoomsItem, MaxLinksItem, KindsItem, StartKindItem, EndKindItem,
        };

        public static IReadOnlyList<string> KindItemNames { get; } = new[] { IdItem, WeightItem, MinLayerItem, MaxLayerItem, UnlockItem };

        public static IReadOnlyList<string> RewardsItemNames { get; } = new[] { OfferCountItem, RaritiesItem, CandidatesItem };

        public static IReadOnlyList<string> CandidateItemNames { get; } = new[] { IdItem, WeightItem, RarityItem, MaxCountItem, RequiresItem, UnlockItem };

        public static IReadOnlyList<string> UnlockItemNames { get; } = new[] { IdItem, CostItem, RequiresItem };

        public static RunSpec Parse(string text, string sourceName)
        {
            return SpecJsonReader.Read(text, sourceName, _kind, ItemNames, fields =>
            {
                var unlocks = SpecJsonReader.ReadUniqueList(fields, UnlocksItem, UnlockItemNames, ReadUnlock, u => u.Id, "unlock", MissingList.UseDefault);
                var unlockList = (IReadOnlyList<RunUnlock>)unlocks ?? RunSpec.DefaultUnlocks;
                Reject(fields, fields.ItemPath(UnlocksItem), RunSpec.FindUnlockPrerequisiteProblem(unlockList));
                var unlockIds = RunSpec.UnlockIds(unlockList);

                var mapFields = fields.Object(MapItem, MapItemNames);
                var map = mapFields == null ? null : ReadMap(mapFields, unlockIds);
                var rewardsFields = fields.Object(RewardsItem, RewardsItemNames);
                var rewards = rewardsFields == null ? null : ReadRewards(rewardsFields, unlockIds);
                return SpecJsonReader.Build(fields, ItemNames, () => new RunSpec(map, rewards, unlocks));
            });
        }

        private static RunMapSpec ReadMap(ServerDataJson.Fields fields, HashSet<string> unlockIds)
        {
            var layerCount = fields.ReadInt(LayerCountItem, RunMapSpec.DefaultLayerCount);
            var minRooms = fields.ReadInt(MinRoomsItem, RunMapSpec.DefaultMinRooms);
            var maxRooms = fields.ReadInt(MaxRoomsItem, RunMapSpec.DefaultMaxRooms);
            var maxLinks = fields.ReadInt(MaxLinksItem, RunMapSpec.DefaultMaxLinks);
            var startKind = fields.ReadString(StartKindItem, RunMapSpec.DefaultStartKind);
            var endKind = fields.ReadString(EndKindItem, RunMapSpec.DefaultEndKind);
            var kinds = SpecJsonReader.ReadUniqueList(fields, KindsItem, KindItemNames, ReadKind, k => k.Id, "room kind", MissingList.UseDefault);
            Reject(fields, fields.ItemPath(KindsItem), RunSpec.FindKindUnlockProblem((IReadOnlyList<RunRoomKind>)kinds ?? RunMapSpec.DefaultKinds, unlockIds));
            return SpecJsonReader.Build(fields, MapItemNames, () => new RunMapSpec(layerCount, minRooms, maxRooms, maxLinks, kinds, startKind, endKind));
        }

        private static RunRoomKind ReadKind(ServerDataJson.Fields entry)
        {
            var id = SpecJsonReader.RequireText(entry, IdItem);
            var weight = entry.ReadDouble(WeightItem, RunRoomKind.DefaultWeight);
            var minLayer = entry.ReadInt(MinLayerItem, RunRoomKind.DefaultMinLayer);
            var maxLayer = entry.ReadInt(MaxLayerItem, RunRoomKind.DefaultMaxLayer);
            var unlock = entry.ReadString(UnlockItem, null);
            return new RunRoomKind(id, weight, minLayer, maxLayer, unlock);
        }

        private static RunRewardSpec ReadRewards(ServerDataJson.Fields fields, HashSet<string> unlockIds)
        {
            var offerCount = fields.ReadInt(OfferCountItem, RunRewardSpec.DefaultOfferCount);
            var rarities = SpecJsonReader.ReadStrings(fields, RaritiesItem);
            var candidates = SpecJsonReader.ReadUniqueList(
                fields, CandidatesItem, CandidateItemNames, ReadCandidate, c => c.Id, "reward candidate", MissingList.UseDefault);
            if (candidates != null)
            {
                var path = fields.ItemPath(CandidatesItem);
                var rarityIds = rarities == null
                    ? RunRewardSpec.DefaultRarities
                    : SpecJsonReader.Build(fields, RewardsItemNames, () => SpecLists.UniqueIds(rarities, RaritiesItem));
                Reject(fields, path, RunRewardSpec.FindRarityProblem(candidates, rarityIds));
                Reject(fields, path, RunRewardSpec.FindPrerequisiteProblem(candidates));
                Reject(fields, path, RunSpec.FindCandidateUnlockProblem(candidates, unlockIds));
            }

            return SpecJsonReader.Build(fields, RewardsItemNames, () => new RunRewardSpec(candidates, rarities, offerCount));
        }

        private static RunRewardCandidate ReadCandidate(ServerDataJson.Fields entry)
        {
            var id = SpecJsonReader.RequireText(entry, IdItem);
            var weight = entry.ReadDouble(WeightItem, RunRewardCandidate.DefaultWeight);
            var rarity = entry.ReadString(RarityItem, null);
            var maxCount = entry.ReadInt(MaxCountItem, RunRewardCandidate.DefaultMaxCount);
            var requires = SpecJsonReader.ReadStrings(entry, RequiresItem);
            var unlock = entry.ReadString(UnlockItem, null);
            return new RunRewardCandidate(id, weight, rarity, maxCount, requires, unlock);
        }

        private static RunUnlock ReadUnlock(ServerDataJson.Fields entry)
        {
            var id = SpecJsonReader.RequireText(entry, IdItem);
            var cost = entry.ReadInt(CostItem, RunUnlock.DefaultCost);
            var requires = SpecJsonReader.ReadStrings(entry, RequiresItem);
            return new RunUnlock(id, cost, requires);
        }

        // 参照の誤りは一覧の項目でなく、誤りのある要素の項目で示す。どの候補のどの参照かを JSON の中で探させないため。
        private static void Reject(ServerDataJson.Fields fields, string listPath, RunReferenceProblem problem)
        {
            if (problem != null)
            {
                throw fields.Rejected(problem.PathIn(listPath), problem.Message);
            }
        }
    }
}
