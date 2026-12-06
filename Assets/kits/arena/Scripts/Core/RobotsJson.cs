using System;
using System.Collections.Generic;
using GameKit.Core;

namespace Arena.Core
{
    public static class RobotsJson
    {
        public const string RobotsItem = "robots";

        public const string IdItem = "id";
        public const string NameKeyItem = "nameKey";
        public const string LoadoutItem = "loadout";
        public const string BehaviorIdItem = "behaviorId";

        private const string _kind = "arena robots JSON";

        public static IReadOnlyList<string> ItemNames { get; } = new[] { RobotsItem };

        public static IReadOnlyList<string> RobotItemNames { get; } = new[] { IdItem, NameKeyItem, LoadoutItem, BehaviorIdItem };

        // 項目名をスロットの綴りと同じにするのは、組めないスロットを LoadoutException の Slot から項目のパスへ戻すため。
        public static IReadOnlyList<string> LoadoutItemNames => PartSlots.Names;

        // robots を書かなければ既定の機体を使う。空の配列は「機体無し」と読む。
        // 機体のパーツは parts から引けるかをここで確かめ、組めない機体を試合の途中でなく読み込みで断る。
        public static RobotCatalog Parse(string text, string sourceName, PartCatalog parts)
        {
            if (parts == null)
            {
                throw new ArgumentNullException(nameof(parts));
            }

            return SpecJsonReader.Read(text, sourceName, _kind, ItemNames, fields =>
            {
                var robots = SpecJsonReader.ReadList(fields, RobotsItem, RobotItemNames, ReadRobot);
                var written = robots != null;
                if (!written)
                {
                    robots = new List<RobotSpec>(RobotCatalog.Default.Robots);
                }

                var ids = new HashSet<string>(StringComparer.Ordinal);
                for (var i = 0; i < robots.Count; i++)
                {
                    var robot = robots[i];
                    var element = fields.ElementPath(RobotsItem, i);
                    if (!ids.Add(robot.Id))
                    {
                        throw fields.Rejected(element + "." + IdItem, "id '" + robot.Id + "' is used by more than one robot");
                    }

                    foreach (var slot in PartSlots.All)
                    {
                        try
                        {
                            RobotStatsComposer.Resolve(robot.Loadout, parts, slot);
                        }
                        catch (LoadoutException e)
                        {
                            // 書いていない既定の機体を項目のパスで示すと、ファイルに無い場所を探させるので、robots を書くよう促す。
                            throw written
                                ? fields.Rejected(element + "." + LoadoutItem + "." + PartSlots.NameOf(slot), e.Message, e)
                                : fields.Rejected(null, "the built-in robot '" + robot.Id + "' cannot be built from these parts (" + e.Message + "); write " + RobotsItem, e);
                        }
                    }
                }

                return new RobotCatalog(robots);
            });
        }

        private static RobotSpec ReadRobot(ServerDataJson.Fields fields)
        {
            var id = SpecJsonReader.RequireText(fields, IdItem);
            var loadoutFields = fields.Object(LoadoutItem, LoadoutItemNames);
            if (loadoutFields == null)
            {
                throw fields.Rejected(fields.ItemPath(LoadoutItem), "a robot needs a loadout");
            }

            var loadout = new Loadout(
                loadoutFields.ReadString(PartSlots.NameOf(PartSlot.Frame), null),
                loadoutFields.ReadString(PartSlots.NameOf(PartSlot.Legs), null),
                loadoutFields.ReadString(PartSlots.NameOf(PartSlot.Gun), null),
                loadoutFields.ReadString(PartSlots.NameOf(PartSlot.Bomb), null),
                loadoutFields.ReadString(PartSlots.NameOf(PartSlot.Pod), null));
            return new RobotSpec(id, fields.ReadString(NameKeyItem, null), loadout, fields.ReadString(BehaviorIdItem, null));
        }
    }
}
