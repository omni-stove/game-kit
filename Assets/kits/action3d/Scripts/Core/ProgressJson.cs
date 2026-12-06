using System;
using System.Collections.Generic;
using GameKit.Core;

namespace Action3D.Core
{
    // 進み具合を core の ISaveStorage に書く JSON にする。壊れたセーブや今のステージに無い Id は、項目の場所を付けた FormatException で断る。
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

        public static Progress Read(string text, string sourceName, WorldSpec world)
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
                for (var i = 0; i < stars.Count; i++)
                {
                    if (world.StageOfStar(stars[i]) == null)
                    {
                        throw root.Rejected(root.ElementPath(StarsItem, i), "the star '" + stars[i] + "' is not in the stages");
                    }

                    if (!seen.Add(stars[i]))
                    {
                        throw root.Rejected(root.ElementPath(StarsItem, i), "the star '" + stars[i] + "' is written twice");
                    }
                }

                var bestCoins = new Dictionary<string, int>(StringComparer.Ordinal);
                var entries = root.Array(BestCoinsItem);
                for (var i = 0; i < entries.Count; i++)
                {
                    var entry = root.Element(entries[i], BestCoinsItem, i, BestCoinsItemNames);
                    var stage = SpecJsonReader.RequireText(entry, StageItem);
                    if (world.Find(stage) == null)
                    {
                        throw entry.Rejected(entry.ItemPath(StageItem), "the stage '" + stage + "' is not in the stages");
                    }

                    var coins = entry.ToInt(entry.ItemPath(CoinsItem), entry.Require(CoinsItem));
                    if (coins < 0)
                    {
                        throw entry.Rejected(entry.ItemPath(CoinsItem), "must not be negative");
                    }

                    if (!bestCoins.TryAdd(stage, coins))
                    {
                        throw entry.Rejected(entry.ItemPath(StageItem), "the stage '" + stage + "' is written twice");
                    }
                }

                return new Progress(stars, bestCoins);
            }
            catch (ServerDataJsonException e)
            {
                throw new FormatException(e.Message, e);
            }
        }
    }
}
