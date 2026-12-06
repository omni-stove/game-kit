using System.Collections.Generic;

namespace Platformer.Core
{
    // Resources/Platformer/input.json の操作の名前。名前の食い違いを同梱の JSON を読むテストで見つけるため、ここに 1 か所で持つ。
    public static class InputActions
    {
        public const string MapName = "Platformer";

        public const string Move = "Move";
        public const string Jump = "Jump";
        public const string Dash = "Dash";
        public const string Attack = "Attack";

        // InputFrame に入れないのは、やり直しが 1 回の進行 (Game.Step) の外で、セーブへ戻るか新しい Game を作る操作だから。
        public const string Restart = "Restart";

        public static IReadOnlyList<string> All { get; } = new[] { Move, Jump, Dash, Attack, Restart };
    }
}
