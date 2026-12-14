using GameKit.Core;

namespace Rhythm.Core
{
    // 1 つの判定の出来事。表示はこの列から判定の文字・早い遅い・コンボを出す。値は判定を足した後のもの。
    public readonly struct Judgment
    {
        public Judgment(string noteId, int lane, NotePart part, JudgeResult result, double beat, long score, int combo, float gauge)
        {
            NoteId = noteId ?? string.Empty;
            Lane = lane;
            Part = part;
            Result = result;
            Beat = beat;
            Score = score;
            Combo = combo;
            Gauge = gauge;
        }

        public string NoteId { get; }

        public int Lane { get; }

        public NotePart Part { get; }

        public JudgeResult Result { get; }

        // 判定を決めた拍。叩いた・離した拍か、外れと決めたときの曲の拍。
        public double Beat { get; }

        public long Score { get; }

        public int Combo { get; }

        public float Gauge { get; }

        public bool IsMiss => Result.IsMiss;
    }
}
