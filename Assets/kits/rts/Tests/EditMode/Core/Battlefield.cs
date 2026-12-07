using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using GameKit.Core;
using GameKit.Navigation;

namespace Rts.Core.Tests
{
    // 移動と戦闘のテストの試合を組む。マップは '.' が地面、'#' が岩、'~' が水で、青と赤の本部だけを置き、ユニットはテストが置く。
    internal static class Battlefield
    {
        public static Game NewGame(Battle battle, string[] rows, Cell blueBase, Cell redBase, int seed = 0)
        {
            var map = new MapSpec(
                "test",
                null,
                rows,
                null,
                Array.Empty<SiteSpec>(),
                new[]
                {
                    new StartSpec(FactionSpec.BlueId, new[] { new PlacementSpec(BuildingSpec.HeadquartersId, blueBase) }, null),
                    new StartSpec(FactionSpec.RedId, new[] { new PlacementSpec(BuildingSpec.HeadquartersId, redBase) }, null),
                },
                Array.Empty<LandmarkSpec>());
            var content = new Content(
                RulesSpec.Default, FactionSpec.Defaults, TerrainSpec.Defaults, ResourceSpec.Defaults, UnitSpec.Defaults, BuildingSpec.Defaults, new[] { map });
            return new Game(content, new MatchSetup(seed: seed, orders: battle.Register(new OrderKinds()), systems: new IMatchSystem[] { battle }));
        }

        // 武器を持つ者が無く、建物は立っているマスしか見ない戦い。移動だけを確かめるときに、撃ち合いで結果が変わらないようにする。
        public static CombatSpec Peaceful()
        {
            return new CombatSpec(
                units: CombatSpec.CreateUnits(new[]
                {
                    new CombatantSpec(UnitSpec.WorkerId, ArmorSpec.LightId, 5f),
                    new CombatantSpec(UnitSpec.SoldierId, ArmorSpec.HeavyId, 6f),
                }),
                buildings: Blind());
        }

        // 建物が立っているマスしか見ない。霧のテストで、本部の視界が敵を見せないようにする。
        public static IdTable<CombatantSpec> Blind()
        {
            return CombatSpec.CreateBuildings(new[]
            {
                new CombatantSpec(BuildingSpec.HeadquartersId, ArmorSpec.StructureId, 0f),
                new CombatantSpec(BuildingSpec.BarracksId, ArmorSpec.StructureId, 0f),
            });
        }

        public static Unit Spawn(Game game, string unitId, string factionId, float x, float y)
        {
            return game.SpawnUnit(unitId, factionId, new Vector2(x, y));
        }

        public static void Issue(Game game, IReadOnlyList<Unit> units, Order order, bool queued = false)
        {
            game.Issue(new Command(units[0].FactionId, units.Select(unit => unit.Id).ToArray(), order, queued));
        }

        // どのユニットも命令を持たなくなるか limit 刻みに届くまで進め、その間のイベントを返す。
        public static List<MatchEvent> RunUntilIdle(Game game, IReadOnlyList<Unit> units, int limit)
        {
            var events = new List<MatchEvent>();
            for (var tick = 0; tick < limit; tick++)
            {
                game.Step();
                events.AddRange(game.Events.Where(e => e.Tick == game.Tick));
                if (units.All(unit => !unit.Alive || unit.CurrentOrder == null))
                {
                    break;
                }
            }

            return events;
        }

        public static List<MatchEvent> Run(Game game, int ticks)
        {
            var events = new List<MatchEvent>();
            for (var tick = 0; tick < ticks; tick++)
            {
                game.Step();
                events.AddRange(game.Events.Where(e => e.Tick == game.Tick));
            }

            return events;
        }

        public static string[] Rows(int width, int height)
        {
            var rows = new string[height];
            for (var y = 0; y < height; y++)
            {
                rows[y] = new string('.', width);
            }

            return rows;
        }
    }
}
