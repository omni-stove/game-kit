using System.Collections.Generic;
using GameKit.Core;

namespace Rts.Core
{
    public static class TerrainJson
    {
        public const string TerrainItem = "terrain";

        public const string PassableItem = "passable";
        public const string BuildableItem = "buildable";

        private const string _kind = "rts terrain JSON";

        public static IReadOnlyList<string> ItemNames { get; } = new[] { TerrainItem };

        public static IReadOnlyList<string> TerrainItemNames { get; } = new[]
        {
            RtsJson.IdItem, RtsJson.NameKeyItem, RtsJson.VisualIdItem, PassableItem, BuildableItem,
        };

        public static Catalog<TerrainSpec> Parse(string text, string sourceName)
        {
            return SpecJsonReader.Read(text, sourceName, _kind, ItemNames, fields => RtsJson.ReadCatalog(
                fields, TerrainItem, TerrainItemNames, Read, kind => kind.Id, TerrainSpec.Create, TerrainSpec.Defaults));
        }

        private static TerrainSpec Read(ServerDataJson.Fields fields)
        {
            return new TerrainSpec(
                SpecJsonReader.RequireText(fields, RtsJson.IdItem),
                fields.ReadString(RtsJson.NameKeyItem, null),
                fields.ReadString(RtsJson.VisualIdItem, null),
                fields.ReadBool(PassableItem, TerrainSpec.DefaultPassable),
                fields.ReadBool(BuildableItem, TerrainSpec.DefaultBuildable));
        }
    }
}
