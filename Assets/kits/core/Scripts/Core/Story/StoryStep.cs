using System;
using System.Collections.Generic;

namespace GameKit.Core
{
    public enum StoryStepKind
    {
        Next,

        Jump,

        Line,

        Choice,

        Wait,

        // ゲームが Resume を呼ぶまで止まる。証拠を突き付ける画面のように、キットが知らない操作を待つ命令に使う。
        Suspend,

        End,
    }

    // 命令を実行した結果。走らせる側はこれだけを見て次の命令へ進むか止まるかを決める。
    public sealed class StoryStep
    {
        private StoryStep(StoryStepKind kind, string label = "", float seconds = 0f, StoryLine line = null, IReadOnlyList<StoryOption> options = null)
        {
            Kind = kind;
            Label = label;
            Seconds = seconds;
            Line = line;
            Options = options ?? Array.Empty<StoryOption>();
        }

        public static StoryStep Next { get; } = new StoryStep(StoryStepKind.Next);

        public static StoryStep End { get; } = new StoryStep(StoryStepKind.End);

        public static StoryStep Suspend { get; } = new StoryStep(StoryStepKind.Suspend);

        public StoryStepKind Kind { get; }

        public string Label { get; }

        public float Seconds { get; }

        public StoryLine Line { get; }

        public IReadOnlyList<StoryOption> Options { get; }

        public static StoryStep Jump(string label)
        {
            return new StoryStep(StoryStepKind.Jump, SpecLists.Id(label, nameof(label)));
        }

        public static StoryStep Wait(float seconds)
        {
            return new StoryStep(StoryStepKind.Wait, seconds: SpecGuard.NonNegativeFinite(seconds, nameof(seconds)));
        }

        public static StoryStep Show(StoryLine line)
        {
            return new StoryStep(StoryStepKind.Line, line: line ?? throw new ArgumentNullException(nameof(line)));
        }

        // 条件で絞る前の選択肢を渡す。どれが出るかは走らせる側がそのときのフラグで決める。
        public static StoryStep Ask(IReadOnlyList<StoryOption> options)
        {
            if (options == null)
            {
                throw new ArgumentNullException(nameof(options));
            }

            var copy = new StoryOption[options.Count];
            for (var i = 0; i < copy.Length; i++)
            {
                copy[i] = options[i] ?? throw new ArgumentException("options must not contain null", nameof(options));
            }

            return new StoryStep(StoryStepKind.Choice, options: Array.AsReadOnly(copy));
        }
    }
}
