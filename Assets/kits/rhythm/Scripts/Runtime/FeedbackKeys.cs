using System.Collections.Generic;

namespace Rhythm.Runtime
{
    // Resources/Rhythm/feedback.json の key。Rhythm.Core に置かないのは、進行に手触りの名前を持ち込まないため。
    // 叩くたびの判定に振動を付けないのは、続けて揺れると次の叩きの拍を取りにくくなるため。
    public static class FeedbackKeys
    {
        public const string Won = "won";
        public const string Lost = "lost";

        public static IReadOnlyList<string> All { get; } = new[] { Won, Lost };
    }
}
