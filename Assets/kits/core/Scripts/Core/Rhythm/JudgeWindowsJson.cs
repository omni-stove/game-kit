using System;
using System.Collections.Generic;

namespace GameKit.Core
{
    public static class JudgeWindowsJson
    {
        public const string ResourcePath = "Tuning/judge-windows";

        public const string TiersItem = "tiers";

        public const string IdItem = SpecJsonReader.IdItem;
        public const string WindowMsItem = "windowMs";

        private const string _kind = "judge windows JSON";

        public static IReadOnlyList<string> ItemNames { get; } = new[] { TiersItem };

        public static IReadOnlyList<string> TierItemNames { get; } = new[] { IdItem, WindowMsItem };

        // tiers を書かなければ JudgeWindows.Default を使う。空の配列はどの入力も外れになるので JudgeWindows が断る。
        public static JudgeWindows Parse(string text, string sourceName)
        {
            return SpecJsonReader.Read(text, sourceName, _kind, ItemNames, fields =>
            {
                var tiers = SpecJsonReader.ReadUniqueList(fields, TiersItem, TierItemNames, ReadTier, tier => tier.Id, "tier", MissingList.UseDefault);
                return tiers == null ? JudgeWindows.Default : SpecJsonReader.Build(fields, ItemNames, () => new JudgeWindows(tiers));
            });
        }

        public static string Write(JudgeWindows windows)
        {
            if (windows == null)
            {
                throw new ArgumentNullException(nameof(windows));
            }

            var writer = new JsonWriter();
            writer.BeginArray(TiersItem);
            foreach (var tier in windows.Tiers)
            {
                writer.BeginElement();
                writer.String(IdItem, tier.Id);
                writer.Double(WindowMsItem, tier.WindowMs);
                writer.EndObject();
            }

            writer.EndArray();
            return writer.Finish();
        }

        // 段ごとに幅の釣り合いが違うので、幅の既定を混ぜないよう両方を書かせる。
        private static JudgeTier ReadTier(ServerDataJson.Fields entry)
        {
            var id = SpecJsonReader.RequireText(entry, IdItem);
            var windowMs = entry.ToDouble(entry.ItemPath(WindowMsItem), entry.Require(WindowMsItem));
            return new JudgeTier(id, windowMs);
        }
    }
}
