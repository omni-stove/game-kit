using System.Collections.Generic;
using GameKit.Core;
using GameKit.Navigation;
using NUnit.Framework;
using Rts.Core;
using Rts.Runtime;
using UnityEngine;
using FactionSpec = Rts.Core.FactionSpec;
using MapPoint = System.Numerics.Vector2;
using Object = UnityEngine.Object;

namespace Rts.Tests
{
    // 描き先を 800x600 にしたカメラで、画面の点から試合の点を指す。ミニマップは左下の (12, 12) から 168x84 に出る。
    public sealed class BootstrapTests
    {
        private static readonly Vector2 _screen = new Vector2(800f, 600f);
        private static readonly Vector2 _minimapCenter = new Vector2(96f, 54f);

        private GameObject _host;
        private Camera _camera;
        private RenderTexture _target;
        private Bootstrap _bootstrap;

        [SetUp]
        public void SetUp()
        {
            _target = new RenderTexture((int)_screen.x, (int)_screen.y, 16);
            _camera = new GameObject("Camera").AddComponent<Camera>();
            _camera.targetTexture = _target;
            _host = new GameObject("Bootstrap");
            _bootstrap = _host.AddComponent<Bootstrap>();
            _bootstrap.Wire(_camera);
        }

        [TearDown]
        public void TearDown()
        {
            _bootstrap.End();
            Object.DestroyImmediate(_host);
            _camera.targetTexture = null;
            Object.DestroyImmediate(_camera.gameObject);
            Object.DestroyImmediate(_target);
        }

        [Test]
        public void BeginShowsTheBattlefieldAndAimsAtTheBase()
        {
            StandardMatch started = null;
            _bootstrap.GameStarted += match => started = match;

            Begin();

            Assert.That(started, Is.SameAs(_bootstrap.Match));
            Assert.That(_bootstrap.PlayerFactionId, Is.EqualTo(FactionSpec.BlueId));
            Assert.That(_bootstrap.Stage.Tiles, Has.Count.EqualTo(TestMatches.Width * TestMatches.Height));
            Assert.That(_bootstrap.Stage.TryFindBuilding(TestMatches.BlueBaseId, out _), Is.True);
            Assert.That(_bootstrap.Stage.TryFindUnit(TestMatches.BlueWorkerA, out _), Is.True);
            Assert.That(_bootstrap.Stage.TryFindSite(TestMatches.SiteId, out _), Is.True);
            Assert.That(_bootstrap.CameraRig.Focus, Is.EqualTo(new MapPoint(1.5f, 1.5f)));
            Assert.That(_bootstrap.Selection.IsEmpty, Is.True);
            Assert.That(_bootstrap.Minimap.Texture, Is.Not.Null);
        }

        [Test]
        public void TheMatchRunsAtTheFixedRateAndCatchesUpOnlySoFar()
        {
            Begin();
            var steps = 0;
            _bootstrap.Stepped += _ => steps++;

            _bootstrap.Tick(Idle(), 0.125f);
            Assert.That(_bootstrap.Game.Tick, Is.EqualTo(2));
            Assert.That(steps, Is.EqualTo(2));

            _bootstrap.Tick(Idle(), 10f);
            Assert.That(_bootstrap.Game.Tick, Is.EqualTo(2 + RulesSpec.DefaultMaxCatchUpTicks));
        }

        [Test]
        public void ShotsCanBeReadInSteppedAndAreClearedAfterIt()
        {
            Begin();
            _bootstrap.Game.Issue(new Command(FactionSpec.BlueId, new[] { TestMatches.BlueSoldier }, BattleOrders.Attack(TestMatches.RedSoldier)));
            var seenInStepped = 0;
            var leftAfterStep = 0;
            _bootstrap.Stepped += match => seenInStepped += match.Battle.Shots.Count;

            for (var i = 0; i < 100 && seenInStepped == 0; i++)
            {
                _bootstrap.Tick(Idle(), _bootstrap.Game.TickSeconds);
                leftAfterStep += _bootstrap.Match.Battle.Shots.Count;
            }

            Assert.That(seenInStepped, Is.GreaterThan(0));
            Assert.That(leftAfterStep, Is.EqualTo(0));
        }

