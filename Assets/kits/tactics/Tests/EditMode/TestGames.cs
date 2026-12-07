using System.Collections.Generic;
using GameKit.Navigation;
using GameKit.Runtime;
using Tactics.Core;
using Tactics.Runtime;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Tactics.Tests
{
    // 見た目と音のテストで使う小さな盤。キットの既定値から組まないのは、既定の JSON を調整してもテストの期待値が動かないようにするため。
    internal static class TestGames
    {
        public const string PlainId = "plain";
        public const string ForestId = "forest";
        public const string FighterId = "fighter";
        public const string PlainVisual = "terrain.plain";
        public const string ForestVisual = "terrain.forest";
        public const string FighterVisual = "unit.fighter";
        public const string MarkerName = "SwappedIn";

        private static readonly string[] Rows =
        {
            ".f.",
            "...",
        };

        private static readonly IReadOnlyDictionary<char, string> Legend = new Dictionary<char, string>
        {
            { '.', PlainId },
            { 'f', ForestId },
        };

        public static Game Game(RulesSpec rules = null)
        {
            var terrain = new TerrainCatalog(new[]
            {
                new TerrainSpec(PlainId, moveCost: 1, passable: true, defense: 0, visualId: PlainVisual),
                new TerrainSpec(ForestId, moveCost: 2, passable: true, defense: 1, visualId: ForestVisual),
            });
            var kinds = new UnitCatalog(new[]
            {
                new UnitSpec(FighterId, visualId: FighterVisual, maxHealth: 20, move: 3, attack: 8, defense: 3, minRange: 1, maxRange: 1),
            });
            var map = new MapSpec(Rows, Legend, new[]
            {
                new Placement(FighterId, Faction.Player, new Cell(0, 0)),
                new Placement(FighterId, Faction.Enemy, new Cell(2, 1)),
            });
            var content = new Content(rules ?? RulesSpec.Default, terrain, kinds, AiCatalog.Default, map);
            return new Game(content, new StayPlanner());
        }

        // 差し替えたプレハブが使われたことを、仮の形には無い子で見分ける。
        public static GameObject Prefab(string name)
        {
            var prefab = new GameObject(name);
            new GameObject(MarkerName).transform.SetParent(prefab.transform, false);
            return prefab;
        }

        public static bool IsSwappedIn(Transform piece)
        {
            var body = piece.Find(BoardStage.BodyName);
            return body != null && body.Find(MarkerName) != null && body.GetComponent<StandInTint>() == null;
        }

        public static void Destroy(IEnumerable<Object> objects)
        {
            foreach (var item in objects)
            {
                if (item != null)
                {
                    Object.DestroyImmediate(item);
                }
            }
        }

        private sealed class StayPlanner : IPlanner
        {
            public Plan Plan(Game game, Unit unit) => new Plan(unit.Cell);
        }
    }
}
