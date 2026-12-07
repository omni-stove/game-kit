using System.Collections.Generic;
using GameKit.Core;

namespace Rts.Core
{
    public sealed class ResourceSpec
    {
        public const string OreId = "ore";
        public const string WoodId = "wood";

        public ResourceSpec(string id, string nameKey = null, string visualId = null)
        {
            Id = SpecLists.Id(id, nameof(id));
            NameKey = SpecGuard.NameKey(nameKey);
            VisualId = SpecGuard.ReferenceId(visualId);
        }

        public static IdTable<ResourceSpec> Defaults { get; } = Create(new[]
        {
            new ResourceSpec(OreId, "rts.resource.ore", "rts.resource.ore"),
            new ResourceSpec(WoodId, "rts.resource.wood", "rts.resource.wood"),
        });

        public string Id { get; }

        public string NameKey { get; }

        public string VisualId { get; }

        public static IdTable<ResourceSpec> Create(IReadOnlyList<ResourceSpec> resources)
        {
            return new IdTable<ResourceSpec>(resources, resource => resource.Id, ResourcesJson.ResourcesItem, false);
        }
    }
}