        [Test]
        public void EventsFromOutsideATickAreReadAtTheNextStep()
        {
            Begin();
            var game = _bootstrap.Game;
            var soldier = UnitOf(TestMatches.RedSoldier);
            game.Damage(soldier.Id, soldier.Health);
            var destroyed = game.Events[game.Events.Count - 1];
            Assert.That(destroyed.Kind, Is.EqualTo(MatchEventKind.UnitDestroyed));
            Assert.That(destroyed.Tick, Is.EqualTo(0), "it happened before the first tick");
            UnityEngine.TestTools.LogAssert.Expect(LogType.Log, RtsMatchLog.Describe(destroyed));

            StepOnce();
        }

        [Test]
        public void OnlyDestructionsThePlayerCouldSeeAreHeard()
        {
            Begin();
            var heard = new List<int>();
            var unheard = new List<int>();
            _bootstrap.Stepped += match =>
            {
                foreach (var e in match.Game.Events)
                {
                    if (e.Kind == MatchEventKind.UnitDestroyed)
                    {
                        (_bootstrap.HearsDestruction(e) ? heard : unheard).Add(e.EntityId);
                    }
                }
            };
            var game = _bootstrap.Game;

            // 赤の兵は青の兵から見え、赤の作業員は霧の中にいる。
            game.Damage(TestMatches.RedSoldier, UnitOf(TestMatches.RedSoldier).Health);
            game.Damage(TestMatches.RedWorker, UnitOf(TestMatches.RedWorker).Health);
            game.Damage(TestMatches.BlueWorkerA, UnitOf(TestMatches.BlueWorkerA).Health);
            StepOnce();

            Assert.That(heard, Is.EqualTo(new[] { TestMatches.RedSoldier, TestMatches.BlueWorkerA }));
            Assert.That(unheard, Is.EqualTo(new[] { TestMatches.RedWorker }));
        }

        [Test]
        public void EndRemovesTheStageAndTheMinimap()
        {
            Begin();
            var stage = _bootstrap.Stage;

            _bootstrap.End();

            Assert.That(stage == null, Is.True);
            Assert.That(_bootstrap.Stage, Is.Null);
            Assert.That(_bootstrap.Minimap, Is.Null);
            Assert.That(_bootstrap.Match, Is.Null);
        }

        [Test]
        public void UnitsAreDrawnBetweenTheLastTwoTicks()
        {
            Begin();
            var worker = UnitOf(TestMatches.BlueWorkerA);
            _bootstrap.Game.Issue(new Command(FactionSpec.BlueId, new[] { worker.Id }, BattleOrders.Move(new MapPoint(10.5f, 2.5f))));
            var before = worker.Position;

            _bootstrap.Tick(Idle(), 0.075f);

            Assert.That(worker.Position, Is.Not.EqualTo(before));
            _bootstrap.Stage.TryFindUnit(worker.Id, out var piece);
            var expected = _bootstrap.Stage.Frame.ToWorld(MapPoint.Lerp(before, worker.Position, 0.5f));
            Assert.That(Vector3.Distance(piece.localPosition, expected), Is.LessThan(1e-3f));
        }

        [Test]
        public void AClickSelectsTheUnitUnderThePointerAndRingsIt()
        {
            Begin();

            Click(UnitOf(TestMatches.BlueWorkerA).Position);

            Assert.That(_bootstrap.Selection.Units, Is.EqualTo(new[] { TestMatches.BlueWorkerA }));
            Assert.That(_bootstrap.Stage.HasRing(TestMatches.BlueWorkerA), Is.True);
        }

        [Test]
        public void ClickingEmptyGroundClearsTheSelection()
        {
            Begin();
            Click(UnitOf(TestMatches.BlueWorkerA).Position);

            Click(new MapPoint(10.5f, 1.5f));

            Assert.That(_bootstrap.Selection.IsEmpty, Is.True);
        }

