using System;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    // Unity の EditMode テストと dotnet/GameKit.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class ChartTests
    {
        private static readonly string[] _expectedSortedIds = { "a", "c", "b", "d" };

        [Test]
        public void NotesAreSortedByBeatThenLane()
        {
            var chart = new Chart(TempoMap.Constant(120), 4, new[]
            {
                new ChartNote("d", 0, 3),
                new ChartNote("b", 2, 1),
                new ChartNote("a", 1, 0),
                new ChartNote("c", 0, 1),
            });

            Assert.That(IdsOf(chart), Is.EqualTo(_expectedSortedIds));
            Assert.That(chart.Problems, Is.Empty);
            Assert.That(chart.HasProblems, Is.False);
            Assert.That(chart.Find("b").Lane, Is.EqualTo(2));
            Assert.That(chart.Find("missing"), Is.Null);
            Assert.That(chart.Find(null), Is.Null);
        }

        [Test]
        public void NotesKnowTheirSeconds()
        {
            var chart = new Chart(
                new TempoMap(new[] { new TempoChange(0, 120), new TempoChange(4, 180) }),
                2,
                new[] { new ChartNote("hold", 0, 2, 4) });

            var hold = chart.Find("hold");
            Assert.That(hold.IsHold, Is.True);
            Assert.That(hold.EndBeat, Is.EqualTo(6.0));
            Assert.That(chart.SecondsOf(hold), Is.EqualTo(1.0).Within(1e-9));
            Assert.That(chart.EndSecondsOf(hold), Is.EqualTo(2.0 + (2.0 / 3.0)).Within(1e-9));
            Assert.That(chart.EndBeat, Is.EqualTo(6.0));
        }

        [Test]
        public void ALaneOutsideTheChartIsAProblem()
        {
            var chart = new Chart(TempoMap.Constant(120), 4, new[]
            {
                new ChartNote("in", 3, 0),
                new ChartNote("past", 4, 1),
                new ChartNote("below", -1, 2),
            });

            Assert.That(chart.Problems.Count, Is.EqualTo(2));
            Assert.That(chart.Problems[0].File, Is.EqualTo("chart"));
            Assert.That(chart.Problems[0].Item, Is.EqualTo("notes[1].lane"));
            Assert.That(chart.Problems[0].Problem, Is.EqualTo("is 4, but the chart has lanes 0 to 3"));
            Assert.That(chart.Problems[1].Item, Is.EqualTo("notes[2].lane"));
            Assert.That(chart.Notes.Count, Is.EqualTo(3));
        }

        [Test]
        public void TwoNotesOnTheSameLaneAndBeatAreAProblem()
        {
            var chart = new Chart(TempoMap.Constant(120), 4, new[]
            {
                new ChartNote("first", 1, 2),
                new ChartNote("other lane", 2, 2),
                new ChartNote("second", 1, 2.0000001),
            });

            Assert.That(chart.Problems.Count, Is.EqualTo(1));
            Assert.That(chart.Problems[0].Item, Is.EqualTo("notes[2].beat"));
            Assert.That(chart.Problems[0].Problem, Does.Contain("note 'first' already is"));
        }

        [Test]
        public void ANoteInsideAHoldIsAProblem()
        {
            var chart = new Chart(TempoMap.Constant(120), 2, new[]
            {
                new ChartNote("hold", 0, 0, 4),
                new ChartNote("inside", 0, 2),
                new ChartNote("at end", 0, 4),
                new ChartNote("next lane", 1, 2),
            });

            Assert.That(chart.Problems.Count, Is.EqualTo(1));
            Assert.That(chart.Problems[0].Item, Is.EqualTo("notes[1].beat"));
            Assert.That(chart.Problems[0].Problem, Does.Contain("inside the hold of note 'hold' (beats 0 to 4)"));
        }

        [Test]
        public void ABadChartIsRefused()
        {
            var tempo = TempoMap.Constant(120);

            Assert.That(Assert.Throws<ArgumentNullException>(() => new Chart(null, 4, Array.Empty<ChartNote>())).ParamName, Is.EqualTo("tempo"));
            Assert.That(Assert.Throws<ArgumentOutOfRangeException>(() => new Chart(tempo, 0, Array.Empty<ChartNote>())).ParamName, Is.EqualTo("laneCount"));
            Assert.That(Assert.Throws<ArgumentOutOfRangeException>(() => new Chart(tempo, Chart.MaxLanes + 1, Array.Empty<ChartNote>())).ParamName, Is.EqualTo("laneCount"));
            Assert.Throws<ArgumentNullException>(() => new Chart(tempo, 4, null));
            Assert.Throws<ArgumentException>(() => new Chart(tempo, 4, new ChartNote[] { null }));
            Assert.Throws<ArgumentException>(() => new Chart(tempo, 4, new[] { new ChartNote("a", 0, 0), new ChartNote("a", 1, 1) }));
        }

        [Test]
        public void ABadNoteNamesItsArgument()
        {
            Assert.That(Assert.Throws<ArgumentException>(() => new ChartNote(" ", 0, 0)).ParamName, Is.EqualTo("id"));
            Assert.That(Assert.Throws<ArgumentOutOfRangeException>(() => new ChartNote("a", 0, -1)).ParamName, Is.EqualTo("beat"));
            Assert.That(Assert.Throws<ArgumentOutOfRangeException>(() => new ChartNote("a", 0, double.NaN)).ParamName, Is.EqualTo("beat"));
            Assert.That(Assert.Throws<ArgumentOutOfRangeException>(() => new ChartNote("a", 0, 0, -1)).ParamName, Is.EqualTo("holdBeats"));
            Assert.That(Assert.Throws<ArgumentOutOfRangeException>(() => new ChartNote("a", 0, 0, double.NaN)).ParamName, Is.EqualTo("holdBeats"));
            Assert.That(new ChartNote(" a ", 0, 0).Id, Is.EqualTo("a"));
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
    }
}
