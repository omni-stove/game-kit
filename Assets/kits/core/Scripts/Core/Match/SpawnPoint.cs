using System;
using System.Numerics;
using GameKit.World;

namespace GameKit.Core
{
    public sealed class SpawnPoint
    {
        public Vector3 Position { get; }

        public Team? Team { get; }

        public SpawnPoint(Vector3 position, Team? team = null)
        {
            if (!WorldGeometry.IsFinite(position))
            {
                throw new ArgumentOutOfRangeException(nameof(position), position, "position must be finite");
            }

            Position = position;
            Team = team;
        }

        public bool IsUsableBy(Team team)
        {
            return Team == null || Team == team;
        }
    }
}
