using System.Collections.Generic;
using GameKit.Core;

namespace Rts.Core
{
    public static class BuildingsJson
    {
        public const string BuildingsItem = "buildings";

        public const string MaxHealthItem = "maxHealth";
        public const string WidthItem = "width";
        public const string HeightItem = "height";
        public const string BaseItem = "base";

        private const string _kind = "rts buildings JSON";

        public static IReadOnlyList<string> ItemNames { get; } = new[] { BuildingsItem };

        public static IReadOnlyList<string> BuildingItemNames { get; } = new[]
        {
            RtsJson.IdItem, RtsJson.NameKeyItem, RtsJson.VisualIdItem, MaxHealthItem, WidthItem, HeightItem, BaseItem,
        };

        public static Catalog<BuildingSpec> Parse(string text, string sourceName)
        {
            return SpecJsonReader.Read(text, sourceName, _kind, ItemNames, fields => RtsJson.ReadCatalog(
                fields, BuildingsItem, BuildingItemNames, Read, building => building.Id, BuildingSpec.Create, BuildingSpec.Defaults));
        }

        private static BuildingSpec Read(ServerDataJson.Fields fields)
        {
            return new BuildingSpec(
                SpecJsonReader.RequireText(fields, RtsJson.IdItem),
                fields.ReadString(RtsJson.NameKeyItem, null),
                fields.ReadString(RtsJson.VisualIdItem, null),
                fields.ReadInt(MaxHealthItem, BuildingSpec.DefaultMaxHealth),
                fields.ReadInt(WidthItem, BuildingSpec.DefaultWidth),
                fields.ReadInt(HeightItem, BuildingSpec.DefaultHeight),
                fields.ReadBool(BaseItem, BuildingSpec.DefaultIsBase));
        }
    }
}
