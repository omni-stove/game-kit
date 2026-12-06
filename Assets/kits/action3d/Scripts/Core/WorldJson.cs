using System.Collections.Generic;
using System.Numerics;
using GameKit.Core;

namespace Action3D.Core
{
    // stages.json の読み方。位置と大きさは [x, y, z] で書き、箱は min と max の角で書く。
    public static class WorldJson
    {
        public const string HubItem = "hub";
        public const string StagesItem = "stages";

        public const string IdItem = "id";
        public const string NameKeyItem = "nameKey";
        public const string VisualIdItem = "visualId";
        public const string StartItem = "start";
        public const string FallLimitItem = "fallLimit";
        public const string BlocksItem = "blocks";
        public const string PlatformsItem = "platforms";
        public const string CheckpointsItem = "checkpoints";
        public const string StarsItem = "stars";
        public const string CoinsItem = "coins";
        public const string EnemiesItem = "enemies";
        public const string DoorsItem = "doors";

        public const string MinItem = "min";
        public const string MaxItem = "max";
        public const string SizeItem = "size";
        public const string PathItem = "path";
        public const string SpeedItem = "speed";
        public const string RespawnItem = "respawn";
        public const string AtItem = "at";
        public const string KindItem = "kind";
        public const string PatrolItem = "patrol";
        public const string ToItem = "to";
        public const string StarsNeededItem = "starsNeeded";

        private const string _kind = "action3d stages JSON";

        public static IReadOnlyList<string> ItemNames { get; } = new[] { HubItem, StagesItem };

        public static IReadOnlyList<string> StageItemNames { get; } = new[]
        {
            IdItem, NameKeyItem, VisualIdItem, StartItem, FallLimitItem, BlocksItem, PlatformsItem, CheckpointsItem, StarsItem, CoinsItem, EnemiesItem, DoorsItem,
        };

        public static IReadOnlyList<string> BlockItemNames { get; } = new[] { MinItem, MaxItem };

        public static IReadOnlyList<string> PlatformItemNames { get; } = new[] { IdItem, SizeItem, PathItem, SpeedItem };

        public static IReadOnlyList<string> CheckpointItemNames { get; } = new[] { IdItem, MinItem, MaxItem, RespawnItem };

        public static IReadOnlyList<string> PickupItemNames { get; } = new[] { IdItem, AtItem };

        public static IReadOnlyList<string> EnemyItemNames { get; } = new[] { IdItem, KindItem, AtItem, PatrolItem };

        public static IReadOnlyList<string> DoorItemNames { get; } = new[] { IdItem, ToItem, StarsNeededItem, MinItem, MaxItem };

        // stages を書かなければ既定のステージを使う。扉や星はステージの Id でつながるので、一部だけを既定に戻すとつながらなくなるため。
        public static WorldSpec Parse(string text, string sourceName)
        {
            return SpecJsonReader.Read(text, sourceName, _kind, ItemNames, fields =>
            {
                var stages = SpecJsonReader.ReadList(fields, StagesItem, StageItemNames, ReadStage);
                if (stages == null)
                {
                    return WorldSpec.Default;
                }

                var hub = SpecJsonReader.RequireText(fields, HubItem);
                return SpecJsonReader.Build(fields, ItemNames, () => new WorldSpec(hub, stages));
            });
        }

        private static StageSpec ReadStage(ServerDataJson.Fields fields)
        {
            return new StageSpec(
                SpecJsonReader.RequireText(fields, IdItem),
                fields.ReadVector3(StartItem),
                fields.ReadFloat(FallLimitItem, StageSpec.DefaultFallLimit),
                SpecJsonReader.ReadList(fields, BlocksItem, BlockItemNames, ReadBox),
                SpecJsonReader.ReadList(fields, PlatformsItem, PlatformItemNames, entry => new PlatformSpec(
                    SpecJsonReader.RequireText(entry, IdItem),
                    entry.ReadVector3(SizeItem),
                    ReadPoints(entry, PathItem),
                    entry.ToFloat(entry.ItemPath(SpeedItem), entry.Require(SpeedItem)))),
                SpecJsonReader.ReadList(fields, CheckpointsItem, CheckpointItemNames, entry => new Checkpoint(
                    SpecJsonReader.RequireText(entry, IdItem), ReadBox(entry), entry.ReadVector3(RespawnItem))),
                SpecJsonReader.ReadList(fields, StarsItem, PickupItemNames, ReadPickup),
                SpecJsonReader.ReadList(fields, CoinsItem, PickupItemNames, ReadPickup),
                SpecJsonReader.ReadList(fields, EnemiesItem, EnemyItemNames, entry => new PlacedEnemySpec(
                    SpecJsonReader.RequireText(entry, IdItem),
                    SpecJsonReader.RequireText(entry, KindItem),
                    entry.ReadVector3(AtItem),
                    ReadPoints(entry, PatrolItem))),
                SpecJsonReader.ReadList(fields, DoorsItem, DoorItemNames, entry => new DoorSpec(
                    SpecJsonReader.RequireText(entry, IdItem),
                    SpecJsonReader.RequireText(entry, ToItem),
                    entry.ToInt(entry.ItemPath(StarsNeededItem), entry.Require(StarsNeededItem)),
                    ReadBox(entry))),
                fields.ReadString(NameKeyItem, null),
                fields.ReadString(VisualIdItem, null));
        }

        private static Aabb ReadBox(ServerDataJson.Fields fields)
        {
            return new Aabb(fields.ReadVector3(MinItem), fields.ReadVector3(MaxItem));
        }

        private static PickupSpec ReadPickup(ServerDataJson.Fields fields)
        {
            return new PickupSpec(SpecJsonReader.RequireText(fields, IdItem), fields.ReadVector3(AtItem));
        }

        // [x, y, z] の並び。書かなければ空にする。
        private static List<Vector3> ReadPoints(ServerDataJson.Fields fields, string name)
        {
            var nodes = fields.Array(name);
            var points = new List<Vector3>(nodes.Count);
            for (var i = 0; i < nodes.Count; i++)
            {
                var item = fields.ElementPath(name, i);
                var node = nodes[i];
                if (node.Kind != JsonNodeKind.Array || node.Elements.Count != 3)
                {
                    throw fields.Invalid(item, node, "must be an array of 3 numbers (x, y, z), but is " + node.Describe());
                }

                points.Add(new Vector3(
                    fields.ToFloat(item + "[0]", node.Elements[0]),
                    fields.ToFloat(item + "[1]", node.Elements[1]),
                    fields.ToFloat(item + "[2]", node.Elements[2])));
            }

            return points;
        }
    }
}
