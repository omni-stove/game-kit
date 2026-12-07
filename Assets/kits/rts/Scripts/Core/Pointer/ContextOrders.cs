using System;
using System.Collections.Generic;
using System.Numerics;
using GameKit.Navigation;

namespace Rts.Core
{
    // 右クリックで指した物に合わせて、選んだユニットそれぞれに命令を決める。
    // 見えている敵なら武器を持つユニットは攻撃、資源の置き場なら作業員は採集、建てかけの自分の建物なら作業員は建設の続き、ほかは指した場所への移動にする。
    // 同じ命令を受けるユニットを 1 つの Command にまとめるのは、移動の命令を組で受けて、組の隊形で並ばせるため。
    public static class ContextOrders
    {
        public static IReadOnlyList<Command> For(
            StandardMatch match, string factionId, IReadOnlyList<int> unitIds, int entityId, Vector2 point, bool queued = false)
        {
            _ = match ?? throw new ArgumentNullException(nameof(match));
            _ = unitIds ?? throw new ArgumentNullException(nameof(unitIds));
            var game = match.Game;
            game.FindFaction(factionId);

            var units = new List<Unit>();
            foreach (var id in unitIds)
            {
                if (game.TryFindUnit(id, out var unit) && unit.Alive && unit.FactionId == factionId)
                {
                    units.Add(unit);
                }
            }

            if (units.Count == 0)
            {
                return Array.Empty<Command>();
            }

            Order special = null;
            Func<Unit, bool> takesSpecial = null;
            var movePoint = point;
            if (entityId != 0)
            {
                if (game.TryFindSite(entityId, out var site))
                {
                    if (!site.Depleted)
                    {
                        special = new Order(RtsEconomy.GatherKindId, OrderTarget.Entity(site.Id));
                        takesSpecial = match.IsWorker;
                    }

                    movePoint = site.Cell.Center;
                }
                else if (IsEnemyInSight(match, factionId, entityId))
                {
                    special = BattleOrders.Attack(entityId);
                    takesSpecial = match.IsArmed;
                }
                else if (game.TryFindBuilding(entityId, out var building)
                    && building.FactionId == factionId
                    && match.Economy.IsUnderConstruction(building.Id))
                {
                    special = new Order(RtsEconomy.BuildKindId, OrderTarget.Entity(building.Id));
                    takesSpecial = match.IsWorker;
                }
            }

            var specialIds = new List<int>();
            var moveIds = new List<int>();
            foreach (var unit in units)
            {
                if (special != null && takesSpecial(unit))
                {
                    specialIds.Add(unit.Id);
                }
                else
                {
                    moveIds.Add(unit.Id);
                }
            }

            var commands = new List<Command>(2);
            if (specialIds.Count > 0)
            {
                commands.Add(new Command(factionId, specialIds, special, queued));
            }

            if (moveIds.Count > 0)
            {
                commands.Add(new Command(factionId, moveIds, BattleOrders.Move(movePoint), queued));
            }

            return commands;
        }

        // 選んだユニットのうち作業員に、origin を左上として建物を建てさせる。作業員がいなければ空を返す。
        public static IReadOnlyList<Command> Build(
            StandardMatch match, string factionId, IReadOnlyList<int> unitIds, string buildingId, Cell origin, bool queued = false)
        {
            _ = match ?? throw new ArgumentNullException(nameof(match));
            _ = unitIds ?? throw new ArgumentNullException(nameof(unitIds));
            match.Game.Content.Buildings.Find(buildingId);
            var workers = new List<int>();
            foreach (var id in unitIds)
            {
                if (match.Game.TryFindUnit(id, out var unit) && unit.Alive && unit.FactionId == factionId && match.IsWorker(unit))
                {
                    workers.Add(id);
                }
            }

            if (workers.Count == 0)
            {
                return Array.Empty<Command>();
            }

            return new[] { new Command(factionId, workers, new Order(RtsEconomy.BuildKindId, OrderTarget.AtCell(origin), buildingId), queued) };
        }

        private static bool IsEnemyInSight(StandardMatch match, string factionId, int entityId)
        {
            var game = match.Game;
            string owner = null;
            if (game.TryFindUnit(entityId, out var unit) && unit.Alive)
            {
                owner = unit.FactionId;
            }
            else if (game.TryFindBuilding(entityId, out var building) && building.Alive)
            {
                owner = building.FactionId;
            }

            return owner != null && owner != factionId && match.CanSee(factionId, entityId);
        }
    }
}
