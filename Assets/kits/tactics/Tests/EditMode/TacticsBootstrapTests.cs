using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Tactics.Core;
using Tactics.Runtime;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Tactics.Tests
{
    // EditMode では Awake が呼ばれないので、Begin で内容を渡して始め、Tick に操作と経過秒を渡して Play と同じ手順で進める。
    public sealed class TacticsBootstrapTests
    {
        private const float Tolerance = 1e-4f;

        // 歩きを 1 回で見せ終えるのに足りる秒数。盤のどの経路も unitMoveSpeed で 1 秒あれば歩き切るので、十分に長く取る。
        private const float LongSeconds = 100f;

        private readonly List<Object> _made = new List<Object>();
        private TacticsBootstrap _bootstrap;
        private Camera _camera;

        [SetUp]
        public void SetUp()
        {
            _bootstrap = new GameObject("Tactics").AddComponent<TacticsBootstrap>();
            _camera = new GameObject("Camera").AddComponent<Camera>();
            _made.Add(_bootstrap.gameObject);
            _made.Add(_camera.gameObject);
            _bootstrap.Wire(null, _camera);
        }

        [TearDown]
        public void TearDown()
        {
            if (_bootstrap != null && _bootstrap.Stage != null)
            {
                _made.Add(_bootstrap.Stage.gameObject);
            }

            foreach (var made in _made)
            {
                if (made != null)
                {
                    Object.DestroyImmediate(made);
                }
            }

            _made.Clear();
        }

        [Test]
        public void TheShippedContentStartsOnTurnOneOfThePlayerPhase()
        {
            var content = ShippedContent();
            var started = new List<TacticsGame>();
            _bootstrap.GameStarted += started.Add;

            _bootstrap.Begin(content);

            var game = _bootstrap.Game;
            Assert.That(started, Is.EqualTo(new[] { game }));
            Assert.That(game.Content, Is.SameAs(content));
            Assert.That(game.IsRunning, Is.True);
            Assert.That(game.Phase, Is.EqualTo(TacticsPhase.Player));
            Assert.That(game.Turn, Is.EqualTo(1));
            Assert.That(_bootstrap.Commander.Game, Is.SameAs(game));
            Assert.That(_bootstrap.Commander.IsAccepting, Is.True);

            var stage = _bootstrap.Stage;
            Assert.That(stage, Is.Not.Null);
            Assert.That(stage.Fits(game), Is.True);
            Assert.That(stage.Cursor.gameObject.activeSelf, Is.True);
            var cursorAt = stage.CellPosition(_bootstrap.Commander.Cursor) + new Vector3(0f, TacticsStage.CursorLift, 0f);
            Assert.That(Distance(stage.Cursor.localPosition, cursorAt), Is.LessThan(Tolerance));

            // 盤の中心は Stage の原点。同梱の cameraOffset だけ離れて中心を見下ろす。
            var offset = content.Rules.CameraOffset;
            var expected = stage.transform.position + new Vector3(offset.X, offset.Y, offset.Z);
            Assert.That(Distance(_camera.transform.position, expected), Is.LessThan(Tolerance));
        }

        [Test]
        public void TheCommanderDrivesTheCursorAndTheRanges()
        {
            _bootstrap.Begin(ShippedContent());
            var commander = _bootstrap.Commander;
            var stage = _bootstrap.Stage;

            // 同梱の地図では自軍の 1 体目 (3, 8) にカーソルが乗って始まる。決定でそのユニットの止まれるマスを移動の板で見せる。
            Assert.That(commander.Cursor, Is.EqualTo(new TacticsCell(3, 8)));
            _bootstrap.Tick(TacticsCommand.Confirm, false, 0f);

            Assert.That(commander.Mode, Is.EqualTo(TacticsCommanderMode.ChooseMove));
            Assert.That(ActiveCount(stage.MoveHighlights), Is.EqualTo(commander.Range.Count));
            Assert.That(ActiveCount(stage.AttackHighlights), Is.Zero);

            _bootstrap.Tick(TacticsCommand.Move(0, -1), false, 0f);

            Assert.That(commander.Cursor, Is.EqualTo(new TacticsCell(3, 7)));
            var cursor = stage.Cursor.localPosition;
            var cell = stage.CellPosition(commander.Cursor);
            Assert.That(cursor.x, Is.EqualTo(cell.x).Within(Tolerance));
            Assert.That(cursor.z, Is.EqualTo(cell.z).Within(Tolerance));

            _bootstrap.Tick(TacticsCommand.Cancel, false, 0f);

            Assert.That(commander.Mode, Is.EqualTo(TacticsCommanderMode.Browse));
            Assert.That(ActiveCount(stage.MoveHighlights), Is.Zero);
        }

        [Test]
        public void TheEnemyPhaseStepsOneEnemyPerInterval()
        {
            var content = ShippedContent();
            _bootstrap.Begin(content);
            var game = _bootstrap.Game;
            var interval = content.Rules.EnemyStepSeconds;
            Assert.That(interval, Is.GreaterThan(0f), "the shipped rules wait between enemies");

            _bootstrap.Tick(TacticsCommand.EndTurn, false, 0f);

            Assert.That(game.Phase, Is.EqualTo(TacticsPhase.Enemy));
            Assert.That(_bootstrap.Stage.Cursor.gameObject.activeSelf, Is.False, "the cursor hides during the enemy phase");
            var enemies = game.AliveCount(TacticsTeam.Enemy);

            // 半分ずつ足すのは、float の引き算でちょうど 0 になり、間隔ちょうどで 1 体目が動くことを確かめるため。
            _bootstrap.Tick(null, false, interval * 0.5f);
            Assert.That(ActedEnemies(game), Is.Zero, "no enemy moves before the interval");

            _bootstrap.Tick(null, false, interval * 0.5f);
            Assert.That(ActedEnemies(game), Is.EqualTo(1), "one enemy moves when the interval has passed");

            // 決定やターン終了は敵フェーズの間は効かない。
            _bootstrap.Tick(TacticsCommand.EndTurn, false, 0f);
            Assert.That(ActedEnemies(game), Is.EqualTo(1));

            var ticks = 1;
            while (game.Phase == TacticsPhase.Enemy && ticks < enemies + 10)
            {
                var before = ActedEnemies(game);
                _bootstrap.Tick(null, false, LongSeconds);
                ticks++;
                Assert.That(ActedEnemies(game) - before, Is.EqualTo(1), "one tick steps one enemy");
            }

            Assert.That(ticks, Is.EqualTo(enemies));
            Assert.That(game.Phase, Is.EqualTo(TacticsPhase.Player));
            Assert.That(game.Turn, Is.EqualTo(2));
            Assert.That(_bootstrap.Commander.IsAccepting, Is.True);
            Assert.That(_bootstrap.Stage.Cursor.gameObject.activeSelf, Is.True);
        }

        [Test]
        public void TheEnemyWaitsUntilTheStageHasShownTheWalk()
        {
            var shipped = ShippedContent();

            // 間隔を 0 にして、待つのは歩きを見せている間だけにする。
            var content = WithRules(shipped, new TacticsRulesSpec(enemyStepSeconds: 0f));
            _bootstrap.Begin(content);
            var game = _bootstrap.Game;
            _bootstrap.Tick(TacticsCommand.EndTurn, false, 0f);

            _bootstrap.Tick(null, false, 0f);

            // 地図の 1 体目の敵 (4, 1) は aggressive で、自軍は 7 行先にいるので必ず近づいて歩く。
            Assert.That(ActedEnemies(game), Is.EqualTo(1));
            Assert.That(_bootstrap.Stage.IsAnimating, Is.True, "the first enemy walks toward the player");

            _bootstrap.Tick(null, false, 0f);
            Assert.That(ActedEnemies(game), Is.EqualTo(1), "the next enemy waits for the walk");

            _bootstrap.Tick(null, false, LongSeconds);
            Assert.That(ActedEnemies(game), Is.EqualTo(2), "the next enemy moves once the walk has been shown");
        }

        [Test]
        public void RestartStartsAgainAfterTheOutcome()
        {
            var shipped = ShippedContent();

            // 1 ターンで時間切れにして、敵フェーズを回し切ると決着するようにする。
            var content = WithRules(shipped, new TacticsRulesSpec(turnLimit: 1, enemyStepSeconds: 0f));
            var started = new List<TacticsGame>();
            _bootstrap.GameStarted += started.Add;
            _bootstrap.Begin(content);
            var first = _bootstrap.Game;

            _bootstrap.Tick(null, true, 0f);
            Assert.That(_bootstrap.Game, Is.SameAs(first), "restart is ignored before the outcome");

            _bootstrap.Tick(TacticsCommand.EndTurn, false, 0f);
            for (var i = 0; i < 100 && first.Phase != TacticsPhase.Ended; i++)
            {
                _bootstrap.Tick(null, false, LongSeconds);
            }

            Assert.That(first.Phase, Is.EqualTo(TacticsPhase.Ended));
            Assert.That(first.Outcome, Is.Not.EqualTo(TacticsOutcome.None));
            Assert.That(_bootstrap.Stage.Cursor.gameObject.activeSelf, Is.False);

            _bootstrap.Tick(TacticsCommand.Confirm, false, 0f);
            Assert.That(_bootstrap.Game, Is.SameAs(first), "confirm does not restart");

            _bootstrap.Tick(null, true, 0f);

            var second = _bootstrap.Game;
            Assert.That(second, Is.Not.SameAs(first));
            Assert.That(started, Is.EqualTo(new[] { first, second }));
            Assert.That(second.Phase, Is.EqualTo(TacticsPhase.Player));
            Assert.That(second.Turn, Is.EqualTo(1));
            Assert.That(second.AliveCount(TacticsTeam.Enemy), Is.EqualTo(content.Map.Units.Count(u => u.Team == TacticsTeam.Enemy)));
            Assert.That(_bootstrap.Commander.Game, Is.SameAs(second));
            Assert.That(_bootstrap.Stage.Fits(second), Is.True);
            Assert.That(_bootstrap.Stage.Cursor.gameObject.activeSelf, Is.True);
        }

        [Test]
        public void TickBeforeBeginIsRefused()
        {
            Assert.Throws<System.InvalidOperationException>(() => _bootstrap.Tick(null, false, 0f));
            Assert.Throws<System.ArgumentNullException>(() => _bootstrap.Begin(null));
        }

        [Test]
        public void TheContentComesFromTheOverridesOrResources()
        {
            var problems = new List<string>();

            var shipped = TacticsBootstrap.LoadContentFromResources(problems);

            Assert.That(problems, Is.Empty);
            Assert.That(shipped, Is.Not.SameAs(TacticsContent.Default));

            var missing = TacticsBootstrap.LoadContent(null, null, null, null, null, problems);

            Assert.That(missing, Is.Not.Null);
            Assert.That(problems, Has.Count.EqualTo(5), "each missing file is reported once");
            Assert.That(problems, Has.All.StartWith(TacticsLog.Tag));
            Assert.That(problems[0], Does.Contain("Resources/" + TacticsResources.RulesPath + ".json"));
        }

        private static TacticsContent ShippedContent()
        {
            var problems = new List<string>();
            var content = TacticsBootstrap.LoadContentFromResources(problems);
            Assert.That(problems, Is.Empty);
            return content;
        }

        private static TacticsContent WithRules(TacticsContent content, TacticsRulesSpec rules)
        {
            return new TacticsContent(rules, content.Terrain, content.Units, content.Ai, content.Map);
        }

        // 反撃で倒れた敵も行動を終えているので、生きているかは見ずに数える。
        private static int ActedEnemies(TacticsGame game)
        {
            return game.Units.Count(u => u.Team == TacticsTeam.Enemy && u.HasActed);
        }

        private static int ActiveCount(IReadOnlyList<Transform> pieces)
        {
            return pieces.Count(p => p != null && p.gameObject.activeSelf);
        }

        private static float Distance(Vector3 a, Vector3 b)
        {
            return Vector3.Distance(a, b);
        }
    }
}
