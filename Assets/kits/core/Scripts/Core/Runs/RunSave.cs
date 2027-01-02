using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace GameKit.Core
{
    // 部屋のつながりは書かず、種と始まりの解放から作り直す。読み直したときに通った道を辿り直し、今の設定で進めない道なら断る。
    public static class RunSave
    {
        public const int Version = 1;

        public const string VersionItem = "version";
        public const string SeedItem = "seed";
        public const string UnlocksItem = "unlocks";
        public const string PathItem = "path";
        public const string OffersDrawnItem = "offersDrawn";
        public const string OfferItem = "offer";
        public const string RewardsItem = "rewards";
        public const string IdItem = "id";
        public const string CountItem = "count";

        private static readonly SaveMigration _migration = new SaveMigration(VersionItem, Version, Array.Empty<SaveMigrationStep>());

        public static string ToJson(RunState state)
        {
            if (state == null)
            {
                throw new ArgumentNullException(nameof(state));
            }

            var builder = new StringBuilder();
            builder.Append("{\"").Append(VersionItem).Append("\":").Append(Version.ToString(CultureInfo.InvariantCulture));
            builder.Append(",\"").Append(SeedItem).Append("\":").Append(state.Seed.ToString(CultureInfo.InvariantCulture));
            builder.Append(",\"").Append(UnlocksItem).Append("\":");
            AppendStrings(builder, state.Unlocked.Ids);
            builder.Append(",\"").Append(PathItem).Append("\":[");
            for (var i = 0; i < state.Path.Count; i++)
            {
                if (i > 0)
                {
                    builder.Append(',');
                }

                builder.Append(state.Path[i].ToString(CultureInfo.InvariantCulture));
            }

            builder.Append("],\"").Append(OffersDrawnItem).Append("\":").Append(state.OffersDrawn.ToString(CultureInfo.InvariantCulture));
            builder.Append(",\"").Append(OfferItem).Append("\":");
            AppendStrings(builder, state.Offer);
            builder.Append(",\"").Append(RewardsItem).Append("\":[");
            for (var i = 0; i < state.Rewards.Count; i++)
            {
                if (i > 0)
                {
                    builder.Append(',');
                }

                var id = state.Rewards[i];
                builder.Append("{\"").Append(IdItem).Append("\":");
                SaveJson.AppendString(builder, id);
                builder.Append(",\"").Append(CountItem).Append("\":").Append(state.CountOf(id).ToString(CultureInfo.InvariantCulture)).Append('}');
            }

            builder.Append("]}");
            return builder.ToString();
        }

        public static RunState FromJson(RunSpec spec, string text, out string problem)
        {
            if (spec == null)
            {
                throw new ArgumentNullException(nameof(spec));
            }

            if (string.IsNullOrWhiteSpace(text))
            {
                problem = "the saved run is empty";
                return null;
            }

            object parsed;
            try
            {
                parsed = SaveJson.Parse(text);
            }
            catch (FormatException e)
            {
                problem = "the saved run is not valid JSON: " + e.Message;
                return null;
            }

            if (!(parsed is Dictionary<string, object> root))
            {
                problem = "the saved run is not a JSON object";
                return null;
            }

            root = _migration.Upgrade(root, out var refusal, out var upgradeProblem);
            if (root == null)
            {
                problem = "the saved run " + (refusal == SaveUpgradeRefusal.StepFailed ? "could not be upgraded: " : "has an unknown version: ") + upgradeProblem;
                return null;
            }

            if (!TryInt(root, SeedItem, int.MinValue, out var seed))
            {
                problem = "the saved run has no 32-bit integer seed";
                return null;
            }

            if (!TryInt(root, OffersDrawnItem, 0, out var offersDrawn))
            {
                problem = "the saved run has no non-negative count of drawn offers";
                return null;
            }

            var unlockIds = ReadStrings(root, UnlocksItem, out problem);
            if (unlockIds == null)
            {
                return null;
            }

            var offer = ReadStrings(root, OfferItem, out problem);
            if (offer == null)
            {
                return null;
            }

            var path = ReadPath(root, out problem);
            if (path == null)
            {
                return null;
            }

            var rewards = ReadRewards(root, out problem);
            if (rewards == null)
            {
                return null;
            }

            RunUnlockSet unlocked;
            try
            {
                unlocked = new RunUnlockSet(unlockIds);
            }
            catch (ArgumentException e)
            {
                problem = "the saved run unlocks are invalid: " + e.Message;
                return null;
            }

            return RunState.Restore(spec, (int)seed, unlocked, path, (int)offersDrawn, offer, rewards, out problem);
        }

        private static bool TryInt(Dictionary<string, object> root, string name, long min, out long value)
        {
            if (root.TryGetValue(name, out var raw) && raw is long number && number >= min && number <= int.MaxValue)
            {
                value = number;
                return true;
            }

            value = 0;
            return false;
        }

        private static List<string> ReadStrings(Dictionary<string, object> root, string name, out string problem)
        {
            if (!root.TryGetValue(name, out var raw) || !(raw is List<object> list))
            {
                problem = "the saved run has no " + name + " list";
                return null;
            }

            var strings = new List<string>(list.Count);
            foreach (var value in list)
            {
                if (!(value is string text) || string.IsNullOrWhiteSpace(text))
                {
                    problem = "the saved run " + name + " list has an entry that is not an id";
                    return null;
                }

                strings.Add(text);
            }

            problem = null;
            return strings;
        }

        private static List<int> ReadPath(Dictionary<string, object> root, out string problem)
        {
            if (!root.TryGetValue(PathItem, out var raw) || !(raw is List<object> list))
            {
                problem = "the saved run has no path list";
                return null;
            }

            var path = new List<int>(list.Count);
            foreach (var value in list)
            {
                if (!(value is long id) || id < 0 || id > int.MaxValue)
                {
                    problem = "the saved run path has an entry that is not a room id";
                    return null;
                }

                path.Add((int)id);
            }

            problem = null;
            return path;
        }

        private static List<KeyValuePair<string, int>> ReadRewards(Dictionary<string, object> root, out string problem)
        {
            if (!root.TryGetValue(RewardsItem, out var raw) || !(raw is List<object> list))
            {
                problem = "the saved run has no rewards list";
                return null;
            }

            var rewards = new List<KeyValuePair<string, int>>(list.Count);
            for (var i = 0; i < list.Count; i++)
            {
                var at = "reward " + i.ToString(CultureInfo.InvariantCulture) + " of the saved run";
                if (!(list[i] is Dictionary<string, object> entry))
                {
                    problem = at + " is not a JSON object";
                    return null;
                }

                if (!entry.TryGetValue(IdItem, out var idValue) || !(idValue is string id) || string.IsNullOrWhiteSpace(id))
                {
                    problem = at + " has no id";
                    return null;
                }

                if (!TryInt(entry, CountItem, 1, out var count))
                {
                    problem = at + " has no positive 32-bit integer count";
                    return null;
                }

                rewards.Add(new KeyValuePair<string, int>(id, (int)count));
            }

            problem = null;
            return rewards;
        }

        private static void AppendStrings(StringBuilder builder, IReadOnlyList<string> values)
        {
            builder.Append('[');
            for (var i = 0; i < values.Count; i++)
            {
                if (i > 0)
                {
                    builder.Append(',');
                }

                SaveJson.AppendString(builder, values[i]);
            }

            builder.Append(']');
        }
    }
}
