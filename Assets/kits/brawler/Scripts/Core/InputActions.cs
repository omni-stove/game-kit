using System.Collections.Generic;

namespace Brawler.Core
{
    // Resources/Brawler/input.json の操作の名前。名前の食い違いを同梱の JSON を読むテストで見つけるため、ここに 1 か所で持つ。
    public static class InputActions
    {
        public const string MapName = "Brawler";

        public const string Move = "Move";
        public const string Attack = "Attack";
        public const string Jump = "Jump";
        public const string Special = "Special";
        public const string Grab = "Grab";
        public const string Run = "Run";

        // InputFrame に入れないのは、やり直しが 1 回の進行 (Game.Step) の外で、新しい Game を作る操作だから。
        public const string Restart = "Restart";

        // InputFrame に入れないのは、止めている間は Game.Step を呼ばないため。
        public const string Pause = "Pause";

        // ポーズの間もこれだけは有効のままにし、もう一度押して閉じられるようにする。マップの名前を付けるのは、別のマップの同じ名前と取り違えないため。
        public const string PausePath = MapName + "/" + Pause;

        public static IReadOnlyList<string> All { get; } = new[] { Move, Attack, Jump, Special, Grab, Run, Restart, Pause };
    }
}
