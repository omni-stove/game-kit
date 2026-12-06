using System.Collections.Generic;
using GameKit.Core;

namespace Rts.Core
{
    public static class UnitsJson
    {
        public const string UnitsItem = "units";

        public const string MaxHealthItem = "maxHealth";
        public const string SpeedItem = "speed";
        public const string RadiusItem = "radius";

        private const string _kind = "rts units JSON";

        public static IReadOnlyList<string> ItemNames { get; } = new[] { UnitsItem };

        public static IReadOnlyList<string> UnitItemNames { get; } = new[]
        {
            RtsJson.IdItem, RtsJson.NameKeyItem, RtsJson.VisualIdItem, MaxHealthItem, SpeedItem, RadiusItem,
        };

        public static Catalog<UnitSpec> Parse(string text, string sourceName)
        {
            return SpecJsonReader.Read(text, sourceName, _kind, ItemNames, fields => RtsJson.ReadCatalog(
                fields, UnitsItem, UnitItemNames, Read, unit => unit.Id, UnitSpec.Create, UnitSpec.Defaults));
        }

        private static UnitSpec Read(ServerDataJson.Fields fields)
        {
            return new UnitSpec(
                SpecJsonReader.RequireText(fields, RtsJson.IdItem),
                fields.ReadString(RtsJson.NameKeyItem, null),
                fields.ReadString(RtsJson.VisualIdItem, null),
                fields.ReadInt(MaxHealthItem, UnitSpec.DefaultMaxHealth),
                fields.ReadFloat(SpeedItem, UnitSpec.DefaultSpeed),
                fields.ReadFloat(RadiusItem, UnitSpec.DefaultRadius));
        }
    }
}
