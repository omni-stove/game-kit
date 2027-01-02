using System.Collections.Generic;

namespace Rts.Runtime
{
    // Resources/Rts/sounds.json の key。名前は前の Sounds の欄の名前にそろえ、カタログへ移すときに欄の名前をそのまま Id にできるようにする。
    // Rts.Core に置かないのは、進行に音の名前を持ち込まないため。
    public static class SoundKeys
    {
        public const string Select = "select";
        public const string Command = "command";

        // 命令や経済の頼みを断られたとき。
        public const string Refused = "refused";

        // 人の陣営から見えていて、画面に映っている所で誰かが撃ったとき。
        public const string Shot = "shot";

        public const string UnitDestroyed = "unitDestroyed";
        public const string BuildingDestroyed = "buildingDestroyed";
        public const string BuildingPlaced = "buildingPlaced";
        public const string Constructed = "constructed";
        public const string Produced = "produced";
        public const string Won = "won";
        public const string Lost = "lost";

        public static IReadOnlyList<string> All { get; } = new[]
        {
            Select, Command, Refused, Shot, UnitDestroyed, BuildingDestroyed, BuildingPlaced, Constructed, Produced, Won, Lost,
        };
    }
}
