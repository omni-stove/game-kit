using System;
using System.Collections.Generic;
using GameKit.Navigation;

namespace Tactics.Core.Tests
{
    // テストの盤と種類。キットの既定値から組まないのは、既定の JSON を調整してもテストの期待値が動かないようにするため。
    public static class TestContent
    {
        public const string PlainId = "plain";
        public const string ForestId = "forest";
        public const string WallId = "wall";

        public const string FighterId = "fighter";
        public const string ArcherId = "archer";
        public const string TankId = "tank";
        public const string WeakId = "weak";

        public static readonly TerrainCatalog Terrain = new TerrainCatalog(new[]
        {
            new TerrainSpec(PlainId, moveCost: 1, passable: true, defense: 0),
            new TerrainSpec(ForestId, moveCost: 2, passable: true, defense: 1),
            new TerrainSpec(WallId, moveCost: 1, passable: false, defense: 0),
        });

        public static readonly UnitCatalog Units = new UnitCatalog(new[]
        {
            new UnitSpec(FighterId, maxHealth: 20, move: 3, attack: 8, defense: 3, minRange: 1, maxRange: 1),
            new UnitSpec(ArcherId, maxHealth: 16, move: 3, attack: 7, defense: 1, minRange: 2, maxRange: 2),
            new UnitSpec(TankId, maxHealth: 30, move: 2, attack: 5, defense: 6, minRange: 1, maxRange: 1),
            new UnitSpec(WeakId, maxHealth: 4, move: 3, attack: 2, defense: 0, minRange: 1, maxRange: 1),
        });

        public static readonly IReadOnlyDictionary<char, string> Legend = new Dictionary<char, string>
        {
            { '.', PlainId },
            { 'f', ForestId },
            { '#', WallId },
        };

        public static Content Build(string[] rows, RulesSpec rules, params Placement[] units)
        {
            return new Content(
                rules ?? RulesSpec.Default,
                Terrain,
                Units,
                AiCatalog.Default,
                new MapSpec(rows, Legend, units));
        }

        public static Game Start(Content content, IPlanner planner = null)
        {
            var game = new Game(content, planner ?? new TestPlanner());
            game.Start();
            return game;
        }

        public static Placement Player(string unitId, int x, int y)
        {
            return new Placement(unitId, Faction.Player, new Cell(x, y));
        }

        public static Placement Enemy(string unitId, int x, int y)
        {
            return new Placement(unitId, Faction.Enemy, new Cell(x, y));
        }
    }

    // 何もしなければその場で待機する。手を決める関数を渡したテストだけ、移動と攻撃をさせる。
    public sealed class TestPlanner : IPlanner
    {
        private readonly Func<Game, Unit, Plan> _plan;

        public TestPlanner(Func<Game, Unit, Plan> plan = null)
        {
            _plan = plan;
        }

        public List<int> Asked { get; } = new List<int>();

        public Plan Plan(Game game, Unit unit)
        {
            Asked.Add(unit.Index);
            return _plan == null ? new Plan(unit.Cell) : _plan(game, unit);
        }

        // 今のマスから届く最初の相手を攻める。
        public static TestPlanner AttackFromHere()
        {
            return new TestPlanner((game, unit) =>
            {
                var targets = game.TargetsFrom(unit, unit.Cell);
                return new Plan(unit.Cell, targets.Count > 0 ? targets[0] : null);
            });
        }
    }
}
