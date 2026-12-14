using GameKit.Core;
using Rhythm.Core;

namespace Rhythm.Tests
{
    // 譜面は 120 BPM・ずれ 0 にし、1 拍を 0.5 秒にする。2 進で割り切れる時刻だけを使い、比べる値に丸めの誤差を入れない。
    internal static class TestCharts
    {
        public const double Bpm = 120.0;
        public const double SecondsPerBeat = 0.5;

        public static TempoMap Tempo { get; } = TempoMap.Constant(Bpm);

        public static Chart ChartOf(params ChartNote[] notes)
        {
            return new Chart(Tempo, Spec.DefaultLaneCount, notes);
        }

        public static Game GameOf(params ChartNote[] notes)
        {
            return new Game(Spec.Default, ChartOf(notes));
        }

        public static ChartNote Tap(string id, int lane, double beat)
        {
            return new ChartNote(id, lane, beat);
        }

        public static ChartNote Hold(string id, int lane, double beat, double holdBeats)
        {
            return new ChartNote(id, lane, beat, holdBeats);
        }
    }
}
