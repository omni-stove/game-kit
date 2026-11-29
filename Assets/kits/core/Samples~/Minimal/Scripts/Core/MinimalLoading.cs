using System;
using System.Collections.Generic;

namespace GameKit.Samples.Minimal
{
    // ロード画面のヒントを選ぶ条件のタグ。loading-hints.json の tags はこの語で書く。
    public static class MinimalLoading
    {
        public const string SampleTag = "minimal";
        public const string WonTag = "won";
        public const string TimeUpTag = "timeUp";
        public const string DiedTag = "died";

        private static readonly string[] _sampleOnly = { SampleTag };
        private static readonly string[] _won = { SampleTag, WonTag };
        private static readonly string[] _timeUp = { SampleTag, TimeUpTag };
        private static readonly string[] _died = { SampleTag, DiedTag };

        // 終わり方のタグも渡し、その終わり方に向けたヒント (負けた理由への助言など) を出せるようにする。
        public static IReadOnlyList<string> TagsFor(MinimalOutcome outcome)
        {
            switch (outcome)
            {
                case MinimalOutcome.None:
                    return _sampleOnly;
                case MinimalOutcome.Won:
                    return _won;
                case MinimalOutcome.TimeUp:
                    return _timeUp;
                case MinimalOutcome.Died:
                    return _died;
                default:
                    throw new ArgumentOutOfRangeException(nameof(outcome), outcome, "not a Minimal outcome");
            }
        }
    }
}