        [Test]
        public void AClickOnYourBuildingSelectsIt()
        {
            Begin();

            Click(new MapPoint(1.5f, 1.5f));

            Assert.That(_bootstrap.Selection.BuildingId, Is.EqualTo(TestMatches.BlueBaseId));
        }

        [Test]
        public void ADoubleClickSelectsTheSameTypeOnScreen()
        {
            Begin();
            var position = UnitOf(TestMatches.BlueWorkerA).Position;

            Click(position);
            Click(position);

            Assert.That(_bootstrap.Selection.Units, Is.EqualTo(new[] { TestMatches.BlueWorkerA, TestMatches.BlueWorkerB }));
        }

        [Test]
        public void DraggingABoxSelectsYourUnitsInside()
        {
            Begin();
            var press = Idle();
            press.Pointer = new Vector2(790f, 590f);
            press.SelectPressed = true;
            press.SelectHeld = true;
            _bootstrap.Tick(press, 0f);

            var release = Idle();
            release.Pointer = new Vector2(200f, 110f);
            release.SelectReleased = true;
            _bootstrap.Tick(release, 0f);

            Assert.That(_bootstrap.Selection.Units, Is.EqualTo(new[] { TestMatches.BlueWorkerA, TestMatches.BlueWorkerB, TestMatches.BlueSoldier }));
        }

        [Test]
        public void ARightClickOnGroundMovesTheSelection()
        {
            Begin();
            _bootstrap.Selection.SelectUnits(new[] { TestMatches.BlueWorkerA, TestMatches.BlueWorkerB, TestMatches.BlueSoldier }, false);

            RightClick(new MapPoint(7.5f, 1.5f));
            StepOnce();

            foreach (var id in new[] { TestMatches.BlueWorkerA, TestMatches.BlueWorkerB, TestMatches.BlueSoldier })
            {
                Assert.That(UnitOf(id).CurrentOrder.KindId, Is.EqualTo(BattleOrders.MoveId));
                Assert.That(UnitOf(id).CurrentOrder.Target.Point.X, Is.EqualTo(7.5f).Within(0.05f));
            }
        }

        [Test]
        public void ARightClickOnASiteSendsAWorkerToGather()
        {
            Begin();
            _bootstrap.Selection.SelectUnits(new[] { TestMatches.BlueWorkerA }, false);

            RightClick(TestMatches.SiteCell.Center);
            StepOnce();

            Assert.That(UnitOf(TestMatches.BlueWorkerA).CurrentOrder.KindId, Is.EqualTo(RtsEconomy.GatherKindId));
        }

        [Test]
        public void ARightClickOnAnEnemyInSightAttacksIt()
        {
            Begin();
            _bootstrap.Selection.SelectUnits(new[] { TestMatches.BlueSoldier }, false);

            RightClick(UnitOf(TestMatches.RedSoldier).Position);
            StepOnce();

            var order = UnitOf(TestMatches.BlueSoldier).CurrentOrder;
            Assert.That(order.KindId, Is.EqualTo(BattleOrders.AttackId));
            Assert.That(order.Target.EntityId, Is.EqualTo(TestMatches.RedSoldier));
        }

        [Test]
        public void TheAttackMoveKeyMakesTheNextClickAnAttackMove()
        {
            Begin();
            _bootstrap.Selection.SelectUnits(new[] { TestMatches.BlueSoldier }, false);
            var key = Idle();
            key.AttackMove = true;
            _bootstrap.Tick(key, 0f);
            Assert.That(_bootstrap.Mode, Is.EqualTo(PointerMode.AttackMove));

            Click(new MapPoint(7.5f, 1.5f));
            StepOnce();

            Assert.That(_bootstrap.Mode, Is.EqualTo(PointerMode.Select));
            Assert.That(UnitOf(TestMatches.BlueSoldier).CurrentOrder.KindId, Is.EqualTo(BattleOrders.AttackMoveId));
            Assert.That(_bootstrap.Selection.Units, Is.EqualTo(new[] { TestMatches.BlueSoldier }));
        }

