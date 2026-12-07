using System.Collections.Generic;
using GameKit.Core;

namespace Rts.Core
{
    public static class ResourcesJson
    {
        public const string ResourcesItem = "resources";

        private const string _kind = "rts resources JSON";

        public static IReadOnlyList<string> ItemNames { get; } = new[] { ResourcesItem };

        public static IReadOnlyList<string> ResourceItemNames { get; } = new[] { RtsJson.IdItem, RtsJson.NameKeyItem, RtsJson.VisualIdItem };

        public static IdTable<ResourceSpec> Parse(string text, string sourceName)
        {
            return SpecJsonReader.Read(text, sourceName, _kind, ItemNames, fields => RtsJson.ReadCatalog(
                fields, ResourcesItem, ResourceItemNames, Read, resource => resource.Id, ResourceSpec.Create, ResourceSpec.Defaults));
        }

        private static ResourceSpec Read(ServerDataJson.Fields fields)
        {
            return new ResourceSpec(
                SpecJsonReader.RequireText(fields, RtsJson.IdItem),
                fields.ReadString(RtsJson.NameKeyItem, null),
                fields.ReadString(RtsJson.VisualIdItem, null));
        }
    }
}
