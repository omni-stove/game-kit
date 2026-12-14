using System;

namespace GameKit.Core
{
    public sealed class ChartNote
    {
        // 引数名は譜面 JSON の項目名と同じにする。SpecJsonReader が ArgumentException の ParamName で断った項目を示すため。
        // lane は譜面のレーン数を知らないと範囲を決められないので、ここでは断らず Chart.Problems で返す。
        public ChartNote(string id, int lane, double beat, double holdBeats = 0.0)
        {
            if (!(beat >= 0.0 && beat <= TempoChange.MaxBeat))
            {
                throw new ArgumentOutOfRangeException(nameof(beat), beat, "beat must be between 0 and " + JsonWriter.DoubleText(TempoChange.MaxBeat));
            }

            if (!(holdBeats >= 0.0 && beat + holdBeats <= TempoChange.MaxBeat))
            {
                throw new ArgumentOutOfRangeException(
                    nameof(holdBeats), holdBeats, "holdBeats must not be negative, and the hold must end by beat " + JsonWriter.DoubleText(TempoChange.MaxBeat));
            }

            Id = SpecLists.Id(id, nameof(id));
            Lane = lane;
            Beat = beat;
            HoldBeats = holdBeats;
        }

        public string Id { get; }

        public int Lane { get; }

        public double Beat { get; }

        public double HoldBeats { get; }

        public bool IsHold => HoldBeats > 0.0;

        public double EndBeat => Beat + HoldBeats;
    }
}
