using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Numerics;
using System.Text;
using GameKit.Core;
using GameKit.Navigation;
using NUnit.Framework;

namespace Rts.Core.Tests
{
    // 1 刻みに作る流れ場の数と、視界を計算する数の上限を Battle に効かせたときの試合。
    public sealed class BattleWorkLimitTests
    {
        private static readonly Cell _blueBase = new Cell(0, 10);
        private static readonly Cell _redBase = new Cell(20, 0);

        [Test]
        public void TheSameInputGivesTheSameMatchUnderTheLimits()
        {
            var limited = new MovementSpec(maxFlowFieldBuildsPerUpdate: 1, maxSightLooksPerUpdate: 1);

            var first = Skirmish(limited);
            var second = Skirmish(limited);

            Assert.That(second, Is.EqualTo(first));
        }

        [Test]
        public void NoLimitPlaysTheSameMatchAsTheDefault()
        {
            var unlimited = new MovementSpec(maxFlowFieldBuildsPerUpdate: 0, maxSightLooksPerUpdate: 0);

            Assert.That(Skirmish(unlimited), Is.EqualTo(Skirmish(MovementSpec.Default)));
        }

        [Test]
        public void EveryoneStillGoesAroundTheWallWhenOneFieldIsBuiltPerTick()
        {
            var battle = new Battle(new MovementSpec(maxFlowFieldBuildsPerUpdate: 1), Battlefield.Peaceful());
            var game = Battlefield.NewGame(battle, WalledRows(), _blueBase, _redBase);
            var squad = Squad(game, FactionSpec.BlueId, 1);
            var goal = new Vector2(15.5f, 5.5f);

            Battlefield.Issue(game, squad, BattleOrders.Move(goal));
            var events = Battlefield.RunUntilIdle(game, squad, 1200);

            Assert.That(squad.All(unit => unit.CurrentOrder == null), Is.True, "everyone finished the move");
            Assert.That(events.Where(e => e.Kind == MatchEventKind.OrderFailed), Is.Empty);
            foreach (var unit in squad)
            {
                Assert.That(unit.Position.X, Is.GreaterThan(10f), "unit " + unit.Id + " went around the wall");
                Assert.That(game.IsOpen(Cell.Containing(unit.Position)), Is.True, "unit " + unit.Id + " stands on open ground");
            }
        }

        [Test]
        public void ASightLimitDelaysWhatAFactionSeesThenCatchesUp()
        {
            var battle = new Battle(new MovementSpec(maxSightLooksPerUpdate: 1), Battlefield.Peaceful());
            var game = Battlefield.NewGame(battle, Battlefield.Rows(20, 10), new Cell(0, 0), new Cell(17, 0));
            var near = Battlefield.Spawn(game, UnitSpec.SoldierId, FactionSpec.BlueId, 4.5f, 4.5f);
            Battlefield.Spawn(game, UnitSpec.SoldierId, FactionSpec.BlueId, 15.5f, 2.5f);
            var nearCell = new Cell(4, 4);
            var farCell = new Cell(15, 2);
            var movedCell = new Cell(12, 8);

            // 見る側は 2 体のユニットと 2 つの本部の 4 つで、1 刻みに 1 つずつ見るので一巡に 4 刻みかかる。
            game.Step();
            Assert.That(battle.VisibilityAt(FactionSpec.BlueId, nearCell), Is.EqualTo(CrowdVisibility.Visible));
            Assert.That(battle.VisibilityAt(FactionSpec.BlueId, farCell), Is.EqualTo(CrowdVisibility.Unseen), "the second unit has not looked yet");

            game.Step();
            Assert.That(battle.VisibilityAt(FactionSpec.BlueId, farCell), Is.EqualTo(CrowdVisibility.Visible));

            Battlefield.Run(game, 2);
            Assert.That(battle.VisibilityAt(FactionSpec.BlueId, movedCell), Is.EqualTo(CrowdVisibility.Unseen));
            near.Position = movedCell.Center;
            game.Step();
            Assert.That(battle.VisibilityAt(FactionSpec.BlueId, movedCell), Is.EqualTo(CrowdVisibility.Visible));
            Assert.That(battle.VisibilityAt(FactionSpec.BlueId, nearCell), Is.EqualTo(CrowdVisibility.Visible), "the old place stays in view until the pass ends");

            Battlefield.Run(game, 3);
            Assert.That(battle.VisibilityAt(FactionSpec.BlueId, nearCell), Is.EqualTo(CrowdVisibility.Seen));
            Assert.That(battle.VisibilityAt(FactionSpec.BlueId, movedCell), Is.EqualTo(CrowdVisibility.Visible));
            Assert.That(battle.VisibilityAt(FactionSpec.BlueId, farCell), Is.EqualTo(CrowdVisibility.Visible));
        }

        // 青と赤の組が壁を回って撃ち合いながら進む試合を 400 刻み進め、ユニットの位置と体力、イベント、撃った弾を文字にする。
        private static string Skirmish(MovementSpec movement)
        {
            var battle = new Battle(movement);
            var game = Battlefield.NewGame(battle, WalledRows(), _blueBase, _redBase);
            var blue = Squad(game, FactionSpec.BlueId, 1);
            var red = Squad(game, FactionSpec.RedId, 12);

            Battlefield.Issue(game, blue, BattleOrders.AttackMove(new Vector2(19.5f, 3.5f)));
            Battlefield.Issue(game, red, BattleOrders.AttackMove(new Vector2(3.5f, 3.5f)));
            var text = new StringBuilder();
            for (var tick = 0; tick < 400; tick++)
            {
                game.Step();
                foreach (var e in game.Events.Where(e => e.Tick == game.Tick))
                {
                    text.Append(e.Tick).Append(' ').Append(e.Kind).Append(' ').Append(e.EntityId).Append(' ').Append(e.TypeId).Append('\n');
                }

                foreach (var shot in battle.Shots)
                {
                    text.Append(shot.AttackerId).Append('>').Append(shot.TargetId).Append(' ').Append(shot.Damage).Append('\n');
                }

                battle.ClearShots();
            }

            foreach (var unit in blue.Concat(red))
            {
                text.Append(unit.Id)
                    .Append(' ')
                    .Append(unit.Position.X.ToString("R", CultureInfo.InvariantCulture))
                    .Append(' ')
                    .Append(unit.Position.Y.ToString("R", CultureInfo.InvariantCulture))
                    .Append(' ')
                    .Append(unit.Health)
                    .Append(' ')
                    .Append(unit.Alive)
                    .Append('\n');
            }

            return text.ToString();
        }

        private static List<Unit> Squad(Game game, string factionId, int left)
        {
            var squad = new List<Unit>();
            for (var y = 2; y <= 5; y++)
            {
                for (var x = left; x < left + 5; x++)
                {
                    squad.Add(Battlefield.Spawn(game, UnitSpec.SoldierId, factionId, x + 0.5f, y + 0.5f));
                }
            }

            return squad;
        }

        // 9 列目に、下の 4 行を残して岩の壁がある 24x14 のマップ。
        private static string[] WalledRows()
        {
            var rows = new string[14];
            for (var y = 0; y < rows.Length; y++)
            {
                rows[y] = y < 10 ? new string('.', 9) + "#" + new string('.', 14) : new string('.', 24);
            }

            return rows;
        }
    }
}
