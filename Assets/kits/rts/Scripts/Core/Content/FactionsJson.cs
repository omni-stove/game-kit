using System.Collections.Generic;
using GameKit.Core;

namespace Rts.Core
{
    public static class FactionsJson
    {
        public const string FactionsItem = "factions";

        private const string _kind = "rts factions JSON";

        public static IReadOnlyList<string> ItemNames { get; } = new[] { FactionsItem };

        public static IReadOnlyList<string> FactionItemNames { get; } = new[] { RtsJson.IdItem, RtsJson.NameKeyItem, RtsJson.VisualIdItem };

        public static IdTable<FactionSpec> Parse(string text, string sourceName)
        {
            return SpecJsonReader.Read(text, sourceName, _kind, ItemNames, fields => RtsJson.ReadCatalog(
                fields, FactionsItem, FactionItemNames, Read, faction => faction.Id, FactionSpec.Create, FactionSpec.Defaults));
        }

        private static FactionSpec Read(ServerDataJson.Fields fields)
        {
            return new FactionSpec(
                SpecJsonReader.RequireText(fields, RtsJson.IdItem),
                fields.ReadString(RtsJson.NameKeyItem, null),
                fields.ReadString(RtsJson.VisualIdItem, null));
        }
    }
}
