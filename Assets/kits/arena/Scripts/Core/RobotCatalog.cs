using System;
using System.Collections.Generic;
using GameKit.Core;

namespace Arena.Core
{
    public sealed class RobotCatalog
    {
        public const string BastionId = "robot.bastion";
        public const string SwiftId = "robot.swift";

        private readonly IdTable<RobotSpec> _table;

        public static readonly RobotCatalog Default = new RobotCatalog(new[]
        {
            new RobotSpec(
                BastionId,
                "arena.robot.bastion",
                new Loadout(PartCatalog.SturdyFrameId, PartCatalog.SpringLegsId, PartCatalog.NeedleGunId, PartCatalog.LobBombId, PartCatalog.DrifterPodId),
                LockOnBrain.BrawlerId),
            new RobotSpec(
                SwiftId,
                "arena.robot.swift",
                new Loadout(PartCatalog.NimbleFrameId, PartCatalog.GlideLegsId, PartCatalog.NeedleGunId, PartCatalog.LobBombId, PartCatalog.DrifterPodId),
                LockOnBrain.SkirmisherId),
        });

        // 空の一覧を受けるのは、robots.json の空の配列を「機体無し」と読み、試合を始められないことを Content が断るため。
        public RobotCatalog(IEnumerable<RobotSpec> robots)
        {
            if (robots == null)
            {
                throw new ArgumentNullException(nameof(robots));
            }

            _table = new IdTable<RobotSpec>(new List<RobotSpec>(robots), robot => robot.Id, "robots", true);
        }

        public IReadOnlyList<RobotSpec> Robots => _table.Items;

        public bool Contains(string id)
        {
            return _table.Contains(id);
        }

        public RobotSpec Find(string id)
        {
            return _table.Find(id);
        }
    }
}
