using System.Collections.Generic;

namespace Shmup.Core
{
    // Resources/Shmup/input.json の操作の名前。名前の食い違いを同梱の JSON を読むテストで見つけるため、ここに 1 か所で持つ。
    public static class InputActions
    {
        public const string MapName = "Shmup";

        public const string Move = "Move";
        public const string Focus = "Focus";
        public const string Shot = "Shot";
        public const string Bomb = "Bomb";

        // InputFrame に入れないのは、やり直しが 1 ステージの進行 (Game) の外で、新しい Game を作り直す操作だから。
        public const string Restart = "Restart";

        // ポーズも Game の外で、開いている間は刻みを進めない操作なので InputFrame に入れない。
        public const string Pause = "Pause";

        public static IReadOnlyList<string> All { get; } = new[] { Move, Focus, Shot, Bomb, Restart, Pause };

        // ポーズを開いている間も閉じるために効かせておくアクション。マップの名前も付けるのは、ほかのマップの同じ名前と取り違えないため。
        public static string PausePath => MapName + "/" + Pause;
    }
}
