using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using GameKit.Core;

namespace Rhythm.Core
{
    // 1 曲の進行。曲の拍は呼ぶ側が音の時計から出して渡す。Unity に依存させないのは、EditMode のテストと dotnet のテストで同じ規則を機器無しで進めるため。
    // 叩くだけのノーツは叩きを 1 回、長押しは叩きと離しを 1 回ずつ判定する。全部の判定が済むか Finish を呼ぶと Outcome を決める。
    public sealed class Game
    {
        private const int _none = -1;

        private readonly ChartNote[] _notes;
        private readonly double[] _headSeconds;
        private readonly double[] _endSeconds;
        private readonly int[] _headTier;
        private readonly int[][] _laneNotes;
        private readonly int[] _nextInLane;
        private readonly int[] _holding;
        private readonly int[] _tierCounts;
        private readonly List<Judgment> _judgments = new List<Judgment>();
        private int _remaining;

        public Game(Spec spec, Chart chart)
        {
            Spec = spec ?? throw new ArgumentNullException(nameof(spec));
            Chart = chart ?? throw new ArgumentNullException(nameof(chart));

            // 重なったノーツはどれを叩いたか決められず、範囲外のレーンは叩けないので、遊ぶ前に断る。
            if (chart.HasProblems)
            {
                var problem = chart.Problems[0];
                throw new ArgumentException("the chart has problems; " + problem.Item + " " + problem.Problem, nameof(chart));
            }

            if (chart.LaneCount > spec.LaneCount)
            {
                throw new ArgumentException(
                    "the chart has " + chart.LaneCount + " lanes, but the tuning plays only " + spec.LaneCount + "; raise laneCount in tuning.json", nameof(chart));
            }

            var count = chart.Notes.Count;
            _notes = new ChartNote[count];
            _headSeconds = new double[count];
            _endSeconds = new double[count];
            _headTier = new int[count];
            var lanes = new List<int>[spec.LaneCount];
            for (var lane = 0; lane < lanes.Length; lane++)
            {
                lanes[lane] = new List<int>();
            }

            for (var i = 0; i < count; i++)
            {
                var note = chart.Notes[i];
                _notes[i] = note;
                _headSeconds[i] = chart.SecondsOf(note);
                _endSeconds[i] = chart.EndSecondsOf(note);
                _headTier[i] = JudgeResult.MissIndex;
                lanes[note.Lane].Add(i);
                JudgmentCount += note.IsHold ? 2 : 1;
            }

            _laneNotes = new int[lanes.Length][];
            for (var lane = 0; lane < lanes.Length; lane++)
            {
                _laneNotes[lane] = lanes[lane].ToArray();
            }

            _nextInLane = new int[spec.LaneCount];
            _holding = new int[spec.LaneCount];
            for (var lane = 0; lane < _holding.Length; lane++)
            {
                _holding[lane] = _none;
            }

            _tierCounts = new int[spec.Judges.Count];
            _remaining = JudgmentCount;
            MaxScore = (long)JudgmentCount * spec.TopScore;
            Gauge = spec.StartGauge;
            Judgments = new ReadOnlyCollection<Judgment>(_judgments);
        }

        public event Action<Judgment> Judged;

        public event Action<Outcome> Ended;

        public Spec Spec { get; }

        public Chart Chart { get; }

        // 最後に Advance・Finish で受けた拍。
        public double Beat { get; private set; }

        public long Score { get; private set; }

        public int Combo { get; private set; }

        public int MaxCombo { get; private set; }

        public float Gauge { get; private set; }

        public int Misses { get; private set; }

        // 長押しは叩きと離しで 2 つに数える。
        public int JudgmentCount { get; }

        public long MaxScore { get; }

        // 判定した順に並べる。表示は前に読んだ数から先を読めば、新しい判定だけを受け取れる。
        public IReadOnlyList<Judgment> Judgments { get; }

        public Outcome Outcome { get; private set; }

        public bool IsOver => Outcome != Outcome.None;

        public bool IsAboveClear => Gauge >= Spec.ClearGauge;

        public int CountOf(string tierId)
        {
            var index = Spec.Windows.IndexOf(tierId);
            return index == JudgeResult.MissIndex ? 0 : _tierCounts[index];
        }

        public bool IsHolding(int lane)
        {
            RequireLane(lane);
            return _holding[lane] != _none;
        }

        // 曲の拍を進め、叩かれずに一番広い段を過ぎたノーツを外れにし、終わりまで押し続けた長押しの離しを判定する。
        public void Advance(double beat)
        {
            SpecGuard.Finite(beat, nameof(beat));
            if (IsOver)
            {
                return;
            }

            Beat = beat;
            var seconds = SecondsAt(beat);
            for (var lane = 0; lane < _holding.Length; lane++)
            {
                // 長押しの後のノーツは長押しの終わりより後にあるので、離しを先に判定して判定の列を時刻の順に保つ。
                var held = _holding[lane];
                if (held != _none && seconds >= _endSeconds[held])
                {
                    _holding[lane] = _none;
                    Add(held, NotePart.Tail, HeldTail(held, 0.0), beat);
                }

                MissPassed(lane, beat, seconds);
            }

            EndIfDone();
        }

