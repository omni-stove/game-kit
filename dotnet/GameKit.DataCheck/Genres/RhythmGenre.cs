using System;
using System.Collections.Generic;
using GameKit.Core;
using RhythmKit = Rhythm.Core;

namespace GameKit.DataCheck
{
    public sealed class RhythmGenre : Genre
    {
        // 譜面は songs.json の chartId をファイル名にして、このフォルダに置く。
        public const string ChartsFolder = "Charts";

        private static readonly string[] _files = { "tuning", "songs" };
        private static readonly string[] _unchecked = { KitReaders.InputActionsFile };

        public RhythmGenre()
            : base("rhythm", "Rhythm", RhythmKit.Log.Tag, _files, _unchecked)
        {
        }

        // Play は曲を選んでから譜面を読むので、ここで曲ごとの譜面を先に読み、選ぶと断られる曲を誤りにする。
        public override void Read(DataFolder folder, ICollection<string> problems)
        {
            if (folder == null)
            {
                throw new ArgumentNullException(nameof(folder));
            }

            if (problems == null)
            {
                throw new ArgumentNullException(nameof(problems));
            }

            var content = RhythmKit.ContentJson.Read(folder.Source("tuning"), folder.Source("songs"), problems);
            var read = new HashSet<string>(StringComparer.Ordinal);
            foreach (var song in content.Songs.Songs)
            {
                if (!read.Add(song.ChartId))
                {
                    continue;
                }

                var source = folder.Source(ChartsFolder + "/" + song.ChartId);
                if (!source.Found)
                {
                    problems.Add(Tag + " song '" + song.Id + "' plays the chart '" + song.ChartId + "', but no '" + source.Name + "' was found");
                    continue;
                }

                Chart chart;
                try
                {
                    chart = ChartJson.Parse(source.Text, source.Name);
                }
                catch (TuningJsonException e)
                {
                    problems.Add(Tag + " " + e.Message);
                    continue;
                }

                try
                {
                    _ = new RhythmKit.Game(content.Spec, chart);
                }
                catch (ArgumentException e)
                {
                    problems.Add(Tag + " song '" + song.Id + "' cannot be played with '" + source.Name + "': " + e.Message);
                }
            }
        }
    }
}
