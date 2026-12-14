namespace GameKit.Core
{
    public enum LatencyCalibrationStatus
    {
        Measured,

        // 測った値が補正の範囲を出たので、範囲の端に寄せた。
        Clamped,

        // 外れ値を捨てた後に残った叩きが MinTaps に足りず、補正値を出さなかった。
        TooFewTaps,
    }
}
