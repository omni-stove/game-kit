using GameKit.Core;
using TopDown.Core;

namespace TopDown.Runtime
{
    // 場面から曲の枠を選ぶのを Runtime に置くのは、TopDown.Core の進行に音の型を入れないため。
    // このキットにメニューは無いので、遊んでいる間と終わりだけを当てる。
    public static class MusicCues
    {
        public const MusicCue Playing = MusicCue.Match;

        // 時間切れも倒れたのも、部屋を抜けられなかった負けとして同じ曲にする。
        public static MusicCue For(Outcome outcome)
        {
            switch (outcome)
            {
                case Outcome.None:
                    return Playing;
                case Outcome.Won:
                    return MusicCue.Victory;
                default:
                    return MusicCue.Defeat;
            }
        }
    }
}
