using System.Collections.Generic;

namespace Shmup.Core
{
    // Resources/Shmup/input.json の操作の名前。InputFrame の欄と 1 つずつ対応させ、名前の食い違いを同梱の JSON を読むテストで見つけるため。
    public static class InputActions
    {
        public const string MapName = "Shmup";

        public const string Move = "Move";
        public const string Focus = "Focus";
        public const string Shot = "Shot";
        public const string Bomb = "Bomb";

        public static IReadOnlyList<string> All { get; } = new[] { Move, Focus, Shot, Bomb };
    }
}
