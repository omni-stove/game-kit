using System;
using System.Numerics;
using GameKit.Core;
using GameKit.Navigation;

namespace Rts.Core
{
    // マップの上の 1 点を指したとき、陣営から見えている物のどれを指したか。見えない物を指せると、霧の向こうの敵の場所が分かってしまうため、見えている物だけを返す。
    // ユニットを建物より先に見るのは、建物の脇に立つユニットを選びやすくするため。
    public static class Picking
    {
        // 指した物の Id。何も無ければ 0。
        public static int At(StandardMatch match, string factionId, Vector2 point, float pickRadius)
        {
            _ = match ?? throw new ArgumentNullException(nameof(match));
            if (!(pickRadius >= 0f) || float.IsInfinity(pickRadius))
            {
                throw new ArgumentOutOfRangeException(nameof(pickRadius), pickRadius, "pickRadius must be a non-negative finite number");
            }

            var game = match.Game;
            game.FindFaction(factionId);

            var best = 0;
            var bestGap = float.MaxValue;
            foreach (var unit in game.Units)
            {
                if (!unit.Alive || !Sees(match, factionId, unit.FactionId, unit.Id))
                {
                    continue;
                }

                var gap = Vector2.Distance(unit.Position, point) - unit.Spec.Radius;
                if (gap <= pickRadius && gap < bestGap)
                {
                    best = unit.Id;
                    bestGap = gap;
                }
            }

            if (best != 0)
            {
                return best;
            }

            var cell = Cell.Containing(point);
            var building = game.BuildingAt(cell);
            if (building != null && Sees(match, factionId, building.FactionId, building.Id))
            {
                return building.Id;
            }

            if (!game.Grid.Contains(cell) || match.Battle.VisibilityAt(factionId, cell) == CrowdVisibility.Unseen)
            {
                return 0;
            }

            foreach (var site in game.Sites)
            {
                if (!site.Depleted && site.Cell == cell)
                {
                    return site.Id;
                }
            }

            return 0;
        }

        private static bool Sees(StandardMatch match, string viewerId, string ownerId, int entityId)
        {
            return string.Equals(viewerId, ownerId, StringComparison.Ordinal) || match.CanSee(viewerId, entityId);
        }
    }
}
