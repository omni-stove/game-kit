using System;
using System.Collections.Generic;
using System.Globalization;

namespace GameKit.Core
{
    // 譜面。ノーツは拍・レーン・書いた順で並べ直して持つ。
    // 重なりと範囲外のレーンは断らず Problems に集める。譜面の編集中は誤りのある譜面も持てないと直せないため。
    public sealed class Chart
    {
        public const string ProblemFile = "chart";

        public const int MaxLanes = 64;

        private readonly Dictionary<string, ChartNote> _byId;

        // 引数名は譜面 JSON の項目名と同じにする。SpecJsonReader が ArgumentException の ParamName で断った項目を示すため。
        public Chart(TempoMap tempo, int laneCount, IEnumerable<ChartNote> notes)
        {
            if (laneCount < 1 || laneCount > MaxLanes)
            {
                throw new ArgumentOutOfRangeException(nameof(laneCount), laneCount, "laneCount must be between 1 and " + Count(MaxLanes));
            }

            if (notes == null)
            {
                throw new ArgumentNullException(nameof(notes));
            }

            var written = new List<ChartNote>();
            _byId = new Dictionary<string, ChartNote>(StringComparer.Ordinal);
            foreach (var note in notes)
            {
                if (note == null)
                {
                    throw new ArgumentException("notes must not contain null", nameof(notes));
                }

                if (_byId.ContainsKey(note.Id))
                {
                    throw new ArgumentException("notes contains the id '" + note.Id + "' twice", nameof(notes));
                }

                _byId.Add(note.Id, note);
                written.Add(note);
            }

            Tempo = tempo ?? throw new ArgumentNullException(nameof(tempo));
            LaneCount = laneCount;

            var order = new int[written.Count];
            for (var i = 0; i < order.Length; i++)
            {
                order[i] = i;
            }

            Array.Sort(order, (a, b) => Compare(written, a, b));
            var sorted = new ChartNote[order.Length];
            for (var i = 0; i < order.Length; i++)
            {
                sorted[i] = written[order[i]];
            }

            Notes = Array.AsReadOnly(sorted);
            Problems = Array.AsReadOnly(FindProblems(written, order, laneCount).ToArray());
        }

        public TempoMap Tempo { get; }

        public int LaneCount { get; }

        public IReadOnlyList<ChartNote> Notes { get; }

        // 項目は書いた順の位置 (notes[2].lane など) で示す。JSON から読んだ譜面ならファイルの中の場所になる。
        public IReadOnlyList<ContentReferenceProblem> Problems { get; }

        public bool HasProblems => Problems.Count > 0;

        public double EndBeat
        {
            get
            {
                var end = 0.0;
                foreach (var note in Notes)
                {
                    end = Math.Max(end, note.EndBeat);
                }

                return end;
            }
        }

        public ChartNote Find(string id)
        {
            return id != null && _byId.TryGetValue(id, out var note) ? note : null;
        }

        public double SecondsOf(ChartNote note)
        {
            return Tempo.SecondsAt(Require(note).Beat);
        }

        public double EndSecondsOf(ChartNote note)
        {
            return Tempo.SecondsAt(Require(note).EndBeat);
        }

        private static int Compare(List<ChartNote> written, int a, int b)
        {
            var byBeat = written[a].Beat.CompareTo(written[b].Beat);
            if (byBeat != 0)
            {
                return byBeat;
            }

            var byLane = written[a].Lane.CompareTo(written[b].Lane);
            return byLane != 0 ? byLane : a.CompareTo(b);
        }

        private static List<ContentReferenceProblem> FindProblems(List<ChartNote> written, int[] order, int laneCount)
        {
            var problems = new List<ContentReferenceProblem>();
            for (var index = 0; index < written.Count; index++)
            {
                var lane = written[index].Lane;
                if (lane < 0 || lane >= laneCount)
                {
                    problems.Add(Problem(
                        index, ChartJson.LaneItem, "is " + Count(lane) + ", but the chart has lanes 0 to " + Count(laneCount - 1)));
                }
            }

            // 同じ拍の 2 つ目と、長押しの途中に置いたノーツは、どちらを叩いたのか判定で決められない。
            var previousByLane = new Dictionary<int, int>();
            var holderByLane = new Dictionary<int, int>();
            var overlaps = new List<KeyValuePair<int, ContentReferenceProblem>>();
            foreach (var index in order)
            {
                var note = written[index];
                if (note.Lane < 0 || note.Lane >= laneCount)
                {
                    continue;
                }

                if (previousByLane.TryGetValue(note.Lane, out var previous)
                    && note.Beat - written[previous].Beat <= TempoMap.BeatTolerance)
                {
                    overlaps.Add(new KeyValuePair<int, ContentReferenceProblem>(index, Problem(
                        index,
                        ChartJson.BeatItem,
                        "puts note '" + note.Id + "' at beat " + Text(note.Beat) + " on lane " + Count(note.Lane) + ", where note '" + written[previous].Id + "' already is")));
                }
                else if (holderByLane.TryGetValue(note.Lane, out var holder)
                    && note.Beat < written[holder].EndBeat - TempoMap.BeatTolerance)
                {
                    var held = written[holder];
                    overlaps.Add(new KeyValuePair<int, ContentReferenceProblem>(index, Problem(
                        index,
                        ChartJson.BeatItem,
                        "puts note '" + note.Id + "' at beat " + Text(note.Beat) + " on lane " + Count(note.Lane) + ", inside the hold of note '" + held.Id
                            + "' (beats " + Text(held.Beat) + " to " + Text(held.EndBeat) + ")")));
                }

                previousByLane[note.Lane] = index;
                if (!holderByLane.TryGetValue(note.Lane, out var current) || note.EndBeat > written[current].EndBeat)
                {
                    holderByLane[note.Lane] = index;
                }
            }

            overlaps.Sort((a, b) => a.Key.CompareTo(b.Key));
            foreach (var overlap in overlaps)
            {
                problems.Add(overlap.Value);
            }

            return problems;
        }

        private static ContentReferenceProblem Problem(int index, string item, string problem)
        {
            return new ContentReferenceProblem(ProblemFile, ChartJson.NotesItem + "[" + Count(index) + "]." + item, problem);
        }

        private static ChartNote Require(ChartNote note)
        {
            return note ?? throw new ArgumentNullException(nameof(note));
        }

        private static string Text(double value)
        {
            return JsonWriter.DoubleText(value);
        }

        private static string Count(int value)
        {
            return value.ToString(CultureInfo.InvariantCulture);
        }
    }
}
