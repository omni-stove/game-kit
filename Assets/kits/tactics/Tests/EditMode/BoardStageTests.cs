using System;
using System.Collections.Generic;
using GameKit.Navigation;
using GameKit.Runtime;
using NUnit.Framework;
using Tactics.Core;
using Tactics.Runtime;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Tactics.Tests
{
    // 盤と種類はここで組む。キットの既定値から組まないのは、既定の JSON を調整してもテストの期待値が動かないようにするため。
    public sealed class BoardStageTests
    {
        private const string PlainId = "plain";
        private const string ForestId = "forest";
        private const string WallId = "wall";
        private const string FighterId = "fighter";
        private const string ForestVisual = "terrain.forest";
        private const string FighterVisual = "unit.fighter";
        private const float Tolerance = 1e-4f;

        // 1 行目は (0,0) から (3,0) まで平地だけで歩けるので、3 マス先への経路は 1 つに決まる。
        private static readonly string[] Rows =
        {
            "....",
            ".f#.",
            "....",
        };

        private static readonly IReadOnlyDictionary<char, string> Legend = new Dictionary<char, string>
        {
            { '.', PlainId },
            { 'f', ForestId },
            { '#', WallId },
        };

        private static readonly TerrainCatalog Terrain = new TerrainCatalog(new[]
        {
            new TerrainSpec(PlainId, moveCost: 1, passable: true, defense: 0, visualId: "terrain.plain"),
            new TerrainSpec(ForestId, moveCost: 2, passable: true, defense: 1, visualId: ForestVisual),
            new TerrainSpec(WallId, moveCost: 1, passable: false, defense: 0, visualId: "terrain.wall"),
        });

        private BoardStage _stage;
        private GameObject _prefab;

        [TearDown]
        public void TearDown()
        {
            if (_stage != null)
            {
                Object.DestroyImmediate(_stage.gameObject);
            }

            if (_prefab != null)
            {
                Object.DestroyImmediate(_prefab);
            }
        }

        [Test]
        public void WithNothingToSwapInEveryCellGetsABoxColoredByItsTerrainAndEveryUnitACapsuleColoredByItsTeam()
        {
            var rules = new RulesSpec(cellSize: 1.5f, cellThickness: 0.25f);
            var game = Game(rules);

            _stage = BoardStage.Create(game, new Look());

            Assert.That(_stage.Tiles.Count, Is.EqualTo(4 * 3));
            Assert.That(_stage.Units.Count, Is.EqualTo(game.Units.Count));
            for (var y = 0; y < 3; y++)
            {
                for (var x = 0; x < 4; x++)
                {
                    var cell = new Cell(x, y);
                    var tile = _stage.Tiles[(y * 4) + x];
                    Assert.That(tile.localScale, Is.EqualTo(new Vector3(1.5f, 0.25f, 1.5f)), cell.ToString());
                    AssertNear(tile.localPosition, _stage.CellPosition(cell) + new Vector3(0f, -0.125f, 0f), cell.ToString());
                    var body = tile.Find(BoardStage.BodyName);
                    Assert.That(body.localScale, Is.EqualTo(Vector3.one), "the tile is a unit box stretched by its root");
                    Assert.That(body.GetComponent<MeshFilter>().sharedMesh, Is.SameAs(Resources.GetBuiltinResource<Mesh>(StandInShapes.CubeMesh)));
                    var expected = BoardStage.TerrainColors[IndexOf(game.Board.TerrainAt(cell).Id)];
                    Assert.That(body.GetComponent<StandInTint>().Color, Is.EqualTo(expected), cell.ToString());
                }
            }

            var plain = _stage.Tiles[0].Find(BoardStage.BodyName).GetComponent<StandInTint>().Color;
            var forest = _stage.Tiles[5].Find(BoardStage.BodyName).GetComponent<StandInTint>().Color;
            var wall = _stage.Tiles[6].Find(BoardStage.BodyName).GetComponent<StandInTint>().Color;
            Assert.That(new[] { plain, forest, wall }, Is.Unique, "every terrain has its own color");

            var player = _stage.Units[0].Find(BoardStage.BodyName);
            var enemy = _stage.Units[2].Find(BoardStage.BodyName);
            Assert.That(player.GetComponent<MeshFilter>().sharedMesh, Is.SameAs(Resources.GetBuiltinResource<Mesh>(StandInShapes.CapsuleMesh)));
            Assert.That(player.GetComponent<StandInTint>().Color, Is.EqualTo(BoardStage.PlayerColor));
            Assert.That(enemy.GetComponent<StandInTint>().Color, Is.EqualTo(BoardStage.EnemyColor));
            Assert.That(BoardStage.PlayerColor, Is.Not.EqualTo(BoardStage.EnemyColor));
            Assert.That(player.localPosition, Is.EqualTo(new Vector3(0f, RulesSpec.DefaultUnitHeight / 2f, 0f)), "the capsule stands on its feet");
            Assert.That(player.localScale, Is.EqualTo(new Vector3(
                RulesSpec.DefaultUnitRadius / StandInShapes.BuiltinCapsuleRadius,
                RulesSpec.DefaultUnitHeight / StandInShapes.BuiltinCapsuleHeight,
                RulesSpec.DefaultUnitRadius / StandInShapes.BuiltinCapsuleRadius)));
            AssertNear(_stage.Units[2].localPosition, _stage.CellPosition(new Cell(3, 2)), "the enemy stands on its cell");
            Assert.That(_stage.Units[0].Find(BoardStage.BarName), Is.Not.Null);
            Assert.That(_stage.Cursor.gameObject.activeSelf, Is.False, "the cursor waits until it is shown");
            Assert.That(_stage.GetComponentsInChildren<Collider>(true), Is.Empty, "the board and units have no collisions");
        }

        [Test]
        public void TheShippedDefaultsGiveEveryTerrainItsOwnColor()
        {
            var game = new Game(Content.Default, new StayPlanner());

            _stage = BoardStage.Create(game, null);

            Assert.That(_stage.Tiles.Count, Is.EqualTo(game.Board.Width * game.Board.Height));
            Assert.That(_stage.Units.Count, Is.EqualTo(MapSpec.DefaultUnits.Count));
            var colors = new List<Color>();
            foreach (var terrain in TerrainCatalog.Default.Terrain)
            {
                colors.Add(BoardStage.TerrainColor(game, terrain));
            }

            Assert.That(colors, Is.Unique);
        }

        [Test]
        public void SwappedInPrefabsArePickedByVisualIdAndTheRestFallBack()
        {
            _prefab = new GameObject("CustomForest");
            var look = new Look(
                tiles: new[] { new LookEntry<GameObject>(ForestVisual, _prefab) },
                units: new[] { new LookEntry<GameObject>(FighterVisual, _prefab) });

            _stage = BoardStage.Create(Game(), look);

            Assert.That(_stage.Tiles[5].Find(BoardStage.BodyName).GetComponent<StandInTint>(), Is.Null, "the forest is swapped in");
            Assert.That(_stage.Tiles[0].Find(BoardStage.BodyName).GetComponent<StandInTint>(), Is.Not.Null, "the plain has no prefab");
            Assert.That(_stage.Units[0].Find(BoardStage.BodyName).GetComponent<StandInTint>(), Is.Null);
            Assert.That(look.TilePrefab(ForestVisual), Is.SameAs(_prefab));
            Assert.That(look.TilePrefab("terrain.plain"), Is.Null, "no default tile prefab is set either");
            Assert.That(look.UnitPrefab("unit.other"), Is.Null);
        }

        [Test]
        public void ADefaultPrefabIsUsedWhenNoEntryMatches()
        {
            _prefab = new GameObject("AnyTile");
            var look = new Look(tile: _prefab, unit: _prefab);

            Assert.That(look.TilePrefab("terrain.anything"), Is.SameAs(_prefab));
            Assert.That(look.TilePrefab(string.Empty), Is.SameAs(_prefab));
            Assert.That(look.UnitPrefab(FighterVisual), Is.SameAs(_prefab));
        }

        [Test]
        public void AStageBuiltForTheSameBoardAndUnitsFitsANewGame()
        {
            _stage = BoardStage.Create(Game(), null);

            Assert.That(_stage.Fits(Game()), Is.True);
            Assert.That(_stage.Fits(Game(new RulesSpec(cellSize: 2f, unitMoveSpeed: 1f))), Is.True, "the cell size and speed are set again by Place");
            Assert.Throws<ArgumentNullException>(() => BoardStage.Create(null, null));
            Assert.Throws<ArgumentNullException>(() => _stage.Fits(null));
        }

        [Test]
        public void AStageBuiltForAnotherBoardDoesNotFit()
        {
            _stage = BoardStage.Create(Game(), null);
            var wider = Game(null, new[] { ".....", ".f#..", "....." });
            var otherTerrain = Game(null, new[] { "....", "..#.", "...." });

            Assert.That(_stage.Fits(wider), Is.False);
            Assert.That(_stage.Fits(otherTerrain), Is.False, "the forest cell became plain");
            Assert.Throws<InvalidOperationException>(() => _stage.Place(wider));
        }

        [Test]
        public void AStageBuiltForOtherUnitsDoesNotFit()
        {
            _stage = BoardStage.Create(Game(), null);
            var fewer = Game(null, Rows, new[] { Player(0, 0), Enemy(3, 2) });
            var otherVisual = Game(null, Rows, null, "unit.other");
            var thicker = Game(new RulesSpec(unitRadius: 0.4f));

            Assert.That(_stage.Fits(fewer), Is.False);
            Assert.That(_stage.Fits(otherVisual), Is.False);
            Assert.That(_stage.Fits(thicker), Is.False);
            Assert.Throws<InvalidOperationException>(() => _stage.Place(thicker));
        }

        [Test]
        public void AStageBuiltWithAnotherLookDoesNotFit()
        {
            _prefab = new GameObject("CustomForest");
            _stage = BoardStage.Create(Game(), new Look());
            var game = Game();

            Assert.That(_stage.Fits(game, new Look()), Is.True);
            Assert.That(_stage.Fits(game, null), Is.True, "no look is the empty look");
            Assert.That(
                _stage.Fits(game, new Look(tiles: new[] { new LookEntry<GameObject>("terrain.unused", _prefab) })), Is.True,
                "an entry for a visual the board does not use changes nothing");
            Assert.That(_stage.Fits(game, new Look(tiles: new[] { new LookEntry<GameObject>(ForestVisual, _prefab) })), Is.False, "a forest tile was set");
            Assert.That(_stage.Fits(game, new Look(tile: _prefab)), Is.False, "a default tile was set");
            Assert.That(_stage.Fits(game, new Look(units: new[] { new LookEntry<GameObject>(FighterVisual, _prefab) })), Is.False, "a unit was set");
            Assert.That(_stage.Fits(game, new Look(moveHighlight: _prefab)), Is.False);
            Assert.That(_stage.Fits(game, new Look(attackHighlight: _prefab)), Is.False);
            Assert.That(_stage.Fits(game, new Look(cursor: _prefab)), Is.False);
            Assert.That(_stage.Fits(game, new Look(healthBar: _prefab)), Is.False);
            Assert.That(_stage.Fits(Game(null, new[] { ".....", ".f#..", "....." }), new Look()), Is.False, "the board still has to fit");

            Object.DestroyImmediate(_stage.gameObject);
            _stage = BoardStage.Create(Game(), new Look(tile: _prefab));
            Assert.That(_stage.Fits(game, new Look(tile: _prefab)), Is.True);
            Assert.That(_stage.Fits(game, new Look()), Is.False, "the swapped-in tile was taken out");
        }

        [Test]
        public void ShowRangePutsOnePlateOnEveryCellAndHidesTheRest()
        {
            var game = Started();
            _stage = BoardStage.Create(game, null);
            var stops = game.Reachable(game.Units[0]).Stops;

            _stage.ShowRange(Highlight.Move, stops);
            _stage.ShowRange(Highlight.Attack, new[] { new Cell(3, 2) });

            Assert.That(Shown(_stage.MoveHighlights), Is.EqualTo(stops.Count));
            for (var i = 0; i < stops.Count; i++)
            {
                AssertNear(_stage.MoveHighlights[i].localPosition, _stage.CellPosition(stops[i]) + new Vector3(0f, game.Rules.MoveHighlightLift, 0f), stops[i].ToString());
            }

            Assert.That(Shown(_stage.AttackHighlights), Is.EqualTo(1));
            AssertNear(_stage.AttackHighlights[0].localPosition, _stage.CellPosition(new Cell(3, 2)) + new Vector3(0f, game.Rules.AttackHighlightLift, 0f), "attack");
            Assert.That(
                _stage.AttackHighlights[0].Find(BoardStage.BodyName).GetComponent<StandInTint>().Color, Is.EqualTo(BoardStage.AttackColor));
            Assert.That(
                _stage.MoveHighlights[0].Find(BoardStage.BodyName).GetComponent<StandInTint>().Color, Is.EqualTo(BoardStage.MoveColor));

            _stage.ShowRange(Highlight.Move, new[] { new Cell(1, 0) });
            Assert.That(Shown(_stage.MoveHighlights), Is.EqualTo(1), "the old range is hidden");
            Assert.That(_stage.MoveHighlights.Count, Is.EqualTo(stops.Count), "the plates are kept for the next range");

            _stage.HideRange(Highlight.Move);
            Assert.That(Shown(_stage.MoveHighlights), Is.EqualTo(0));
            Assert.That(Shown(_stage.AttackHighlights), Is.EqualTo(1), "hiding the move range leaves the attack range");

            Assert.Throws<ArgumentOutOfRangeException>(
                () => _stage.ShowRange(Highlight.Attack, new[] { new Cell(0, 0), new Cell(4, 0) }));
            AssertNear(_stage.AttackHighlights[0].localPosition, _stage.CellPosition(new Cell(3, 2)) + new Vector3(0f, game.Rules.AttackHighlightLift, 0f), "nothing changed");
            Assert.Throws<ArgumentNullException>(() => _stage.ShowRange(Highlight.Move, null));

            _stage.Place(game);
            Assert.That(Shown(_stage.AttackHighlights), Is.EqualTo(0), "Place clears the highlights");
            Assert.That(_stage.GetComponentsInChildren<Collider>(true), Is.Empty);
        }

        [Test]
        public void ShowCursorPutsTheFrameOnTheCell()
        {
            _stage = BoardStage.Create(Game(), null);

            _stage.ShowCursor(new Cell(2, 1));

            Assert.That(_stage.Cursor.gameObject.activeSelf, Is.True);
            AssertNear(_stage.Cursor.localPosition, _stage.CellPosition(new Cell(2, 1)) + new Vector3(0f, RulesSpec.DefaultCursorLift, 0f), "cursor");
            Assert.Throws<ArgumentOutOfRangeException>(() => _stage.ShowCursor(new Cell(-1, 0)));

            _stage.HideCursor();
            Assert.That(_stage.Cursor.gameObject.activeSelf, Is.False);
        }

        [Test]
        public void CellPositionsCenterTheBoardWithTheFirstRowAtTheBack()
        {
            _stage = BoardStage.Create(Game(new RulesSpec(cellSize: 2f)), null);

            AssertNear(_stage.CellPosition(new Cell(0, 0)), new Vector3(-3f, 0f, 2f), "top left");
            AssertNear(_stage.CellPosition(new Cell(3, 2)), new Vector3(3f, 0f, -2f), "bottom right");
            Assert.Throws<ArgumentOutOfRangeException>(() => _stage.CellPosition(new Cell(0, 3)));
        }

        [TestCase(4f)]
        [TestCase(2f)]
        public void AMovedUnitWalksAlongItsPathAndArrivesAtTheRulesSpeed(float speed)
        {
            var game = Started(new RulesSpec(unitMoveSpeed: speed, autoEndTurn: false));
            _stage = BoardStage.Create(game, null);
            game.UnitMoved += _stage.Walk;
            var unit = game.Units[0];
            var start = _stage.CellPosition(new Cell(0, 0));

            Assert.That(game.Move(unit, new Cell(3, 0), out var path), Is.True);
            Assert.That(path.Count, Is.EqualTo(4));
            Assert.That(_stage.IsAnimating, Is.True);
            AssertNear(_stage.Units[0].localPosition, start, "the walk starts where the unit stood");

            _stage.Sync(game);
            AssertNear(_stage.Units[0].localPosition, start, "Sync leaves the walking unit to the walk");

            var total = 3f / speed;
            Assert.That(_stage.Animate(total * 0.5f), Is.True);
            var halfway = Vector3.Lerp(_stage.CellPosition(new Cell(1, 0)), _stage.CellPosition(new Cell(2, 0)), 0.5f);
            AssertNear(_stage.Units[0].localPosition, halfway, "halfway along the path");

            Assert.That(_stage.Animate(total * 0.5f), Is.False, "the walk ends after 3 cells at " + speed + " cells per second");
            Assert.That(_stage.IsAnimating, Is.False);
            AssertNear(_stage.Units[0].localPosition, _stage.CellPosition(new Cell(3, 0)), "the unit arrives at the end of the path");
            Assert.That(_stage.Animate(1f), Is.False, "nothing is left to walk");
        }

        [Test]
        public void StopAnimatingPutsTheUnitAtTheEndOfItsPath()
        {
            var game = Started();
            _stage = BoardStage.Create(game, null);
            var path = new[] { new Cell(0, 0), new Cell(1, 0) };

            _stage.Walk(game.Units[0], path);
            _stage.StopAnimating();

            Assert.That(_stage.IsAnimating, Is.False);
            AssertNear(_stage.Units[0].localPosition, _stage.CellPosition(new Cell(1, 0)), "end of the path");
            Assert.Throws<ArgumentOutOfRangeException>(() => _stage.Animate(-1f));
            Assert.Throws<ArgumentException>(() => _stage.Walk(game.Units[0], Array.Empty<Cell>()));
            Assert.Throws<ArgumentOutOfRangeException>(() => _stage.Walk(game.Units[0], new[] { new Cell(0, 0), new Cell(0, -1) }));
            Assert.That(_stage.IsAnimating, Is.False, "a refused path does not start a walk");
        }

        [Test]
        public void TheBarBuiltWithAUnitStaysLevelWhileItWalksEvenIfItIsRenamed()
        {
            var game = Started(new RulesSpec(unitMoveSpeed: 2f, autoEndTurn: false));
            _stage = BoardStage.Create(game, null);
            var bar = _stage.BarOf(0);
            Assert.That(bar, Is.SameAs(_stage.Units[0].Find(BoardStage.BarName)), "the stage keeps the bar it built");
            bar.name = "RenamedBar";

            _stage.Walk(game.Units[0], new[] { new Cell(0, 0), new Cell(1, 0), new Cell(2, 0) });
            Assert.That(_stage.Animate(0.5f), Is.True);

            Assert.That(Quaternion.Angle(_stage.Units[0].rotation, Quaternion.identity), Is.GreaterThan(1f), "the unit turns to its path");
            Assert.That(Quaternion.Angle(bar.rotation, Quaternion.identity), Is.LessThan(Tolerance), "the bar is found by the reference, not by its name");
            Assert.That(_stage.BarOf(-1), Is.Null);
            Assert.That(_stage.BarOf(_stage.Units.Count), Is.Null);
        }

        [Test]
        public void SyncShowsHealthActedUnitsAndHidesTheDefeated()
        {
            var game = Started(new RulesSpec(autoEndTurn: false));
            _stage = BoardStage.Create(game, null);
            var player = game.Units[0];
            var enemy = game.Units[2];

            player.Health.TakeDamage(5);
            Assert.That(game.Wait(player), Is.True);
            enemy.Health.TakeDamage(enemy.Health.Max);
            _stage.Sync(game);

            Assert.That(_stage.Units[0].Find(BoardStage.BarName).localScale.x, Is.EqualTo(15f / 20f).Within(Tolerance));
            Assert.That(_stage.Units[0].Find(BoardStage.BodyName).GetComponent<StandInTint>().Color, Is.EqualTo(BoardStage.PlayerActedColor));
            Assert.That(_stage.Units[1].Find(BoardStage.BodyName).GetComponent<StandInTint>().Color, Is.EqualTo(BoardStage.PlayerColor));
            Assert.That(_stage.Units[2].gameObject.activeSelf, Is.False, "the defeated enemy is hidden");

            _stage.Place(game);
            Assert.That(_stage.Units[2].gameObject.activeSelf, Is.False, "Place shows only who is alive");
        }

        [Test]
        public void EnemiesLookActedOnlyDuringTheirOwnPhase()
        {
            var game = Started(new RulesSpec(autoEndTurn: false));
            _stage = BoardStage.Create(game, null);

            Assert.That(game.EndPlayerPhase(), Is.True);
            Assert.That(game.StepEnemy(), Is.True);
            Assert.That(game.Phase, Is.EqualTo(Phase.Player), "the only enemy waited and the next turn began");
            _stage.Sync(game);

            Assert.That(game.Units[2].HasActed, Is.True);
            Assert.That(_stage.Units[2].Find(BoardStage.BodyName).GetComponent<StandInTint>().Color, Is.EqualTo(BoardStage.EnemyColor));
        }

        private static Game Game(RulesSpec rules = null, string[] rows = null, Placement[] units = null, string fighterVisual = FighterVisual)
        {
            var kinds = new UnitCatalog(new[]
            {
                new UnitSpec(FighterId, visualId: fighterVisual, maxHealth: 20, move: 3, attack: 8, defense: 3, minRange: 1, maxRange: 1),
            });
            var map = new MapSpec(rows ?? Rows, Legend, units ?? new[] { Player(0, 0), Player(0, 2), Enemy(3, 2) });
            var content = new Content(rules ?? RulesSpec.Default, Terrain, kinds, AiCatalog.Default, map);
            return new Game(content, new StayPlanner());
        }

        private static Game Started(RulesSpec rules = null)
        {
            var game = Game(rules);
            game.Start();
            return game;
        }

        private static Placement Player(int x, int y) => new Placement(FighterId, Faction.Player, new Cell(x, y));

        private static Placement Enemy(int x, int y) => new Placement(FighterId, Faction.Enemy, new Cell(x, y));

        private static int IndexOf(string terrainId)
        {
            for (var i = 0; i < Terrain.Terrain.Count; i++)
            {
                if (Terrain.Terrain[i].Id == terrainId)
                {
                    return i;
                }
            }

            throw new ArgumentOutOfRangeException(nameof(terrainId), terrainId, "not in the test terrain");
        }

        private static int Shown(IReadOnlyList<Transform> pieces)
        {
            var count = 0;
            foreach (var piece in pieces)
            {
                if (piece.gameObject.activeSelf)
                {
                    count++;
                }
            }

            return count;
        }

        private static void AssertNear(Vector3 actual, Vector3 expected, string message)
        {
            Assert.That(Vector3.Distance(actual, expected), Is.LessThan(Tolerance), message + ": " + actual + " is not " + expected);
        }

        // その場で待機する。敵フェーズを 1 歩で終えられるようにするため。
        private sealed class StayPlanner : IPlanner
        {
            public Plan Plan(Game game, Unit unit) => new Plan(unit.Cell);
        }
    }
}
