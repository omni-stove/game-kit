using System.Collections.Generic;

namespace Action3D.Runtime
{
    // sounds.json の key と feedback.json の sound に書く、効果音の名前。Action3D.Core に置かないのは、進行に音の名前を持ち込まないため。
    public static class SoundKeys
    {
        // 地上のジャンプ・二段ジャンプ・壁ジャンプで鳴らす。
        public const string Jump = "jump";
        public const string Pound = "pound";
        public const string Coin = "coin";
        public const string Star = "star";
        public const string DoorOpened = "doorOpened";
        public const string Stomp = "stomp";
        public const string Hurt = "hurt";
        public const string Fell = "fell";
        public const string Won = "won";
        public const string Lost = "lost";

        public static IReadOnlyList<string> All { get; } = new[]
        {
            Jump, Pound, Coin, Star, DoorOpened, Stomp, Hurt, Fell, Won, Lost,
        };
    }
}
