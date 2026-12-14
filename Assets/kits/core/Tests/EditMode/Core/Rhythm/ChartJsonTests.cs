using System;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class ChartJsonTests
    {
        private const string _source = "song.chart.json";

        private const string _tempo = "\"tempo\": {\"offsetSeconds\": 0.5, \"changes\": [{\"beat\": 0, \"bpm\": 120}, {\"beat\": 4, \"bpm\": 180}]}";

        private static readonly string[] _expectedItemNames = { "version", "laneCount", "tempo", "notes" };
        private static readonly string[] _expectedTempoItemNames = { "offsetSeconds", "changes" };
        private static readonly string[] _expectedChangeItemNames = { "beat", "bpm", "beatsPerBar" };
        private static readonly string[] _expectedNoteItemNames = { "id", "lane", "beat", "holdBeats" };
        private static readonly string[] _expectedSortedIds = { "first", "hold", "eight" };

        [Test]
        public void ReadsAChartWhoseBpmChanges()
        {
            var chart = ChartJson.Parse(
                "{\"version\": 1, \"laneCount\": 4, " + _tempo + ", \"notes\": ["
                + "{\"id\": \"eight\", \"lane\": 3, \"beat\": 8},"
                + " {\"id\": \"first\", \"lane\": 0, \"beat\": 0},"
                + " {\"id\": \"hold\", \"lane\": 1, \"beat\": 2, \"holdBeats\": 1.5}]}",
                _source);

            Assert.That(chart.LaneCount, Is.EqualTo(4));
            Assert.That(chart.Tempo.OffsetSeconds, Is.EqualTo(0.5));
            Assert.That(chart.Tempo.Changes.Count, Is.EqualTo(2));
            Assert.That(chart.Tempo.Changes[1].Bpm, Is.EqualTo(180.0));
            Assert.That(chart.Tempo.Changes[1].BeatsPerBar, Is.EqualTo(4));
            Assert.That(IdsOf(chart), Is.EqualTo(_expectedSortedIds));

            // 曲頭の空き 0.5 秒 + 120 BPM で 4 拍 (2 秒) + 180 BPM で 4 拍 (4/3 秒)。
            Assert.That(chart.SecondsOf(chart.Find("eight")), Is.EqualTo(0.5 + 2.0 + (4.0 / 3.0)).Within(1e-9));
            Assert.That(chart.Find("hold").HoldBeats, Is.EqualTo(1.5));
            Assert.That(chart.Find("first").IsHold, Is.False);
        }

        [Test]
        public void LeftOutItemsUseTheDefaults()
        {
            var chart = ChartJson.Parse("{\"laneCount\": 2, \"tempo\": {\"changes\": [{\"beat\": 0, \"bpm\": 150}]}, \"notes\": []}", _source);

            Assert.That(chart.Tempo.OffsetSeconds, Is.EqualTo(0.0));
            Assert.That(chart.Tempo.Changes[0].BeatsPerBar, Is.EqualTo(TempoChange.DefaultBeatsPerBar));
            Assert.That(chart.Notes, Is.Empty);
        }

        [Test]
        public void AChangeWithoutBeatsPerBarKeepsTheOneBeforeIt()
        {
            var chart = ChartJson.Parse(
                "{\"laneCount\": 2, \"tempo\": {\"changes\": [{\"beat\": 0, \"bpm\": 120, \"beatsPerBar\": 3}, {\"beat\": 6, \"bpm\": 140}]}, \"notes\": []}",
                _source);

            Assert.That(chart.Tempo.Changes[1].BeatsPerBar, Is.EqualTo(3));
        }

        [Test]
        public void WhatIsWrittenReadsBackTheSame()
        {
            var chart = new Chart(
                new TempoMap(new[] { new TempoChange(0, 128.5, 4), new TempoChange(8, 174, 3) }, -0.125),
                5,
                new[] { new ChartNote("b", 4, 9.25, 2), new ChartNote("a", 0, 1.0 / 3.0) });

            var read = ChartJson.Parse(ChartJson.Write(chart), _source);

            Assert.That(read.LaneCount, Is.EqualTo(5));
            Assert.That(read.Tempo.OffsetSeconds, Is.EqualTo(-0.125));
            Assert.That(read.Tempo.Changes.Count, Is.EqualTo(2));
            Assert.That(read.Tempo.Changes[0].Bpm, Is.EqualTo(128.5));
            Assert.That(read.Tempo.Changes[1].Beat, Is.EqualTo(8.0));
            Assert.That(read.Tempo.Changes[1].BeatsPerBar, Is.EqualTo(3));
            Assert.That(read.Notes.Count, Is.EqualTo(2));
            Assert.That(read.Notes[0].Id, Is.EqualTo("a"));
            Assert.That(read.Notes[0].Beat, Is.EqualTo(1.0 / 3.0));
            Assert.That(read.Notes[0].HoldBeats, Is.EqualTo(0.0));
            Assert.That(read.Notes[1].Lane, Is.EqualTo(4));
            Assert.That(read.Notes[1].HoldBeats, Is.EqualTo(2.0));
        }

        [Test]
        public void TheItemNamesAreTheConstructorArguments()
        {
            Assert.That(ChartJson.ItemNames, Is.EqualTo(_expectedItemNames));
            Assert.That(ChartJson.TempoItemNames, Is.EqualTo(_expectedTempoItemNames));
            Assert.That(ChartJson.ChangeItemNames, Is.EqualTo(_expectedChangeItemNames));
            Assert.That(ChartJson.NoteItemNames, Is.EqualTo(_expectedNoteItemNames));
        }

        [Test]
        public void AnOverlapOrAStrayLaneNamesItsNote()
        {
            var overlap = Reject(
                "{\"laneCount\": 4, " + _tempo + ", \"notes\": [{\"id\": \"a\", \"lane\": 1, \"beat\": 2}, {\"id\": \"b\", \"lane\": 1, \"beat\": 2}]}");
            var stray = Reject("{\"laneCount\": 4, " + _tempo + ", \"notes\": [{\"id\": \"a\", \"lane\": 4, \"beat\": 2}]}");

            Assert.That(overlap.Item, Is.EqualTo("notes[1].beat"));
            Assert.That(overlap.SourceName, Is.EqualTo(_source));
            Assert.That(overlap.InnerException, Is.InstanceOf<ContentReferenceProblem>());
            Assert.That(((ContentReferenceProblem)overlap.InnerException).File, Is.EqualTo("chart"));
            Assert.That(stray.Item, Is.EqualTo("notes[0].lane"));
            Assert.That(stray.Message, Does.Contain("is 4, but the chart has lanes 0 to 3"));
        }

        [Test]
        public void TheEditorReadsAChartWithProblems()
        {
            var chart = ChartJson.ParseWithProblems(
                "{\"laneCount\": 4, " + _tempo + ", \"notes\": ["
                + "{\"id\": \"a\", \"lane\": 1, \"beat\": 2}, {\"id\": \"b\", \"lane\": 1, \"beat\": 2}, {\"id\": \"c\", \"lane\": 9, \"beat\": 3}]}",
                _source);

            Assert.That(chart.Notes.Count, Is.EqualTo(3));
            Assert.That(chart.Problems.Count, Is.EqualTo(2));
            Assert.That(chart.Problems[0].Item, Is.EqualTo("notes[2].lane"));
            Assert.That(chart.Problems[1].Item, Is.EqualTo("notes[1].beat"));

            Assert.Throws<TuningJsonException>(() => ChartJson.ParseWithProblems("{\"laneCount\": 4, " + _tempo + "}", _source));
        }

        [Test]
        public void ABadValueNamesItsItem()
        {
            Assert.That(Reject("{" + _tempo + ", \"notes\": []}").Item, Is.EqualTo("laneCount"));
            Assert.That(Reject("{\"laneCount\": 0, " + _tempo + ", \"notes\": []}").Item, Is.EqualTo("laneCount"));
            Assert.That(Reject("{\"laneCount\": 4, \"notes\": []}").Item, Is.EqualTo("tempo"));
            Assert.That(Reject("{\"laneCount\": 4, " + _tempo + "}").Item, Is.EqualTo("notes"));
            Assert.That(Reject("{\"version\": 2, \"laneCount\": 4, " + _tempo + ", \"notes\": []}").Item, Is.EqualTo("version"));
            Assert.That(Reject("{\"laneCount\": 4, \"tempo\": {}, \"notes\": []}").Item, Is.EqualTo("tempo.changes"));
            Assert.That(Reject("{\"laneCount\": 4, \"tempo\": {\"changes\": []}, \"notes\": []}").Item, Is.EqualTo("tempo.changes"));
            Assert.That(Reject("{\"laneCount\": 4, \"tempo\": {\"changes\": [{\"beat\": 2, \"bpm\": 120}]}, \"notes\": []}").Item, Is.EqualTo("tempo.changes"));
            Assert.That(Reject("{\"laneCount\": 4, \"tempo\": {\"changes\": [{\"beat\": 0, \"bpm\": 120}, {\"beat\": 4, \"bpm\": 0}]}, \"notes\": []}").Item, Is.EqualTo("tempo.changes[1].bpm"));
            Assert.That(Reject("{\"laneCount\": 4, \"tempo\": {\"changes\": [{\"bpm\": 120}]}, \"notes\": []}").Item, Is.EqualTo("tempo.changes[0].beat"));
            Assert.That(Reject("{\"laneCount\": 4, \"tempo\": {\"changes\": [{\"beat\": 0, \"bpm\": 120}, {\"beat\": 2, \"bpm\": 120, \"beatsPerBar\": 3}]}, \"notes\": []}").Item, Is.EqualTo("tempo.changes"));
            Assert.That(Reject("{\"laneCount\": 4, \"tempo\": {\"offsetSeconds\": 99999, \"changes\": [{\"beat\": 0, \"bpm\": 120}]}, \"notes\": []}").Item, Is.EqualTo("tempo.offsetSeconds"));
            Assert.That(Reject("{\"laneCount\": 4, " + _tempo + ", \"notes\": [{\"lane\": 0, \"beat\": 0}]}").Item, Is.EqualTo("notes[0].id"));
            Assert.That(Reject("{\"laneCount\": 4, " + _tempo + ", \"notes\": [{\"id\": \"a\", \"beat\": 0}]}").Item, Is.EqualTo("notes[0].lane"));
            Assert.That(Reject("{\"laneCount\": 4, " + _tempo + ", \"notes\": [{\"id\": \"a\", \"lane\": 0.5, \"beat\": 0}]}").Item, Is.EqualTo("notes[0].lane"));
            Assert.That(Reject("{\"laneCount\": 4, " + _tempo + ", \"notes\": [{\"id\": \"a\", \"lane\": 0, \"beat\": -1}]}").Item, Is.EqualTo("notes[0].beat"));
            Assert.That(Reject("{\"laneCount\": 4, " + _tempo + ", \"notes\": [{\"id\": \"a\", \"lane\": 0, \"beat\": 0, \"holdBeats\": -1}]}").Item, Is.EqualTo("notes[0].holdBeats"));
            Assert.That(Reject("{\"laneCount\": 4, " + _tempo + ", \"notes\": [{\"id\": \"a\", \"lane\": 0, \"beat\": 0}, {\"id\": \"a\", \"lane\": 1, \"beat\": 1}]}").Item, Is.EqualTo("notes[1].id"));
            Assert.That(Reject("{\"laneCount\": 4, " + _tempo + ", \"notes\": [{\"id\": \"a\", \"lane\": 0, \"beat\": 0, \"length\": 1}]}").Item, Is.EqualTo("notes[0].length"));
            Assert.That(Reject("{\"laneCount\": 4, " + _tempo + ", \"notes\": [], \"title\": \"x\"}").Item, Is.EqualTo("title"));
        }

        [Test]
        public void BrokenJsonIsRefused()
        {
            Assert.Throws<TuningJsonException>(() => ChartJson.Parse("{\"notes\": [", _source));
            Assert.Throws<TuningJsonException>(() => ChartJson.Parse("[]", _source));
            Assert.Throws<ArgumentNullException>(() => ChartJson.Parse(null, _source));
            Assert.Throws<ArgumentNullException>(() => ChartJson.Write(null));
        }

        private static string[] IdsOf(Chart chart)
        {
            var ids = new string[chart.Notes.Count];
            for (var i = 0; i < ids.Length; i++)
            {
                ids[i] = chart.Notes[i].Id;
            }

            return ids;
        }

        private static TuningJsonException Reject(string json)
        {
            return Assert.Throws<TuningJsonException>(() => ChartJson.Parse(json, _source));
        }
    }
}