        // 叩いたレーンの、まだ叩かれていない一番早いノーツを判定する。どの段にも入らないほど早ければ何もせず false を返す。
        public bool Press(int lane, double beat)
        {
            RequireLane(lane);
            SpecGuard.Finite(beat, nameof(beat));
            if (IsOver || _holding[lane] != _none)
            {
                return false;
            }

            var seconds = SecondsAt(beat);
            MissPassed(lane, beat, seconds);
            var index = NextInLane(lane);
            var result = index == _none ? JudgeResult.Miss(0.0) : Spec.Windows.Judge(seconds, _headSeconds[index]);
            if (result.IsMiss)
            {
                EndIfDone();
                return false;
            }

            _nextInLane[lane]++;
            Add(index, NotePart.Head, result, beat);
            if (_notes[index].IsHold)
            {
                _headTier[index] = result.TierIndex;
                if (seconds >= _endSeconds[index])
                {
                    Add(index, NotePart.Tail, HeldTail(index, 0.0), beat);
                }
                else
                {
                    _holding[lane] = index;
                }
            }

            EndIfDone();
            return true;
        }

        // 押している長押しの離しを判定する。終わりの releaseWindowMs より前に離せば外れ。押していなければ false を返す。
        public bool Release(int lane, double beat)
        {
            RequireLane(lane);
            SpecGuard.Finite(beat, nameof(beat));
            var index = IsOver ? _none : _holding[lane];
            if (index == _none)
            {
                return false;
            }

            _holding[lane] = _none;
            var offset = SecondsAt(beat) - _endSeconds[index];
            var result = offset >= -Spec.ReleaseWindowSeconds - JudgeWindows.BoundaryToleranceSeconds
                ? HeldTail(index, Math.Min(offset, 0.0))
                : JudgeResult.Miss(offset);
            Add(index, NotePart.Tail, result, beat);
            EndIfDone();
            return true;
        }

        // 曲が終わったときに呼ぶ。押している長押しはこの拍で離したとし、まだ判定していないノーツは外れにして Outcome を決める。
        public void Finish(double beat)
        {
            Advance(beat);
            if (IsOver)
            {
                return;
            }

            for (var lane = 0; lane < _holding.Length; lane++)
            {
                Release(lane, beat);
                if (IsOver)
                {
                    return;
                }
            }

            var seconds = SecondsAt(beat);
            for (var lane = 0; lane < _laneNotes.Length; lane++)
            {
                for (var index = NextInLane(lane); index != _none; index = NextInLane(lane))
                {
                    _nextInLane[lane]++;
                    MissHead(index, beat, seconds);
                }
            }

            End();
        }

        private void MissPassed(int lane, double beat, double seconds)
        {
            for (var index = NextInLane(lane); index != _none && Spec.Windows.HasPassed(seconds - _headSeconds[index]); index = NextInLane(lane))
            {
                _nextInLane[lane]++;
                MissHead(index, beat, seconds);
            }
        }

        // 叩かなかった長押しは離しも外れにする。離しだけ残すと、押していないのに離しを待ち続けるため。
        private void MissHead(int index, double beat, double seconds)
        {
            Add(index, NotePart.Head, JudgeResult.Miss(seconds - _headSeconds[index]), beat);
            if (_notes[index].IsHold)
            {
                Add(index, NotePart.Tail, JudgeResult.Miss(0.0), beat);
            }
        }

        // 離しは叩きと同じ段にする。離しの時刻で段を分けると、終わりまで押し続けた人が叩きより低い段を取ることがあるため。
        private JudgeResult HeldTail(int index, double offsetSeconds)
        {
            var tier = _headTier[index];
            return new JudgeResult(tier, Spec.Judges[tier].Id, offsetSeconds);
        }

        private void Add(int index, NotePart part, JudgeResult result, double beat)
        {
            _remaining--;
            if (result.IsHit)
            {
                var judge = Spec.Judges[result.TierIndex];
                Score += judge.Score;
                Combo++;
                MaxCombo = Math.Max(MaxCombo, Combo);
                _tierCounts[result.TierIndex]++;
                Gauge = ClampGauge(Gauge + judge.Gauge);
            }
            else
            {
                Combo = 0;
                Misses++;
                Gauge = ClampGauge(Gauge + Spec.MissGauge);
            }

            var note = _notes[index];
            var judgment = new Judgment(note.Id, note.Lane, part, result, beat, Score, Combo, Gauge);
            _judgments.Add(judgment);
            Judged?.Invoke(judgment);
        }

        private void EndIfDone()
        {
            if (_remaining == 0)
            {
                End();
            }
        }

        private void End()
        {
            if (IsOver)
            {
                return;
            }

            Outcome = IsAboveClear ? Outcome.Won : Outcome.Lost;
            Ended?.Invoke(Outcome);
        }

        private int NextInLane(int lane)
        {
            var notes = _laneNotes[lane];
            var next = _nextInLane[lane];
            return next < notes.Length ? notes[next] : _none;
        }

        private float ClampGauge(float value)
        {
            return Math.Max(0f, Math.Min(Spec.GaugeMax, value));
        }

        private double SecondsAt(double beat)
        {
            return Chart.Tempo.SecondsAt(beat);
        }

        private void RequireLane(int lane)
        {
            if (lane < 0 || lane >= Spec.LaneCount)
            {
                throw new ArgumentOutOfRangeException(nameof(lane), lane, "lane must be between 0 and " + (Spec.LaneCount - 1));
            }
        }
    }
}
