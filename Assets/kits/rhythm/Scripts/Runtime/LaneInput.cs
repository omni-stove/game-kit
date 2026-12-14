namespace Rhythm.Runtime
{
    // 1 つのレーンを押したか離した出来事。時刻は dspTime で持ち、曲の拍には読む側が SongBeats で直す。
    public readonly struct LaneInput
    {
        public LaneInput(int lane, bool isPress, double dspTime)
        {
            Lane = lane;
            IsPress = isPress;
            DspTime = dspTime;
        }

        public int Lane { get; }

        public bool IsPress { get; }

        public double DspTime { get; }
    }
}