        [Test]
        public void TheHoldKeyHoldsTheSelection()
        {
            Begin();
            _bootstrap.Selection.SelectUnits(new[] { TestMatches.BlueSoldier }, false);
            var key = Idle();
            key.Hold = true;

            _bootstrap.Tick(key, 0f);
            StepOnce();

            Assert.That(UnitOf(TestMatches.BlueSoldier).CurrentOrder.KindId, Is.EqualTo(BattleOrders.HoldId));
        }

        [Test]
        public void NumberGroupsAreAssignedWithTheModifierAndRecalledWithout()
        {
            Begin();
            _bootstrap.Selection.SelectUnits(new[] { TestMatches.BlueWorkerA, TestMatches.BlueSoldier }, false);
            var assign = Idle();
            assign.Group = 1;
            assign.GroupModifier = true;
            _bootstrap.Tick(assign, 0f);
            _bootstrap.Selection.Clear();

            var recall = Idle();
            recall.Group = 1;
            _bootstrap.Tick(recall, 0f);

            Assert.That(_bootstrap.Selection.Units, Is.EqualTo(new[] { TestMatches.BlueWorkerA, TestMatches.BlueSoldier }));
        }

        [Test]
        public void CancelClearsTheSelectionOrLeavesTheMode()
        {
            Begin();
            _bootstrap.Selection.SelectUnits(new[] { TestMatches.BlueSoldier }, false);
            var attackMove = Idle();
            attackMove.AttackMove = true;
            _bootstrap.Tick(attackMove, 0f);
            var cancel = Idle();
            cancel.Cancel = true;

            _bootstrap.Tick(cancel, 0f);
            Assert.That(_bootstrap.Mode, Is.EqualTo(PointerMode.Select));
            Assert.That(_bootstrap.Selection.IsEmpty, Is.False);

            _bootstrap.Tick(cancel, 0f);
            Assert.That(_bootstrap.Selection.IsEmpty, Is.True);
        }

        [Test]
        public void TheBuildKeyCyclesTheBuildingsAndAClickPlacesIt()
        {
            Begin();
            _bootstrap.Selection.SelectUnits(new[] { TestMatches.BlueWorkerA }, false);
            var build = Idle();
            build.Build = true;

            _bootstrap.Tick(build, 0f);
            Assert.That(_bootstrap.PlacingBuildingId, Is.EqualTo(BuildingSpec.HeadquartersId));
            _bootstrap.Tick(build, 0f);
            Assert.That(_bootstrap.Mode, Is.EqualTo(PointerMode.Place));
            Assert.That(_bootstrap.PlacingBuildingId, Is.EqualTo(BuildingSpec.BarracksId));

            var hover = Idle();
            hover.Pointer = ScreenOf(new MapPoint(7f, 1f));
            _bootstrap.Tick(hover, 0f);
            Assert.That(_bootstrap.Stage.Placement.gameObject.activeSelf, Is.True);

            Click(new MapPoint(7f, 1f));
            StepOnce();

            Assert.That(_bootstrap.Mode, Is.EqualTo(PointerMode.Select));
            Assert.That(_bootstrap.Stage.Placement.gameObject.activeSelf, Is.False);
            var order = UnitOf(TestMatches.BlueWorkerA).CurrentOrder;
            Assert.That(order.KindId, Is.EqualTo(RtsEconomy.BuildKindId));
            Assert.That(order.TypeId, Is.EqualTo(BuildingSpec.BarracksId));
            Assert.That(Cell.Containing(order.Target.Point), Is.EqualTo(new Cell(6, 0)));
        }

        [Test]
        public void PlacementNeedsAWorker()
        {
            Begin();
            _bootstrap.Selection.SelectUnits(new[] { TestMatches.BlueSoldier }, false);

            Assert.That(_bootstrap.BeginPlacement(BuildingSpec.BarracksId), Is.False);
            Assert.That(_bootstrap.Mode, Is.EqualTo(PointerMode.Select));
        }

