using System;
using GameKit.Core;

namespace GameKit.Runtime
{
    // マイクの音から話した区切りを切り出すときの調整値。秒は 16 kHz にした後の音の長さで数える。
    public sealed class VoiceCaptureSpec
    {
        public const float DefaultStartLevel = 0.02f;
        public const float DefaultSilenceSeconds = 0.8f;
        public const float DefaultMaxSeconds = 15f;
        public const float DefaultMinSeconds = 0.25f;
        public const float DefaultPreRollSeconds = 0.3f;
        public const int DefaultMaxQueued = 2;
        public const string DefaultPushToTalkBinding = "<Keyboard>/v";

        // whisper 系の認識器は 1 度に 30 秒までしか聞かないので、それより長い区切りは作らない。
        public const float MaxSecondsLimit = 30f;

        public static readonly VoiceCaptureSpec Default = new VoiceCaptureSpec();

        public VoiceCaptureSpec(
            float startLevel = DefaultStartLevel,
            float silenceSeconds = DefaultSilenceSeconds,
            float maxSeconds = DefaultMaxSeconds,
            float minSeconds = DefaultMinSeconds,
            float preRollSeconds = DefaultPreRollSeconds,
            int maxQueued = DefaultMaxQueued,
            string pushToTalkBinding = DefaultPushToTalkBinding)
        {
            StartLevel = SpecGuard.Fraction(startLevel, nameof(startLevel));
            if (StartLevel <= 0f)
            {
                throw new ArgumentOutOfRangeException(nameof(startLevel), startLevel, nameof(startLevel) + " must be greater than 0");
            }

            SilenceSeconds = SpecGuard.PositiveFinite(silenceSeconds, nameof(silenceSeconds));
            MaxSeconds = SpecGuard.PositiveFinite(maxSeconds, nameof(maxSeconds));
            if (MaxSeconds > MaxSecondsLimit)
            {
                throw new ArgumentOutOfRangeException(nameof(maxSeconds), maxSeconds, nameof(maxSeconds) + " must be at most " + MaxSecondsLimit);
            }

            MinSeconds = SpecGuard.NonNegativeFinite(minSeconds, nameof(minSeconds));
            if (MinSeconds >= MaxSeconds)
            {
                throw new ArgumentOutOfRangeException(nameof(minSeconds), minSeconds, nameof(minSeconds) + " must be shorter than maxSeconds");
            }

            PreRollSeconds = SpecGuard.NonNegativeFinite(preRollSeconds, nameof(preRollSeconds));
            if (PreRollSeconds > MaxSeconds)
            {
                throw new ArgumentOutOfRangeException(nameof(preRollSeconds), preRollSeconds, nameof(preRollSeconds) + " must not be longer than maxSeconds");
            }

            MaxQueued = SpecGuard.AtLeast(maxQueued, 1, nameof(maxQueued));
            if (string.IsNullOrWhiteSpace(pushToTalkBinding))
            {
                throw new ArgumentException(nameof(pushToTalkBinding) + " must not be empty", nameof(pushToTalkBinding));
            }

            PushToTalkBinding = pushToTalkBinding.Trim();
        }

        // 音の大きさで決める方式で、話し始めとみなす 20 ms ごとの RMS (0 から 1)。
        public float StartLevel { get; }

        // 音の大きさで決める方式で、この秒だけ StartLevel を下回り続けたら話し終わりとする。
        public float SilenceSeconds { get; }

        // どちらの方式でも、この秒に達したら区切って認識に回す。
        public float MaxSeconds { get; }

        // これより短い区切りは、咳やキーの押し損じとみなして認識に回さない。
        public float MinSeconds { get; }

        // 話し始めと決める前の音をこの秒だけ区切りの頭に足し、言い出しの子音を落とさない。
        public float PreRollSeconds { get; }

        // 認識を待つ区切りの数。超えたら古いものから捨てる。
        public int MaxQueued { get; }

        // 押して話すキーを Input Action で渡さなかったときに使う割り当て。
        public string PushToTalkBinding { get; }
    }
}
