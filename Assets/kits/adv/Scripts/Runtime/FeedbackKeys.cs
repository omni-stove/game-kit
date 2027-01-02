using System.Collections.Generic;

namespace Adv.Runtime
{
    // ブートストラップが出す手触り (振動と画面効果) のキー。feedback.json の feedbacks の key に書く。音は SoundKeys の同じ出来事で別に鳴らす。
    public static class FeedbackKeys
    {
        public const string Present = "present";

        public const string Correct = "correct";

        public const string Wrong = "wrong";

        public static readonly IReadOnlyList<string> All = new[] { Present, Correct, Wrong };
    }
}
