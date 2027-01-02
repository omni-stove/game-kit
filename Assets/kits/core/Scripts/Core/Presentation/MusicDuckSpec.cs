using System;
using System.Globalization;

namespace GameKit.Core
{
    public sealed class MusicDuckSpec
    {
        // 声の帯域とぶつかる BGM を聞き取りを邪魔しないところまで下げつつ、曲が途切れたようには聞こえない大きさ。
        public const float DefaultDuckedLevel = 0.35f;

        public const float DefaultDuckSeconds = 0.25f;

        // 下げるより戻すほうを長くするのは、声の直後に曲が急に膨らむと耳につくため。
        public const float DefaultRestoreSeconds = 0.8f;

        // 続けて話す間の息継ぎほどの間では戻さない。
        public const float DefaultRestoreDelaySeconds = 0.4f;

        // 日本語の台詞を読み上げるおよその速さ (1 秒に 8 文字ほど) に合わせる。
        public const float DefaultSpeechSecondsPerCharacter = 0.12f;

        public const float DefaultSpeechMinSeconds = 1f;

        public const float DefaultSpeechMaxSeconds = 8f;

        public static MusicDuckSpec Default { get; } = new MusicDuckSpec();

        public MusicDuckSpec(
            float duckedLevel = DefaultDuckedLevel,
            float duckSeconds = DefaultDuckSeconds,
            float restoreSeconds = DefaultRestoreSeconds,
            float restoreDelaySeconds = DefaultRestoreDelaySeconds,
            float speechSecondsPerCharacter = DefaultSpeechSecondsPerCharacter,
            float speechMinSeconds = DefaultSpeechMinSeconds,
            float speechMaxSeconds = DefaultSpeechMaxSeconds)
        {
            DuckedLevel = SpecGuard.Fraction(duckedLevel, nameof(duckedLevel));
            DuckSeconds = SpecGuard.NonNegativeFinite(duckSeconds, nameof(duckSeconds));
            RestoreSeconds = SpecGuard.NonNegativeFinite(restoreSeconds, nameof(restoreSeconds));
            RestoreDelaySeconds = SpecGuard.NonNegativeFinite(restoreDelaySeconds, nameof(restoreDelaySeconds));
            SpeechSecondsPerCharacter = SpecGuard.NonNegativeFinite(speechSecondsPerCharacter, nameof(speechSecondsPerCharacter));
            SpeechMinSeconds = SpecGuard.NonNegativeFinite(speechMinSeconds, nameof(speechMinSeconds));
            SpeechMaxSeconds = SpecGuard.NonNegativeFinite(speechMaxSeconds, nameof(speechMaxSeconds));
            if (speechMaxSeconds < speechMinSeconds)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(speechMaxSeconds),
                    speechMaxSeconds,
                    nameof(speechMaxSeconds) + " must not be less than " + nameof(speechMinSeconds));
            }
        }

        // 声の間に BGM に掛ける倍率。
        public float DuckedLevel { get; }

        // 元の大きさから DuckedLevel まで下げきる秒数。
        public float DuckSeconds { get; }

        // DuckedLevel から元の大きさまで戻しきる秒数。
        public float RestoreSeconds { get; }

        // 最後の声が終わってから戻し始めるまでの秒数。
        public float RestoreDelaySeconds { get; }

        public float SpeechSecondsPerCharacter { get; }

        public float SpeechMinSeconds { get; }

        public float SpeechMaxSeconds { get; }

        // 声の素材の長さが分からないときに、文の長さから話している秒数を見積もる。空白は読まないので数えない。
        public float SpeechSeconds(string text)
        {
            if (text == null)
            {
                throw new ArgumentNullException(nameof(text));
            }

            var count = 0;
            var elements = StringInfo.GetTextElementEnumerator(text);
            while (elements.MoveNext())
            {
                var element = (string)elements.Current;
                if (!string.IsNullOrWhiteSpace(element))
                {
                    count++;
                }
            }

            var seconds = count * SpeechSecondsPerCharacter;
            return Math.Min(SpeechMaxSeconds, Math.Max(SpeechMinSeconds, seconds));
        }
    }
}
