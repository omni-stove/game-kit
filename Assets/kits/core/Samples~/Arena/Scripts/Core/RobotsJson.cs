using System;
using System.Collections.Generic;
using GameKit.Core;

namespace GameKit.Samples.Arena.Core
{
    public static class RobotsJson
    {
        public const string RobotsItem = "robots";

        public const string IdItem = "id";
        public const string NameKeyItem = "nameKey";
        public const string EquippedListItem = HoldingsJson.EquippedListItem;
        public const string BehaviorIdItem = "behaviorId";

        private const string _kind = "arena robots JSON";

        public static IReadOnlyList<string> ItemNames { get; } = new[] { RobotsItem };

        public static IReadOnlyList<string> RobotItemNames { get; } = new[] { IdItem, NameKeyItem, EquippedListItem, BehaviorIdItem };

        // robots を書かなければ既定の機体を使う。空の配列は「機体無し」と読む。
        // 機体の組は {slotId, itemId} の一覧で書き、parts から組めるかをここで確かめて、組めない機体を試合の途中でなく読み込みで断る。
        public static RobotCatalog Parse(string text, string sourceName, Armory armory)
        {
            if (armory == null)
            {
                throw new ArgumentNullException(nameof(armory));
            }

            return SpecJsonReader.Read(text, sourceName, _kind, ItemNames, fields =>
            {
                var robots = SpecJsonReader.ReadUniqueList(
                    fields, RobotsItem, IdItem, RobotItemNames, entry => ReadRobot(entry, armory), robot => robot.Id, "robot", MissingList.UseDefault);
                if (robots != null)
                {
                    return new RobotCatalog(robots);
                }

                foreach (var robot in RobotCatalog.Default.Robots)
                {
                    var problem = armory.ProblemOf(robot.Equipped, out _);
                    if (problem != null)
                    {
                        // 書いていない既定の機体を項目のパスで示すと、ファイルに無い場所を探させるので、robots を書くよう促す。
                        throw fields.Rejected(null, "the built-in robot '" + robot.Id + "' cannot be built from these parts (" + problem + "); write " + RobotsItem);
                    }
                }

                return RobotCatalog.Default;
            });
        }

        private static RobotSpec ReadRobot(ServerDataJson.Fields fields, Armory armory)
        {
            var id = SpecJsonReader.RequireText(fields, IdItem);
            fields.Require(EquippedListItem);
            var equipped = HoldingsJson.ReadEquipped(fields, EquippedListItem, armory);
            return new RobotSpec(id, fields.ReadString(NameKeyItem, null), equipped, fields.ReadString(BehaviorIdItem, null));
        }
    }
}
