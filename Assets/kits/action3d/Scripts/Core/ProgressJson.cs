using System;
using System.Collections.Generic;
using GameKit.Core;

namespace Action3D.Core
{
    // 進み具合を core の ISaveStorage に書く JSON にする。壊れたセーブは、項目の場所を付けた FormatException で断る。
    public static class ProgressJson
    {
        public const int CurrentVersion = 1;

        public const string VersionItem = "version";
        public const string StarsItem = "stars";
        public const string BestCoinsItem = "bestCoins";
        public const string StageItem = "stage";
        public const string CoinsItem = "coins";

        private const string _kind = "action3d save JSON";

        public static IReadOnlyList<string> ItemNames { get; } = new[] { VersionItem, StarsItem, BestCoinsItem };

        public static IReadOnlyList<string> BestCoinsItemNames { get; } = new[] { StageItem, CoinsItem };

        public static string Write(Progress progress)
        {
            if (progress == null)
            {
                throw new ArgumentNullException(nameof(progress));
            }

            var writer = new JsonWriter();
            writer.Int(VersionItem, CurrentVersion);
            writer.StringArray(StarsItem, progress.Stars);
            writer.BeginArray(BestCoinsItem);
            foreach (var stage in progress.StageIds)
            {
                writer.BeginElement();
                writer.String(StageItem, stage);
                writer.Int(CoinsItem, progress.BestCoins[stage]);
                writer.EndObject();
            }

            writer.EndArray();
            return writer.Finish();
        }

        // 今のステージに無い星やステージの Id は、断らずに理由を leftOut に渡して読み飛ばす。ステージを作り直しただけで、残る星まで捨てさせないため。
        public static Progress Read(string text, string sourceName, WorldSpec world, Action<string> leftOut = null)
        {
            if (text == null)
            {
                throw new ArgumentNullException(nameof(text));
            }

            if (world == null)
            {
                throw new ArgumentNullException(nameof(world));
            }

            var source = ServerDataJson.SourceOf(sourceName, _kind);
            try
            {
                var root = new ServerDataJson.Fields(source, _kind, ServerDataJson.ParseDocument(text, source, _kind), string.Empty, ItemNames);
                var version = root.ToInt(VersionItem, root.Require(VersionItem));
                if (version != CurrentVersion)
                {
                    throw root.Rejected(VersionItem, "is " + version + ", but only version " + CurrentVersion + " can be read");
                }

                root.Require(StarsItem);
                var stars = SpecJsonReader.ReadStrings(root, StarsItem);
                var seen = new HashSet<string>(StringComparer.Ordinal);
                var kept = new List<string>();
                var skipped = new List<string>();
                for (var i = 0; i < stars.Count; i++)
                {
                    if (!seen.Add(stars[i]))
                    {
                        throw root.Rejected(root.ElementPath(StarsItem, i), "the star '" + stars[i] + "' is written twice");
                    }

                    if (world.StageOfStar(stars[i]) == null)
                    {
                        skipped.Add(LeftOut(source, root.ElementPath(StarsItem, i), "the star '" + stars[i] + "'"));
                        continue;
                    }

                    kept.Add(stars[i]);
                }

                var bestCoins = new Dictionary<string, int>(StringComparer.Ordinal);
                var stagesSeen = new HashSet<string>(StringComparer.Ordinal);
                var entries = root.Array(BestCoinsItem);
                for (var i = 0; i < entries.Count; i++)
                {
                    var entry = root.Element(entries[i], BestCoinsItem, i, BestCoinsItemNames);
                    var stage = SpecJsonReader.RequireText(entry, StageItem);
                    var coins = entry.ToInt(entry.ItemPath(CoinsItem), entry.Require(CoinsItem));
                    if (coins < 0)
                    {
                        throw entry.Rejected(entry.ItemPath(CoinsItem), "must not be negative");
                    }

                    if (!stagesSeen.Add(stage))
                    {
                        throw entry.Rejected(entry.ItemPath(StageItem), "the stage '" + stage + "' is written twice");
                    }

                    if (world.Find(stage) == null)
                    {
                        skipped.Add(LeftOut(source, entry.ItemPath(StageItem), "the stage '" + stage + "'"));
                        continue;
                    }

                    bestCoins.Add(stage, coins);
                }

                // 読み終えてから渡すのは、後の項目で断るセーブについて、読み飛ばした Id を知らせないため。
                foreach (var line in skipped)
                {
                    leftOut?.Invoke(line);
                }

                return new Progress(kept, bestCoins);
            }
            catch (ServerDataJsonException e)
            {
                throw new FormatException(e.Message, e);
            }
        }

        private static string LeftOut(string source, string item, string what)
        {
            return _kind + " '" + source + "' item '" + item + "' names " + what + ", which is not in the stages";
        }
    }
}
