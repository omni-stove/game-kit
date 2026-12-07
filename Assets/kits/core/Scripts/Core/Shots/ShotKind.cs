using System;
using System.Collections.Generic;

namespace GameKit.Core
{
    public enum ShotKind
    {
        Straight,
        Homing,
        Arc,
        Placed,
        Pod,
    }

    public static class ShotKinds
    {
        public static IReadOnlyList<ShotKind> All { get; } = new[] { ShotKind.Straight, ShotKind.Homing, ShotKind.Arc, ShotKind.Placed, ShotKind.Pod };

        // JSON の綴りを列挙の名前と分けるのは、JSON を小文字でそろえ、列挙の名前を変えても書いたデータが読めるようにするため。
        public static IReadOnlyList<string> Names { get; } = new[] { "straight", "homing", "arc", "placed", "pod" };

        public static string NameOf(ShotKind kind)
        {
            for (var i = 0; i < All.Count; i++)
            {
                if (All[i] == kind)
                {
                    return Names[i];
                }
            }

            throw new ArgumentOutOfRangeException(nameof(kind), kind, "is not a defined ShotKind");
        }

        public static ShotKind FromName(string name)
        {
            for (var i = 0; i < Names.Count; i++)
            {
                if (string.Equals(Names[i], name, StringComparison.Ordinal))
                {
                    return All[i];
                }
            }

            throw new ArgumentOutOfRangeException(nameof(name), name, "must be one of " + string.Join(", ", Names));
        }

        public static bool Steers(ShotKind kind)
        {
            return kind == ShotKind.Homing || kind == ShotKind.Pod;
        }
    }
}
