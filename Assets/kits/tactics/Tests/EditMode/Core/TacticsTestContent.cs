using System;
using System.Collections.Generic;

namespace Tactics.Core.Tests
{
    // テストの盤と種類。キットの既定値から組まないのは、既定の JSON を調整してもテストの期待値が動かないようにするため。
    public static class TacticsTestContent
    {
        public const string PlainId = "plain";
        public const string ForestId = "forest";
        public const string WallId = "wall";

        public const string FighterId = "fighter";
        public const string ArcherId = "archer";
        public const string TankId = "tank";
        public const string WeakId = "weak";

        public static readonly TacticsTerrainCatalog Terrain = new TacticsTerrainCatalog(new[]
        {
            new TacticsTerrainSpec(PlainId, moveCost: 1, passable: true, defense: 0),
            new TacticsTerrainSpec(ForestId, moveCost: 2, passable: true, defense: 1),
            new TacticsTerrainSpec(WallId, moveCost: 1, passable: false, defense: 0),
        });

        public static readonly TacticsUnitCatalog Units = new TacticsUnitCatalog(new[]
        {
            new TacticsUnitSpec(FighterId, maxHealth: 20, move: 3, attack: 8, defense: 3, minRange: 1, maxRange: 1),
            new TacticsUnitSpec(ArcherId, maxHealth: 16, move: 3, attack: 7, defense: 1, minRange: 2, maxRange: 2),
            new TacticsUnitSpec(TankId, maxHealth: 30, move: 2, attack: 5, defense: 6, minRange: 1, maxRange: 1),
            new TacticsUnitSpec(WeakId, maxHealth: 4, move: 3, attack: 2, defense: 0, minRange: 1, maxRange: 1),
        });

        public static readonly IReadOnlyDictionary<char, string> Legend = new Dictionary<char, string>
        {
            { '.', PlainId },
            { 'f', ForestId },
            { '#', WallId },
        };

        public static TacticsContent Build(string[] rows, TacticsRulesSpec rules, params TacticsPlacement[] units)
        {
            return new TacticsContent(
                rules ?? TacticsRulesSpec.Default,
                Terrain,
                Units,
                TacticsAiCatalog.Default,
                new TacticsMapSpec(rows, Legend, units));
        }

        public static TacticsGame Start(TacticsContent content, ITacticsPlanner planner = null)
        {
            var game = new TacticsGame(content, planner ?? new TacticsTestPlanner());
            game.Start();
            return game;
        }

        public static TacticsPlacement Player(string unitId, int x, int y)
        {
            return new TacticsPlacement(unitId, TacticsTeam.Player, new TacticsCell(x, y));
        }

        public static TacticsPlacement Enemy(string unitId, int x, int y)
        {
            return new TacticsPlacement(unitId, TacticsTeam.Enemy, new TacticsCell(x, y));
        }
    }

    // 何もしなければその場で待機する。手を決める関数を渡したテストだけ、移動と攻撃をさせる。
    public sealed class TacticsTestPlanner : ITacticsPlanner
    {
        private readonly Func<TacticsGame, TacticsUnit, TacticsPlan> _plan;

        public TacticsTestPlanner(Func<TacticsGame, TacticsUnit, TacticsPlan> plan = null)
        {
            _plan = plan;
        }

        public List<int> Asked { get; } = new List<int>();

        public TacticsPlan Plan(TacticsGame game, TacticsUnit unit)
        {
            Asked.Add(unit.Index);
            return _plan == null ? new TacticsPlan(unit.Cell) : _plan(game, unit);
        }

        // 今のマスから届く最初の相手を攻める。
        public static TacticsTestPlanner AttackFromHere()
        {
            return new TacticsTestPlanner((game, unit) =>
            {
                var targets = game.TargetsFrom(unit, unit.Cell);
                return new TacticsPlan(unit.Cell, targets.Count > 0 ? targets[0] : null);
            });
        }
    }
}
