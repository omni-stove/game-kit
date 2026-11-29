using System.Collections.Generic;
using GameKit.Runtime;
using Tactics.Core;
using Tactics.Runtime;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Tactics.Tests
{
    // 見た目と音のテストで使う小さな盤。キットの既定値から組まないのは、既定の JSON を調整してもテストの期待値が動かないようにするため。
    internal static class TacticsTestGames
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

        public static TacticsGame Game(TacticsRulesSpec rules = null)
        {
            var terrain = new TacticsTerrainCatalog(new[]
            {
                new TacticsTerrainSpec(PlainId, moveCost: 1, passable: true, defense: 0, visualId: PlainVisual),
                new TacticsTerrainSpec(ForestId, moveCost: 2, passable: true, defense: 1, visualId: ForestVisual),
            });
            var kinds = new TacticsUnitCatalog(new[]
            {
                new TacticsUnitSpec(FighterId, visualId: FighterVisual, maxHealth: 20, move: 3, attack: 8, defense: 3, minRange: 1, maxRange: 1),
            });
            var map = new TacticsMapSpec(Rows, Legend, new[]
            {
                new TacticsPlacement(FighterId, TacticsTeam.Player, new TacticsCell(0, 0)),
                new TacticsPlacement(FighterId, TacticsTeam.Enemy, new TacticsCell(2, 1)),
            });
            var content = new TacticsContent(rules ?? TacticsRulesSpec.Default, terrain, kinds, TacticsAiCatalog.Default, map);
            return new TacticsGame(content, new StayPlanner());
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
            var body = piece.Find(TacticsStage.BodyName);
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

        private sealed class StayPlanner : ITacticsPlanner
        {
            public TacticsPlan Plan(TacticsGame game, TacticsUnit unit) => new TacticsPlan(unit.Cell);
        }
    }
}
