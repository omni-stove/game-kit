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

        private static readonly string[] _files = { "tuning", "songs", KitReaders.SoundsFile, KitReaders.FeedbackFile, KitReaders.TouchControlsFile };
        private static readonly string[] _unchecked = { KitReaders.InputActionsFile };

        public RhythmGenre()
            : base("rhythm", "Rhythm", RhythmKit.Log.Tag, _files, _unchecked)
        {
        }

        public override void Read(DataFolder folder, ICollection<string> problems)
        {
            ArgumentNullException.ThrowIfNull(folder);
            ArgumentNullException.ThrowIfNull(problems);

            var content = RhythmKit.ContentJson.Read(folder.Source("tuning"), folder.Source("songs"), problems);
            var soundsSource = folder.Source(KitReaders.SoundsFile);
            var feedbackSource = folder.Source(KitReaders.FeedbackFile);
            var sounds = KitReaders.Sounds(soundsSource, Tag, problems);
            var feedback = KitReaders.Feedback(feedbackSource, Tag, problems);
            KitReaders.FeedbackSounds(feedback, feedbackSource, sounds, soundsSource, Tag, problems);
            _ = KitReaders.TouchControls(folder.Source(KitReaders.TouchControlsFile), Tag, problems);
            ReadCharts(folder, content, problems);
        }

        // Play は曲を選んでから譜面を読むので、ここで曲ごとの譜面を先に読み、選ぶと断られる曲を誤りにする。
        private void ReadCharts(DataFolder folder, RhythmKit.Content content, ICollection<string> problems)
        {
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
