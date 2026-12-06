using System;
using GameKit.Core;

namespace Platformer.Core
{
    // 部屋の端の開いた所。start と length はマスで数え、Left・Right なら下から、Up・Down なら左からの行・列。
    // 引数名を JSON の項目名と同じにするのは、SpecJsonReader が断った引数名からどの項目の誤りかを示すため。
    public sealed class ExitSpec
    {
        public ExitSpec(string id, ExitSide side, int start, int length, string to, string toExit)
        {
            Id = Required(id, nameof(id));
            Side = SpecGuard.Defined(side, nameof(side));
            Start = SpecGuard.NonNegative(start, nameof(start));
            Length = SpecGuard.AtLeast(length, 1, nameof(length));
            To = Required(to, nameof(to));
            ToExit = Required(toExit, nameof(toExit));
        }

        public string Id { get; }

        public ExitSide Side { get; }

        public int Start { get; }

        public int Length { get; }

        // つながる部屋の Id。
        public string To { get; }

        // つながる部屋の中の、出てくる出口の Id。
        public string ToExit { get; }

        public int End => Start + Length;

        public bool IsVertical => Side == ExitSide.Up || Side == ExitSide.Down;

        public static ExitSide Opposite(ExitSide side)
        {
            switch (side)
            {
                case ExitSide.Left:
                    return ExitSide.Right;
                case ExitSide.Right:
                    return ExitSide.Left;
                case ExitSide.Up:
                    return ExitSide.Down;
                case ExitSide.Down:
                    return ExitSide.Up;
                default:
                    throw new ArgumentOutOfRangeException(nameof(side), side, "not a defined ExitSide");
            }
        }

        // along はマスの単位で、Left・Right なら高さ、Up・Down なら横の位置。
        public bool Spans(float along)
        {
            return along >= Start && along < End;
        }

        internal static string Required(string id, string paramName)
        {
            var trimmed = SpecGuard.ReferenceId(id);
            if (trimmed.Length == 0)
            {
                throw new ArgumentException(paramName + " must not be empty", paramName);
            }

            return trimmed;
        }
    }
}
