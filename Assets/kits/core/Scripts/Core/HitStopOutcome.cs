namespace GameKit.Core
{
    public enum HitStopOutcome
    {
        Requested,

        KeptLonger,

        Refused,

        // 当たるたびに例外で止めないよう、強さの Id の誤りは時間を変えずに結果で返す。
        UnknownStrength,
    }
}
