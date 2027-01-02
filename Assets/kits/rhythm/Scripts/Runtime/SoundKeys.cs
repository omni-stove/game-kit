using System;

namespace Rhythm.Runtime
{
    // Resources/Rhythm/sounds.json の key と、SoundCatalog のクリップの Id。Rhythm.Core に置かないのは、進行に音の名前を持ち込まないため。
    // 前の版のブートストラップの Sounds の欄の名前をそのままキーにし、欄からカタログへ移すときに迷わないようにする。
    public static class SoundKeys
    {
        // レーンを叩いたとき、判定を待たずに鳴らす。
        public const string Hit = "hit";

        public const string Miss = "miss";

        // 音の遅れを測るときのクリックを頭から並べた音。SongClock が鳴らすので SoundPlayer では鳴らさず、カタログから引くだけにする。
        public const string Calibration = "calibration";

        // 曲を終えたときの手触り (feedback.json) から鳴らす。
        public const string Won = "won";

        public const string Lost = "lost";

        public const string JudgePrefix = "judge.";

        // 判定の段の音。段の Id は tuning.json の judges の id なので、ゲームが段を替えればキーも替わる。
        public static string Judge(string tierId)
        {
            if (string.IsNullOrWhiteSpace(tierId))
            {
                throw new ArgumentException("the judge tier id must not be empty", nameof(tierId));
            }

            return JudgePrefix + tierId;
        }

        // 曲の音は songs.json の audioId をそのままキーにする。SongClock が鳴らすので SoundPlayer では鳴らさない。
        public static string Song(string audioId)
        {
            if (string.IsNullOrWhiteSpace(audioId))
            {
                throw new ArgumentException("the audio id must not be empty", nameof(audioId));
            }

            return audioId;
        }
    }
}