        [Test]
        public void TheTrainKeyQueuesAtTheSelectedBuildingAndPays()
        {
            Begin();
            _bootstrap.Selection.SelectBuilding(TestMatches.BlueBaseId);
            var train = Idle();
            train.Train = true;

            _bootstrap.Tick(train, 0f);

            Assert.That(_bootstrap.Match.Economy.QueueOf(TestMatches.BlueBaseId), Is.EqualTo(new[] { UnitSpec.WorkerId }));
            Assert.That(
                _bootstrap.Game.FindFaction(FactionSpec.BlueId).StockOf(ResourceSpec.OreId),
                Is.EqualTo(RulesSpec.DefaultStartingOre - RtsEconomySpec.DefaultWorkerCost));
        }

        [Test]
        public void ProducingWhatTheBuildingCannotMakeIsRefused()
        {
            Begin();
            _bootstrap.Selection.SelectBuilding(TestMatches.BlueBaseId);

            Assert.That(_bootstrap.Produce(UnitSpec.SoldierId), Is.EqualTo(EconomyRefusal.CannotProduce));
            Assert.That(_bootstrap.Match.Economy.QueueOf(TestMatches.BlueBaseId), Is.Empty);
        }

        [Test]
        public void TheFogHidesWhatThePlayerCannotSee()
        {
            Begin();

            _bootstrap.Stage.TryFindBuilding(TestMatches.RedBaseId, out var redBase);
            _bootstrap.Stage.TryFindUnit(TestMatches.RedSoldier, out var redSoldier);
            _bootstrap.Stage.TryFindUnit(TestMatches.RedWorker, out var redWorker);
            Assert.That(redBase.gameObject.activeSelf, Is.False);
            Assert.That(redWorker.gameObject.activeSelf, Is.False);
            Assert.That(redSoldier.gameObject.activeSelf, Is.True);
            Assert.That(_bootstrap.Stage.IsFogged(new Cell(14, 6)), Is.True);
            Assert.That(_bootstrap.Stage.IsFogged(new Cell(4, 2)), Is.False);
        }

        [Test]
        public void LandmarkLabelsShowTheTextOfTheirKey()
        {
            Begin(new[] { new LandmarkSpec("bridge", new Cell(10, 0), "はし", null, "test.bridge") });
            Assert.That(_bootstrap.Stage.LabelTexts, Has.Count.EqualTo(1));
            Assert.That(_bootstrap.Stage.LabelTexts[0].text, Is.EqualTo("test.bridge"));

            var table = new StringTable(new Dictionary<string, string> { { "test.bridge", "Bridge" } });
            _bootstrap.Use(new TextLookup(() => table));

            Assert.That(_bootstrap.Stage.LabelTexts[0].text, Is.EqualTo("Bridge"));
        }

        [Test]
        public void AClickOnTheMinimapMovesTheCamera()
        {
            Begin();
            var input = Idle();
            input.Pointer = _minimapCenter;
            input.SelectPressed = true;
            input.SelectHeld = true;

            _bootstrap.Tick(input, 0f);

            Assert.That(_bootstrap.CameraRig.Focus.X, Is.EqualTo(8f).Within(1e-3f));
            Assert.That(_bootstrap.CameraRig.Focus.Y, Is.EqualTo(4f).Within(1e-3f));
            Assert.That(_bootstrap.Selection.IsEmpty, Is.True);
        }

        [Test]
        public void ARightClickOnTheMinimapSendsTheSelection()
        {
            Begin();
            _bootstrap.Selection.SelectUnits(new[] { TestMatches.BlueWorkerB }, false);
            var input = Idle();
            input.Pointer = _minimapCenter;
            input.CommandPressed = true;

            _bootstrap.Tick(input, 0f);
            StepOnce();

            var order = UnitOf(TestMatches.BlueWorkerB).CurrentOrder;
            Assert.That(order.KindId, Is.EqualTo(BattleOrders.MoveId));
            Assert.That(order.Target.Point.X, Is.EqualTo(8f).Within(1e-3f));
            Assert.That(order.Target.Point.Y, Is.EqualTo(4f).Within(1e-3f));
        }

