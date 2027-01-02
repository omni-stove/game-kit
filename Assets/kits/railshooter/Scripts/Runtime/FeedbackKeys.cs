using System.Collections.Generic;

namespace RailShooter.Runtime
{
    // Resources/RailShooter/feedback.json に手触りを書く大きな出来事。続けて出る出来事に振動やヒットストップを付けると遊びを妨げるので、ここに入れない。
    public static class FeedbackKeys
    {
        public const string PlayerHit = SoundKeys.PlayerHit;
        public const string BossAppeared = SoundKeys.BossAppeared;
        public const string BossPartDown = SoundKeys.BossPartDown;
        public const string Won = SoundKeys.Won;
        public const string Lost = SoundKeys.Lost;

        public static IReadOnlyList<string> All { get; } = new[] { PlayerHit, BossAppeared, BossPartDown, Won, Lost };
    }
}
