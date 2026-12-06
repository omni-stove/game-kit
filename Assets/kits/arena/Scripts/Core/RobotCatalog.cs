using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace Arena.Core
{
    public sealed class RobotCatalog
    {
        public const string BastionId = "robot.bastion";
        public const string SwiftId = "robot.swift";

        private readonly Dictionary<string, RobotSpec> _byId = new Dictionary<string, RobotSpec>(StringComparer.Ordinal);

        public static readonly RobotCatalog Default = new RobotCatalog(new[]
        {
            new RobotSpec(
                BastionId,
                "arena.robot.bastion",
                new Loadout(PartCatalog.SturdyFrameId, PartCatalog.SpringLegsId, PartCatalog.NeedleGunId, PartCatalog.LobBombId, PartCatalog.DrifterPodId),
                Brain.BrawlerId),
            new RobotSpec(
                SwiftId,
                "arena.robot.swift",
                new Loadout(PartCatalog.NimbleFrameId, PartCatalog.GlideLegsId, PartCatalog.NeedleGunId, PartCatalog.LobBombId, PartCatalog.DrifterPodId),
                Brain.SkirmisherId),
        });

        public RobotCatalog(IEnumerable<RobotSpec> robots)
        {
            if (robots == null)
            {
                throw new ArgumentNullException(nameof(robots));
            }

            var list = new List<RobotSpec>();
            foreach (var robot in robots)
            {
                if (robot == null)
                {
                    throw new ArgumentException("robots must not contain null", nameof(robots));
                }

                if (!_byId.TryAdd(robot.Id, robot))
                {
                    throw new ArgumentException("robot id '" + robot.Id + "' is used by more than one robot", nameof(robots));
                }

                list.Add(robot);
            }

            Robots = new ReadOnlyCollection<RobotSpec>(list);
        }

        public IReadOnlyList<RobotSpec> Robots { get; }

        public bool Contains(string id)
        {
            return id != null && _byId.ContainsKey(id);
        }

        public RobotSpec Find(string id)
        {
            if (id == null)
            {
                throw new ArgumentNullException(nameof(id));
            }

            if (!_byId.TryGetValue(id, out var robot))
            {
                throw new ArgumentOutOfRangeException(nameof(id), id, "no robot with this id");
            }

            return robot;
        }
    }
}
