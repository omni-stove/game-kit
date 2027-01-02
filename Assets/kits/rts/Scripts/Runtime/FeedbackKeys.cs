using System.Collections.Generic;

namespace Rts.Runtime
{
    // Resources/Rts/feedback.json の key。大きな出来事だけに絞るのは、撃ち合いのたびに揺らすと、大人数の戦闘で振動が止まらなくなるため。
    // 同じ出来事の音は feedback.json の sound で鳴らすので、ここに挙げた出来事は Bootstrap が効果音を直に鳴らさない。
    public static class FeedbackKeys
    {
        public const string BuildingDestroyed = SoundKeys.BuildingDestroyed;
        public const string Won = SoundKeys.Won;
        public const string Lost = SoundKeys.Lost;

        public static IReadOnlyList<string> All { get; } = new[] { BuildingDestroyed, Won, Lost };
    }
}
