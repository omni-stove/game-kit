using System.Collections.Generic;
using GameKit.Core;

namespace Rts.Core
{
    public sealed class TerrainSpec
    {
        public const string GroundId = "ground";
        public const string RockId = "rock";
        public const string WaterId = "water";

        public const bool DefaultPassable = true;
        public const bool DefaultBuildable = true;

        public TerrainSpec(string id, string nameKey = null, string visualId = null, bool passable = DefaultPassable, bool buildable = DefaultBuildable)
        {
            Id = SpecLists.Id(id, nameof(id));
            NameKey = SpecGuard.NameKey(nameKey);
            VisualId = SpecGuard.ReferenceId(visualId);
            Passable = passable;
            Buildable = buildable;
        }

        public static IdTable<TerrainSpec> Defaults { get; } = Create(new[]
        {
            new TerrainSpec(GroundId, "rts.terrain.ground", "rts.terrain.ground"),
            new TerrainSpec(RockId, "rts.terrain.rock", "rts.terrain.rock", passable: false, buildable: false),
            new TerrainSpec(WaterId, "rts.terrain.water", "rts.terrain.water", passable: false, buildable: false),
        });

        public string Id { get; }

        public string NameKey { get; }

        public string VisualId { get; }

        public bool Passable { get; }

        public bool Buildable { get; }

        public static IdTable<TerrainSpec> Create(IReadOnlyList<TerrainSpec> terrain)
        {
            return new IdTable<TerrainSpec>(terrain, kind => kind.Id, TerrainJson.TerrainItem, false);
        }
    }
}
