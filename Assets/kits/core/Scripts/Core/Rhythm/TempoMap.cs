using System;
using System.Collections.Generic;
using System.Globalization;

namespace GameKit.Core
{
    // 拍と曲の秒を相互に変える。offsetSeconds は曲の頭から拍 0 までの秒で、負なら拍 0 は曲の頭より前にある。
    // 最初の変化点より前 (負の拍・拍 0 より前の秒) は最初の BPM のまま延ばす。
    public sealed class TempoMap
    {
        // 拍を小数で書くと 1/3 拍などが割り切れないので、小節の境目はこの幅までの差を同じ拍とみなす。
        public const double BeatTolerance = 1e-6;

        public const double MaxOffsetSeconds = 3600.0;

        private readonly TempoChange[] _changes;
        private readonly double[] _startSeconds;
        private readonly Meter[] _meters;

        // 引数名は譜面 JSON の項目名と同じにする。SpecJsonReader が ArgumentException の ParamName で断った項目を示すため。
        public TempoMap(IEnumerable<TempoChange> changes, double offsetSeconds = 0.0)
        {
            if (changes == null)
            {
                throw new ArgumentNullException(nameof(changes));
            }

            if (!(SpecGuard.IsFinite(offsetSeconds) && Math.Abs(offsetSeconds) <= MaxOffsetSeconds))
            {
                throw new ArgumentOutOfRangeException(
                    nameof(offsetSeconds), offsetSeconds, "offsetSeconds must be a finite number between -" + Text(MaxOffsetSeconds) + " and " + Text(MaxOffsetSeconds));
            }

            var list = new List<TempoChange>();
            foreach (var change in changes)
            {
                list.Add(change ?? throw new ArgumentException("changes must not contain null", nameof(changes)));
            }

            if (list.Count == 0)
            {
                throw new ArgumentException("a tempo map needs at least one change", nameof(changes));
            }

            if (list[0].Beat != 0.0)
            {
                throw new ArgumentException("the first tempo change must be at beat 0, but is at beat " + Text(list[0].Beat), nameof(changes));
            }

            _changes = list.ToArray();
            _startSeconds = new double[_changes.Length];
            var meters = new List<Meter> { new Meter(0.0, 0, _changes[0].BeatsPerBar) };
            for (var i = 1; i < _changes.Length; i++)
            {
                var previous = _changes[i - 1];
                var change = _changes[i];
                if (!(change.Beat > previous.Beat))
                {
                    throw new ArgumentException(
                        "change " + Index(i) + " is at beat " + Text(change.Beat) + ", which is not after the beat " + Text(previous.Beat) + " of the change before it",
                        nameof(changes));
                }

                _startSeconds[i] = _startSeconds[i - 1] + ((change.Beat - previous.Beat) * previous.SecondsPerBeat);

                var meter = meters[meters.Count - 1];
                if (change.BeatsPerBar != meter.BeatsPerBar)
                {
                    // 小節の途中で拍子を変えると、それより後の小節の頭が書いた人の数え方とずれるので断る。
                    var bars = (change.Beat - meter.StartBeat) / meter.BeatsPerBar;
                    var whole = Math.Round(bars);
                    if (Math.Abs(bars - whole) * meter.BeatsPerBar > BeatTolerance)
                    {
                        throw new ArgumentException(
                            "change " + Index(i) + " changes the beats per bar at beat " + Text(change.Beat) + ", which is not the start of a bar",
                            nameof(changes));
                    }

                    meters.Add(new Meter(change.Beat, meter.StartBar + (int)whole, change.BeatsPerBar));
                }
            }

            _meters = meters.ToArray();
            Changes = Array.AsReadOnly(_changes);
            OffsetSeconds = offsetSeconds;
        }

        public static TempoMap Constant(double bpm, double offsetSeconds = 0.0, int beatsPerBar = TempoChange.DefaultBeatsPerBar)
        {
            return new TempoMap(new[] { new TempoChange(0.0, bpm, beatsPerBar) }, offsetSeconds);
        }

        public IReadOnlyList<TempoChange> Changes { get; }

        public double OffsetSeconds { get; }

        public double SecondsAt(double beat)
        {
            SpecGuard.Finite(beat, nameof(beat));
            var i = LastAtOrBefore(_changes.Length, index => _changes[index].Beat, beat);
            var change = _changes[i];
            return OffsetSeconds + _startSeconds[i] + ((beat - change.Beat) * change.SecondsPerBeat);
        }

        public double BeatAt(double seconds)
        {
            SpecGuard.Finite(seconds, nameof(seconds));
            var local = seconds - OffsetSeconds;
            var i = LastAtOrBefore(_startSeconds.Length, index => _startSeconds[index], local);
            var change = _changes[i];
            return change.Beat + ((local - _startSeconds[i]) / change.SecondsPerBeat);
        }

        public double BpmAt(double beat)
        {
            return ChangeAt(beat).Bpm;
        }

        public TempoChange ChangeAt(double beat)
        {
            SpecGuard.Finite(beat, nameof(beat));
            return _changes[LastAtOrBefore(_changes.Length, index => _changes[index].Beat, beat)];
        }

        public int BeatsPerBarAt(double beat)
        {
            SpecGuard.Finite(beat, nameof(beat));
            return _meters[LastAtOrBefore(_meters.Length, index => _meters[index].StartBeat, beat)].BeatsPerBar;
        }

        // 小節は拍 0 を含む小節を 0 と数える。拍 0 より前は負の小節になる。
        public int BarAt(double beat)
        {
            SpecGuard.Finite(beat, nameof(beat));
            var meter = _meters[LastAtOrBefore(_meters.Length, index => _meters[index].StartBeat, beat)];
            var bar = meter.StartBar + Math.Floor(((beat - meter.StartBeat) / meter.BeatsPerBar) + (BeatTolerance / meter.BeatsPerBar));
            if (bar < int.MinValue || bar > int.MaxValue)
            {
                throw new ArgumentOutOfRangeException(nameof(beat), beat, "beat is too far from beat 0 to count its bar");
            }

            return (int)bar;
        }

        public double BarStartBeat(int bar)
        {
            var meter = _meters[LastAtOrBefore(_meters.Length, index => _meters[index].StartBar, bar)];
            return meter.StartBeat + ((double)(bar - meter.StartBar) * meter.BeatsPerBar);
        }

        private static int LastAtOrBefore(int count, Func<int, double> keyOf, double value)
        {
            var low = 0;
            var high = count - 1;
            var found = 0;
            while (low <= high)
            {
                var middle = low + ((high - low) / 2);
                if (keyOf(middle) <= value)
                {
                    found = middle;
                    low = middle + 1;
                }
                else
                {
                    high = middle - 1;
                }
            }

            return found;
        }

        private static string Text(double value)
        {
            return JsonWriter.DoubleText(value);
        }

        private static string Index(int value)
        {
            return value.ToString(CultureInfo.InvariantCulture);
        }

        private sealed class Meter
        {
            public Meter(double startBeat, int startBar, int beatsPerBar)
            {
                StartBeat = startBeat;
                StartBar = startBar;
                BeatsPerBar = beatsPerBar;
            }

            public double StartBeat { get; }

            public int StartBar { get; }

            public int BeatsPerBar { get; }
        }
    }
}
