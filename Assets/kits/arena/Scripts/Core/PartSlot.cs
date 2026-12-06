using System;
using System.Collections.Generic;

namespace Arena.Core
{
    public enum PartSlot
    {
        Frame,
        Legs,
        Gun,
        Bomb,
        Pod,
    }

    public static class PartSlots
    {
        public static IReadOnlyList<PartSlot> All { get; } = new[] { PartSlot.Frame, PartSlot.Legs, PartSlot.Gun, PartSlot.Bomb, PartSlot.Pod };

        // JSON の綴りを列挙の名前と分けるのは、JSON を小文字でそろえ、列挙の名前を変えても書いたデータが読めるようにするため。
        public static IReadOnlyList<string> Names { get; } = new[] { "frame", "legs", "gun", "bomb", "pod" };

        public static string NameOf(PartSlot slot)
        {
            for (var i = 0; i < All.Count; i++)
            {
                if (All[i] == slot)
                {
                    return Names[i];
                }
            }

            throw new ArgumentOutOfRangeException(nameof(slot), slot, "is not a defined PartSlot");
        }

        public static PartSlot FromName(string name)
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

        public static bool Shoots(PartSlot slot)
        {
            return slot == PartSlot.Gun || slot == PartSlot.Bomb || slot == PartSlot.Pod;
        }
    }
}
