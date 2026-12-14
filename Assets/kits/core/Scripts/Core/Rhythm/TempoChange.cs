using System;

namespace GameKit.Core
{
    // テンポ表の 1 つの変化点。拍は 4 分音符を 1 拍と数え、bpm はこの拍から次の変化点までの速さ、beatsPerBar は 1 小節の拍数。
    public sealed class TempoChange
    {
        public const int DefaultBeatsPerBar = 4;

        // 0 や極端に小さい BPM は秒が溢れるので断る。止まる演出 (BPM 0) はこの表では書けない。
        public const double MinBpm = 1.0;
        public const double MaxBpm = 100000.0;

        public const int MaxBeatsPerBar = 64;

        // 譜面の拍の上限。1 曲は数千拍に収まり、これを超える値は書き誤りなので断る。
        public const double MaxBeat = 1000000.0;

        // 引数名は譜面 JSON の項目名と同じにする。SpecJsonReader が ArgumentException の ParamName で断った項目を示すため。
        public TempoChange(double beat, double bpm, int beatsPerBar = DefaultBeatsPerBar)
        {
            if (!(beat >= 0.0 && beat <= MaxBeat))
            {
                throw new ArgumentOutOfRangeException(nameof(beat), beat, "beat must be between 0 and " + JsonWriter.DoubleText(MaxBeat));
            }

            if (!(bpm >= MinBpm && bpm <= MaxBpm))
            {
                throw new ArgumentOutOfRangeException(nameof(bpm), bpm, "bpm must be between " + JsonWriter.DoubleText(MinBpm) + " and " + JsonWriter.DoubleText(MaxBpm));
            }

            if (beatsPerBar < 1 || beatsPerBar > MaxBeatsPerBar)
            {
                throw new ArgumentOutOfRangeException(nameof(beatsPerBar), beatsPerBar, "beatsPerBar must be between 1 and " + MaxBeatsPerBar);
            }

            Beat = beat;
            Bpm = bpm;
            BeatsPerBar = beatsPerBar;
        }

        public double Beat { get; }

        public double Bpm { get; }

        public int BeatsPerBar { get; }

        public double SecondsPerBeat => 60.0 / Bpm;
    }
}
