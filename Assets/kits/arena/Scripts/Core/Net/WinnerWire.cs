using System;
using GameKit.Core;
using GameKit.Net;

namespace Arena.Core.Net
{
    // Side の値をそのまま送らず 1 機目・2 機目で送るのは、両方の画面で同じ側を勝ちにするのに、陣営の列挙の並びに頼らないため。
    public static class WinnerWire
    {
        public const byte None = 0;
        public const byte First = 1;
        public const byte Second = 2;

        public static byte Of(Side? winner)
        {
            if (!winner.HasValue)
            {
                return None;
            }

            if (winner.Value == Game.SideOf(Game.FirstId))
            {
                return First;
            }

            if (winner.Value == Game.SideOf(Game.SecondId))
            {
                return Second;
            }

            throw new ArgumentOutOfRangeException(nameof(winner), winner, "the side is in neither seat of a duel");
        }

        public static Side? Read(MessageReader reader)
        {
            if (reader == null)
            {
                throw new ArgumentNullException(nameof(reader));
            }

            return SideOf(reader.ReadByteBelow(Second + 1, "winner"));
        }

        public static Side? SideOf(byte value)
        {
            switch (value)
            {
                case None:
                    return null;
                case First:
                    return Game.SideOf(Game.FirstId);
                case Second:
                    return Game.SideOf(Game.SecondId);
                default:
                    throw new ArgumentOutOfRangeException(nameof(value), value, "the winner must be 0-2");
            }
        }
    }
}
