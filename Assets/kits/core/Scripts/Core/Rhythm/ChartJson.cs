using System;
using System.Collections.Generic;

namespace GameKit.Core
{
    public static class ChartJson
    {
        public const int CurrentVersion = 1;

        public const string VersionItem = "version";
        public const string LaneCountItem = "laneCount";
        public const string TempoItem = "tempo";
        public const string NotesItem = "notes";

        public const string OffsetSecondsItem = "offsetSeconds";
        public const string ChangesItem = "changes";

        public const string BeatItem = "beat";
        public const string BpmItem = "bpm";
        public const string BeatsPerBarItem = "beatsPerBar";

        public const string IdItem = SpecJsonReader.IdItem;
        public const string LaneItem = "lane";
        public const string HoldBeatsItem = "holdBeats";

        private const string _kind = "chart JSON";

        public static IReadOnlyList<string> ItemNames { get; } = new[] { VersionItem, LaneCountItem, TempoItem, NotesItem };

        public static IReadOnlyList<string> TempoItemNames { get; } = new[] { OffsetSecondsItem, ChangesItem };

        public static IReadOnlyList<string> ChangeItemNames { get; } = new[] { BeatItem, BpmItem, BeatsPerBarItem };

        public static IReadOnlyList<string> NoteItemNames { get; } = new[] { IdItem, LaneItem, BeatItem, HoldBeatsItem };

        // 重なりと範囲外のレーンも、最初の 1 つを項目の場所付きで断る。遊ぶ前に読む譜面はこちらで読む。
        public static Chart Parse(string text, string sourceName)
        {
            return SpecJsonReader.Read(text, sourceName, _kind, ItemNames, fields =>
            {
                var chart = ReadChart(fields);
                if (chart.HasProblems)
                {
                    var problem = chart.Problems[0];
                    throw fields.Rejected(problem.Item, problem.Problem, problem);
                }

                return chart;
            });
        }

        // 譜面の編集で、重なりや範囲外のレーンがあっても開いて直せるよう、それらは Chart.Problems に残して返す。
        public static Chart ParseWithProblems(string text, string sourceName)
        {
            return SpecJsonReader.Read(text, sourceName, _kind, ItemNames, ReadChart);
        }

        public static string Write(Chart chart)
        {
            if (chart == null)
            {
                throw new ArgumentNullException(nameof(chart));
            }

            var writer = new JsonWriter();
            writer.Int(VersionItem, CurrentVersion);
            writer.Int(LaneCountItem, chart.LaneCount);

            writer.BeginObject(TempoItem);
            writer.Double(OffsetSecondsItem, chart.Tempo.OffsetSeconds);
            writer.BeginArray(ChangesItem);
            foreach (var change in chart.Tempo.Changes)
            {
                writer.BeginElement();
                writer.Double(BeatItem, change.Beat);
                writer.Double(BpmItem, change.Bpm);
                writer.Int(BeatsPerBarItem, change.BeatsPerBar);
                writer.EndObject();
            }

            writer.EndArray();
            writer.EndObject();

            writer.BeginArray(NotesItem);
            foreach (var note in chart.Notes)
            {
                writer.BeginElement();
                writer.String(IdItem, note.Id);
                writer.Int(LaneItem, note.Lane);
                writer.Double(BeatItem, note.Beat);
                if (note.IsHold)
                {
                    writer.Double(HoldBeatsItem, note.HoldBeats);
                }

                writer.EndObject();
            }

            writer.EndArray();
            return writer.Finish();
        }

        private static Chart ReadChart(ServerDataJson.Fields fields)
        {
            var version = fields.ReadInt(VersionItem, CurrentVersion);
            if (version != CurrentVersion)
            {
                throw fields.Rejected(fields.ItemPath(VersionItem), "is " + version + ", but only version " + CurrentVersion + " can be read");
            }

            var laneCount = fields.ToInt(fields.ItemPath(LaneCountItem), fields.Require(LaneCountItem));

            fields.Require(TempoItem);
            var tempo = ReadTempo(fields.Object(TempoItem, TempoItemNames));

            // 空の譜面は編集の始まりとして読めるようにし、書き忘れだけを断る。
            var notes = SpecJsonReader.ReadUniqueList(fields, NotesItem, NoteItemNames, ReadNote, note => note.Id, "note", MissingList.Required);
            return SpecJsonReader.Build(fields, ItemNames, () => new Chart(tempo, laneCount, notes));
        }

        private static TempoMap ReadTempo(ServerDataJson.Fields fields)
        {
            var offsetSeconds = fields.ReadDouble(OffsetSecondsItem, 0.0);

            fields.Require(ChangesItem);
            var beatsPerBar = TempoChange.DefaultBeatsPerBar;
            var changes = SpecJsonReader.ReadList(fields, ChangesItem, ChangeItemNames, entry =>
            {
                // 拍子を書かない変化点は前の拍子を続ける。BPM だけ変える点に毎回拍子を書かせないため。
                var change = new TempoChange(
                    entry.ToDouble(entry.ItemPath(BeatItem), entry.Require(BeatItem)),
                    entry.ToDouble(entry.ItemPath(BpmItem), entry.Require(BpmItem)),
                    entry.ReadInt(BeatsPerBarItem, beatsPerBar));
                beatsPerBar = change.BeatsPerBar;
                return change;
            });

            return SpecJsonReader.Build(fields, TempoItemNames, () => new TempoMap(changes, offsetSeconds));
        }

        private static ChartNote ReadNote(ServerDataJson.Fields fields)
        {
            return new ChartNote(
                SpecJsonReader.RequireText(fields, IdItem),
                fields.ToInt(fields.ItemPath(LaneItem), fields.Require(LaneItem)),
                fields.ToDouble(fields.ItemPath(BeatItem), fields.Require(BeatItem)),
                fields.ReadDouble(HoldBeatsItem, 0.0));
        }
    }
}
