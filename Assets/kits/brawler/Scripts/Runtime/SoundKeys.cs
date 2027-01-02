using System.Collections.Generic;
using Brawler.Core;

namespace Brawler.Runtime
{
    // Resources/Brawler/sounds.json と feedback.json の key。Brawler.Core に置かないのは、進行に音と手触りの名前を持ち込まないため。
    public static class SoundKeys
    {
        public const string Hit = "hit";
        public const string PlayerHurt = "playerHurt";
        public const string Grab = "grab";
        public const string Special = "special";
        public const string KnockDown = "knockDown";
        public const string Defeated = "defeated";
        public const string PropBroken = "propBroken";
        public const string PickedUp = "pickedUp";
        public const string SectionLocked = "sectionLocked";
        public const string SectionCleared = "sectionCleared";
        public const string LifeLost = "lifeLost";
        public const string Won = "won";
        public const string Lost = "lost";

        public static IReadOnlyList<string> All { get; } = new[]
        {
            Hit, PlayerHurt, Grab, Special, KnockDown, Defeated, PropBroken, PickedUp, SectionLocked, SectionCleared, LifeLost, Won, Lost,
        };

        // 音を鳴らさない出来事は null。当たりは誰が受けたかで分けるので、自機の番号を受け取る。
        public static string For(BrawlEvent e, int player)
        {
            switch (e.Kind)
            {
                case BrawlEventKind.Hit:
                    return e.Target == player ? PlayerHurt : Hit;
                case BrawlEventKind.Grabbed:
                    return Grab;
                case BrawlEventKind.SpecialPaid:
                    return Special;
                default:
                    return null;
            }
        }

        public static string For(GameEventKind kind)
        {
            switch (kind)
            {
                case GameEventKind.SectionLocked:
                    return SectionLocked;
                case GameEventKind.SectionCleared:
                    return SectionCleared;
                case GameEventKind.KnockedDown:
                    return KnockDown;
                case GameEventKind.Defeated:
                    return Defeated;
                case GameEventKind.PropBroken:
                    return PropBroken;
                case GameEventKind.PickedUp:
                    return PickedUp;
                case GameEventKind.LifeLost:
                    return LifeLost;
                case GameEventKind.Won:
                    return Won;
                case GameEventKind.Lost:
                    return Lost;
                default:
                    return null;
            }
        }
    }
}
