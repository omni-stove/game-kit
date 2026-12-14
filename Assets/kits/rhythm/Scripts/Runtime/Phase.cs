namespace Rhythm.Runtime
{
    // ブートストラップの流れ。曲を選ぶ → (補正値が保存されていなければ) 音の遅れを測る → 遊ぶ → 結果 → 曲を選ぶ、と進む。
    public enum Phase
    {
        None,
        Choosing,
        Calibrating,
        Playing,
        Results,
    }
}