        [Test]
        public void ANewGameStartsOverWithANewStage()
        {
            Begin();
            var firstStage = _bootstrap.Stage;
            _bootstrap.Tick(Idle(), 0.125f);

            _bootstrap.NewGame();

            Assert.That(firstStage == null, Is.True);
            Assert.That(_bootstrap.Game.Tick, Is.EqualTo(0));
        }

        [Test]
        public void TheEnemyAiPlaysEveryFactionButThePlayers()
        {
            _bootstrap.Begin(TestMatches.NewContent(), ai: AiSpec.Default);

            Assert.That(_bootstrap.UsesEnemyAi, Is.True);
            Assert.That(_bootstrap.Match.Ais, Has.Count.EqualTo(1));
            Assert.That(_bootstrap.Match.Ais[0].FactionId, Is.EqualTo(FactionSpec.RedId));
            Assert.That(_bootstrap.Match.Ais[0].Difficulty.Id, Is.EqualTo(AiSpec.Default.DefaultDifficulty));
        }

        [Test]
        public void TheEnemyAiCanBeTurnedOffOrGivenADifficulty()
        {
            _bootstrap.Begin(TestMatches.NewContent(), ai: AiSpec.Default);
            var other = AiSpec.Default.Difficulties.Items[AiSpec.Default.Difficulties.Count - 1].Id;

            _bootstrap.UseEnemyAi(true, other);
            _bootstrap.NewGame();

            Assert.That(_bootstrap.Match.Ais[0].Difficulty.Id, Is.EqualTo(other));

            _bootstrap.UseEnemyAi(false);
            _bootstrap.NewGame();

            Assert.That(_bootstrap.Match.Ais, Is.Empty);
        }

        [Test]
        public void AnUnknownDifficultyPlaysTheDefault()
        {
            _bootstrap.UseEnemyAi(true, "nightmare");
            UnityEngine.TestTools.LogAssert.Expect(
                LogType.Error, $"{Log.Tag} no ai difficulty 'nightmare' is in the ai; playing '{AiSpec.Default.DefaultDifficulty}'");

            _bootstrap.Begin(TestMatches.NewContent(), ai: AiSpec.Default);

            Assert.That(_bootstrap.Match.Ais[0].Difficulty.Id, Is.EqualTo(AiSpec.Default.DefaultDifficulty));
        }

        [Test]
        public void WithoutAnAiSpecNoFactionIsPlayedByTheAi()
        {
            Begin();

            Assert.That(_bootstrap.Ai, Is.Null);
            Assert.That(_bootstrap.Match.Ais, Is.Empty);
        }

        private void Begin(LandmarkSpec[] landmarks = null)
        {
            _bootstrap.Begin(TestMatches.NewContent(landmarks));
        }

        private FrameInput Idle()
        {
            return new FrameInput { ScreenSize = _screen, Pointer = new Vector2(400f, 300f) };
        }

        private Unit UnitOf(int id)
        {
            Assert.That(_bootstrap.Game.TryFindUnit(id, out var unit), Is.True, "unit " + id);
            return unit;
        }

        private Vector2 ScreenOf(MapPoint point)
        {
            var screen = _camera.WorldToScreenPoint(_bootstrap.Stage.Frame.ToWorld(point));
            return new Vector2(screen.x, screen.y);
        }

        private void Click(MapPoint point)
        {
            var input = Idle();
            input.Pointer = ScreenOf(point);
            input.SelectPressed = true;
            input.SelectReleased = true;
            _bootstrap.Tick(input, 0f);
        }

        private void RightClick(MapPoint point)
        {
            var input = Idle();
            input.Pointer = ScreenOf(point);
            input.CommandPressed = true;
            _bootstrap.Tick(input, 0f);
        }

        private void StepOnce()
        {
            _bootstrap.Tick(Idle(), _bootstrap.Game.TickSeconds);
        }
    }
}
