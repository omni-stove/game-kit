using System.Collections.Generic;
using GameKit.Runtime;

namespace Rpg.Runtime
{
    // 手触り (振動) のキー。feedback.json の feedbacks の key に書く値。
    public static class FeedbackKeys
    {
        public const string Hit = "hit";
        public const string Defeat = "defeat";
        public const string Encounter = "encounter";

        public static IReadOnlyList<string> All { get; } = new[] { Hit, Defeat, Encounter };

        public static bool Play(FeedbackPlayer feedback, string key)
        {
            return feedback != null && feedback.Play(key);
        }
    }
}
