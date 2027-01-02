using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace GameKit.Core
{
    public static class RunMetaSave
    {
        public const int Version = 1;

        public const string VersionItem = "version";
        public const string PointsItem = "points";
        public const string UnlocksItem = "unlocks";

        private static readonly SaveMigration _migration = new SaveMigration(VersionItem, Version, Array.Empty<SaveMigrationStep>());

        public static string ToJson(RunMetaProgress meta)
        {
            if (meta == null)
            {
                throw new ArgumentNullException(nameof(meta));
            }

            var builder = new StringBuilder();
            builder.Append("{\"").Append(VersionItem).Append("\":").Append(Version.ToString(CultureInfo.InvariantCulture));
            builder.Append(",\"").Append(PointsItem).Append("\":").Append(meta.Points.ToString(CultureInfo.InvariantCulture));
            builder.Append(",\"").Append(UnlocksItem).Append("\":[");
            var ids = meta.Unlocked.Ids;
            for (var i = 0; i < ids.Count; i++)
            {
                if (i > 0)
                {
                    builder.Append(',');
                }

                SaveJson.AppendString(builder, ids[i]);
            }

            builder.Append("]}");
            return builder.ToString();
        }

        // 設定から消えた解放を黙って捨てると、払った点が戻らないまま消えるので、読まずに断ってゲームに扱いを決めさせる。
        public static RunMetaProgress FromJson(RunSpec spec, string text, out string problem)
        {
            if (spec == null)
            {
                throw new ArgumentNullException(nameof(spec));
            }

            if (string.IsNullOrWhiteSpace(text))
            {
                problem = "the saved unlocks are empty";
                return null;
            }

            object parsed;
            try
            {
                parsed = SaveJson.Parse(text);
            }
            catch (FormatException e)
            {
                problem = "the saved unlocks are not valid JSON: " + e.Message;
                return null;
            }

            if (!(parsed is Dictionary<string, object> root))
            {
                problem = "the saved unlocks are not a JSON object";
                return null;
            }

            root = _migration.Upgrade(root, out var refusal, out var upgradeProblem);
            if (root == null)
            {
                problem = "the saved unlocks " + (refusal == SaveUpgradeRefusal.StepFailed ? "could not be upgraded: " : "have an unknown version: ") + upgradeProblem;
                return null;
            }

            if (!root.TryGetValue(PointsItem, out var pointsValue) || !(pointsValue is long points) || points < 0 || points > int.MaxValue)
            {
                problem = "the saved unlocks have no non-negative 32-bit integer points";
                return null;
            }

            if (!root.TryGetValue(UnlocksItem, out var unlocksValue) || !(unlocksValue is List<object> list))
            {
                problem = "the saved unlocks have no unlocks list";
                return null;
            }

            var ids = new List<string>(list.Count);
            foreach (var value in list)
            {
                if (!(value is string id) || string.IsNullOrWhiteSpace(id))
                {
                    problem = "the saved unlocks list has an entry that is not an id";
                    return null;
                }

                if (spec.FindUnlock(id.Trim()) == null)
                {
                    problem = "the saved unlocks name the unknown unlock '" + id.Trim() + "'";
                    return null;
                }

                ids.Add(id);
            }

            problem = null;
            return new RunMetaProgress(spec, (int)points, ids);
        }
    }
}
