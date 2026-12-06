using System;
using GameKit.Core;

namespace Arena.Core
{
    // 組んだ機体 1 体。名前は表示の文を持たず、キーの文字列 (nameKey) で引かせる。
    public sealed class RobotSpec
    {
        public RobotSpec(string id, string nameKey, Loadout loadout)
        {
            Id = SpecGuard.ReferenceId(id);
            if (Id.Length == 0)
            {
                throw new ArgumentException("id must not be empty", nameof(id));
            }

            NameKey = SpecGuard.NameKey(nameKey);
            Loadout = loadout ?? throw new ArgumentNullException(nameof(loadout));
        }

        public string Id { get; }

        public string NameKey { get; }

        public Loadout Loadout { get; }
    }
}
