using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Numerics;
using GameKit.Navigation;
using NUnit.Framework;

namespace Rts.Core.Tests
{
    public sealed class EnemyAiTests
    {
        // 40x9 の地面。青の本部は左上 (1, 3) の 3x3、赤の本部は (35, 3) の 3x3。
        private static readonly Cell _blueBase = new Cell(1, 3);
        private static readonly Cell _redBase = new Cell(35, 3);

        private static readonly Vector2 _blueHome = new Vector2(2.5f, 4.5f);

        [Test]
        public void TwoAisPlayingFromAFixedSeedReachAResult()
        {
            var (game, _, _) = AiMatch(seed: 7);

            // 20 分。
            for (var i = 0; i < 20 * 60 * RulesSpec.DefaultTicksPerSecond && !game.Ended; i++)
            {
                game.Step();
            }

            Assert.That(game.Ended, Is.True, "the hard ai should break the easy ai within 20 minutes");
            Assert.That(game.WinnerId, Is.Not.Null);
        }

        [Test]
        public void TheSameSeedPlaysTheSameMatch()
        {
            var first = PlayAiMatch();
            var second = PlayAiMatch();

            Assert.That(second, Is.EqualTo(first));
        }

        [Test]
        public void AnEnemyInTheFogIsNotTargeted()
        {
            var battle = new Battle(combat: new CombatSpec(buildings: Battlefield.Blind()));
            var ai = new EnemyAi(FactionSpec.BlueId, Watchful(attackArmySize: 99, defendRadius: 14f), battle);
            var game = NewField(battle, ai);
            var guard = Battlefield.Spawn(game, UnitSpec.SoldierId, FactionSpec.BlueId, 5.5f, 4.5f);

            // 青の本部から 10.5 マスで守る範囲の内だが、青の兵の視界 (6 マス) の外。
            var hidden = Battlefield.Spawn(game, UnitSpec.SoldierId, FactionSpec.RedId, 14.5f, 4.5f);
            var commands = Run(game, ai, 60);

            Assert.That(battle.CanSee(FactionSpec.BlueId, hidden.Id), Is.False);
            Assert.That(ai.Defending, Is.False);
            Assert.That(commands.Where(c => Aims(c, hidden.Id, hidden.Position)), Is.Empty, "the ai must not aim at what it cannot see");
            Assert.That(guard.CurrentOrder, Is.Null);

            // 兵の視界に入ると、守りに向かう。
            hidden.Position = new Vector2(10.5f, 4.5f);
            commands = Run(game, ai, 10);

            Assert.That(ai.Defending, Is.True);
            Assert.That(
                commands.Any(c => c.Order.KindId == BattleOrders.AttackMoveId && c.UnitIds.Contains(guard.Id)
                    && Vector2.Distance(c.Order.Target.Point, new Vector2(10.5f, 4.5f)) < 0.5f),
                Is.True);
        }

        [Test]
        public void AnEnemyBuildingIsRememberedOnlyOnceSeen()
        {
            var battle = new Battle();
            var economy = new RtsEconomy(Content.Default);
            var ai = new EnemyAi(
                FactionSpec.BlueId,
                new AiDifficultySpec("scout", buildOrder: Array.Empty<string>(), unitMix: Array.Empty<AiMixSpec>(), scoutSeconds: 0f, attackArmySize: 99),
                battle,
                economy);
            var game = NewMatch(battle, economy, ai);
            var redBase = game.Buildings.First(building => building.FactionId == FactionSpec.RedId);
            var scout = GameTests.UnitsOf(game, FactionSpec.BlueId).First(unit => unit.TypeId == UnitSpec.SoldierId);

            game.Step();
            game.Step();
            Assert.That(ai.Remembers(redBase.Id), Is.False);
            Assert.That(scout.CurrentOrder.KindId, Is.EqualTo(BattleOrders.MoveId), "the soldier goes scouting");
            Assert.That(Vector2.Distance(scout.CurrentOrder.Target.Point, redBase.Center), Is.LessThan(0.01f), "toward the red start written on the map");

            var firstSeen = 0;
            for (var i = 0; i < 1200 && !ai.Remembers(redBase.Id); i++)
            {
                game.Step();
                if (firstSeen == 0 && battle.CanSee(FactionSpec.BlueId, redBase.Id))
                {
                    firstSeen = game.Tick;
                }
            }

            Assert.That(ai.Remembers(redBase.Id), Is.True);
            Assert.That(firstSeen, Is.GreaterThan(0).And.LessThanOrEqualTo(game.Tick), "remembered only after the scout saw it");
        }

        [Test]
        public void TheArmyComesHomeWhenTheBaseIsAttacked()
        {
            var battle = new Battle();
            var ai = new EnemyAi(FactionSpec.BlueId, Watchful(attackArmySize: 2, defendRadius: 8f), battle);
            var game = NewField(battle, ai);
            var army = new[]
            {
                Battlefield.Spawn(game, UnitSpec.SoldierId, FactionSpec.BlueId, 6.5f, 3.5f),
                Battlefield.Spawn(game, UnitSpec.SoldierId, FactionSpec.BlueId, 6.5f, 5.5f),
            };

            Run(game, ai, 140);
            Assert.That(ai.Attacking, Is.True);
            Assert.That(army.Select(unit => unit.Position.X), Is.All.GreaterThan(15f), "the army marched toward the red start");

            var raiders = new[]
            {
                Battlefield.Spawn(game, UnitSpec.SoldierId, FactionSpec.RedId, 6.5f, 4.5f),
                Battlefield.Spawn(game, UnitSpec.SoldierId, FactionSpec.RedId, 6.5f, 2.5f),
            };
            var before = army.Select(unit => Vector2.Distance(unit.Position, _blueHome)).ToArray();

            Run(game, ai, 10);
            Assert.That(ai.Defending, Is.True);
            Assert.That(ai.Attacking, Is.False, "the attack is called off");
            foreach (var unit in army)
            {
                Assert.That(unit.CurrentOrder.KindId, Is.EqualTo(BattleOrders.AttackMoveId));
                Assert.That(Vector2.Distance(unit.CurrentOrder.Target.Point, raiders[0].Position), Is.LessThan(4f));
            }

            Run(game, ai, 100);
            for (var i = 0; i < army.Length; i++)
            {
                Assert.That(Vector2.Distance(army[i].Position, _blueHome), Is.LessThan(before[i] - 5f), "soldier " + i + " came back");
            }
        }

        [Test]
        public void AWoundedAttackerFallsBackToTheRally()
        {
            var battle = new Battle();
            var ai = new EnemyAi(FactionSpec.BlueId, Watchful(attackArmySize: 2, defendRadius: 8f, retreatHealth: 0.5f), battle);
            var game = NewField(battle, ai);
            var army = new[]
            {
                Battlefield.Spawn(game, UnitSpec.SoldierId, FactionSpec.BlueId, 6.5f, 3.5f),
                Battlefield.Spawn(game, UnitSpec.SoldierId, FactionSpec.BlueId, 6.5f, 5.5f),
            };

            Run(game, ai, 40);
            Assert.That(ai.Attacking, Is.True);

            // 60 の体力のうち 25 だけ残す。半分を割るので引く。
            game.Damage(army[0].Id, 35);
            Run(game, ai, 6);

            Assert.That(army[0].CurrentOrder.KindId, Is.EqualTo(BattleOrders.MoveId));
            Assert.That(Vector2.Distance(army[0].CurrentOrder.Target.Point, ai.Rally), Is.LessThan(0.01f));
            Assert.That(army[1].CurrentOrder.KindId, Is.EqualTo(BattleOrders.AttackMoveId), "the healthy soldier keeps going");
            Assert.That(ai.Attacking, Is.True);
        }

        [Test]
        public void TheReactionDelayComesFromTheDifficulty()
        {
            var battle = new Battle();
            var ai = new EnemyAi(FactionSpec.BlueId, Watchful(attackArmySize: 99, defendRadius: 8f, reactionSeconds: 2f), battle);
            var game = NewField(battle, ai);
            Battlefield.Spawn(game, UnitSpec.SoldierId, FactionSpec.BlueId, 6.5f, 4.5f);

            // 1 刻み目に考え、次は 2 秒 × 20 刻み後の 41 刻み目に考える。
            game.Step();
            Battlefield.Spawn(game, UnitSpec.SoldierId, FactionSpec.RedId, 9.5f, 1.5f);
            while (game.Tick < 40)
            {
                game.Step();
                Assert.That(ai.Defending, Is.False, "tick " + game.Tick.ToString(CultureInfo.InvariantCulture));
            }

            game.Step();
            Assert.That(ai.Defending, Is.True);
        }

        [Test]
        public void TheAiBuildsInOrderAndProducesByTheMix()
        {
            var battle = new Battle();
            var economy = new RtsEconomy(Content.Default);
            var ai = new EnemyAi(
                FactionSpec.BlueId,
                new AiDifficultySpec(
                    "builder",
                    buildOrder: new[] { BuildingSpec.BarracksId },
                    unitMix: new[] { new AiMixSpec(UnitSpec.WorkerId, 1f), new AiMixSpec(UnitSpec.SoldierId, 1f) },
                    scoutUnitId: string.Empty,
                    attackArmySize: 99,
                    attackIntervalSeconds: 3600f),
                battle,
                economy);
            var game = NewMatch(battle, economy, ai);
            var home = game.Buildings.First(building => building.FactionId == FactionSpec.BlueId);
            var produced = new List<EconomyEvent>();

            for (var i = 0; i < 2400; i++)
            {
                game.Step();
                produced.AddRange(economy.Events.Where(e => e.Kind == EconomyEventKind.Produced && e.FactionId == FactionSpec.BlueId));
            }

            var barracks = game.Buildings.Single(building => building.FactionId == FactionSpec.BlueId && building.TypeId == BuildingSpec.BarracksId);
            Assert.That(economy.IsUnderConstruction(barracks.Id), Is.False);
            Assert.That(
                Math.Max(barracks.Cell.X - (home.Cell.X + home.Spec.Width), home.Cell.X - (barracks.Cell.X + barracks.Spec.Width)) >= 1
                || Math.Max(barracks.Cell.Y - (home.Cell.Y + home.Spec.Height), home.Cell.Y - (barracks.Cell.Y + barracks.Spec.Height)) >= 1,
                Is.True,
                "a lane is left between the barracks and the headquarters");
            // 始めは作業員 3 と兵 1 で、1:1 の比では兵が足りない。兵舎が建つまで、拠点は作業員を作らずに待つ。
            Assert.That(produced[0].TypeId, Is.EqualTo(UnitSpec.SoldierId));
            Assert.That(produced.Select(e => e.TypeId), Does.Contain(UnitSpec.WorkerId));

            var workers = GameTests.UnitsOf(game, FactionSpec.BlueId).Count(unit => unit.TypeId == UnitSpec.WorkerId);
            var soldiers = GameTests.UnitsOf(game, FactionSpec.BlueId).Count(unit => unit.TypeId == UnitSpec.SoldierId);
            Assert.That(Math.Abs(workers - soldiers), Is.LessThanOrEqualTo(2), "a 1:1 mix keeps the counts close");
            Assert.That(
                GameTests.UnitsOf(game, FactionSpec.BlueId).Count(unit => unit.CurrentOrder?.KindId == RtsEconomy.GatherKindId),
                Is.GreaterThanOrEqualTo(3),
                "idle workers are sent to gather");
        }

        [Test]
        public void WorkersWithNothingToGatherJoinTheAttack()
        {
            var battle = new Battle();
            var content = FieldContent();
            var economy = new RtsEconomy(content);
            var ai = new EnemyAi(
                FactionSpec.BlueId,
                new AiDifficultySpec(
                    "idle",
                    buildOrder: Array.Empty<string>(),
                    unitMix: Array.Empty<AiMixSpec>(),
                    scoutUnitId: string.Empty,
                    attackArmySize: 2,
                    attackIntervalSeconds: 0f),
                battle,
                economy);
            var game = new Game(
                content,
                new MatchSetup(orders: economy.RegisterOrders(battle.Register(new OrderKinds())), systems: new List<IMatchSystem> { battle, economy, ai }));
            var workers = new[]
            {
                Battlefield.Spawn(game, UnitSpec.WorkerId, FactionSpec.BlueId, 6.5f, 3.5f),
                Battlefield.Spawn(game, UnitSpec.WorkerId, FactionSpec.BlueId, 6.5f, 5.5f),
            };

            // 地面に置き場が無いので、作業員は採りに行けない。
            Run(game, ai, 40);

            Assert.That(ai.Attacking, Is.True);
            Assert.That(workers.Select(unit => unit.CurrentOrder?.KindId), Is.All.EqualTo(BattleOrders.AttackMoveId));
            Assert.That(workers.Select(unit => unit.Position.X), Is.All.GreaterThan(10f), "the workers marched toward the red start");
        }

        [Test]
        public void ABuildOrderTheEconomyCannotBuildIsRefused()
        {
            var economy = new RtsEconomy(Content.Default, new RtsEconomySpec(buildings: new[]
            {
                new BuildingEconomySpec(BuildingSpec.HeadquartersId, produces: new[] { UnitSpec.WorkerId }, population: 10, dropOff: true),
            }));

            var e = Assert.Throws<ArgumentException>(() => new EnemyAi(FactionSpec.BlueId, new AiDifficultySpec("x"), new Battle(), economy));
            Assert.That(e.Message, Does.Contain("buildOrder[0]"));
        }

        [Test]
        public void AnAiServesOneGame()
        {
            var battle = new Battle();
            var ai = new EnemyAi(FactionSpec.BlueId, Watchful(attackArmySize: 99, defendRadius: 8f), battle);
            NewField(battle, ai).Step();

            Assert.Throws<InvalidOperationException>(() => ai.Advance(NewField(new Battle())));
        }

        private static AiDifficultySpec Watchful(int attackArmySize, float defendRadius, float retreatHealth = 0f, float reactionSeconds = 0.25f)
        {
            return new AiDifficultySpec(
                "test",
                reactionSeconds: reactionSeconds,
                buildOrder: Array.Empty<string>(),
                unitMix: Array.Empty<AiMixSpec>(),
                scoutUnitId: string.Empty,
                attackArmySize: attackArmySize,
                attackIntervalSeconds: 0f,
                retreatHealth: retreatHealth,
                defendRadius: defendRadius);
        }

        private static Game NewField(Battle battle, params IMatchSystem[] more)
        {
            var systems = new List<IMatchSystem> { battle };
            systems.AddRange(more);
            return new Game(FieldContent(), new MatchSetup(orders: battle.Register(new OrderKinds()), systems: systems));
        }

        // 置き場の無い 40x9 の地面。
        private static Content FieldContent()
        {
            var map = new MapSpec(
                "field",
                null,
                Battlefield.Rows(40, 9),
                null,
                Array.Empty<SiteSpec>(),
                new[]
                {
                    new StartSpec(FactionSpec.BlueId, new[] { new PlacementSpec(BuildingSpec.HeadquartersId, _blueBase) }, null),
                    new StartSpec(FactionSpec.RedId, new[] { new PlacementSpec(BuildingSpec.HeadquartersId, _redBase) }, null),
                },
                Array.Empty<LandmarkSpec>());
            return new Content(
                RulesSpec.Default, FactionSpec.Defaults, TerrainSpec.Defaults, ResourceSpec.Defaults, UnitSpec.Defaults, BuildingSpec.Defaults, new[] { map });
        }

        private static Game NewMatch(Battle battle, RtsEconomy economy, params IMatchSystem[] ais)
        {
            return NewMatch(battle, economy, 0, ais);
        }

        private static Game NewMatch(Battle battle, RtsEconomy economy, int seed, params IMatchSystem[] ais)
        {
            var systems = new List<IMatchSystem> { battle, economy };
            systems.AddRange(ais);
            var orders = economy.RegisterOrders(battle.Register(new OrderKinds()));
            return new Game(Content.Default, new MatchSetup(seed: seed, orders: orders, systems: systems));
        }

        // 青に難しい AI、赤にやさしい AI を置いた、既定のマップの試合。
        private static (Game Game, EnemyAi Blue, EnemyAi Red) AiMatch(int seed)
        {
            var battle = new Battle();
            var economy = new RtsEconomy(Content.Default);
            var blue = new EnemyAi(FactionSpec.BlueId, AiSpec.Default.Find(AiSpec.HardId), battle, economy);
            var red = new EnemyAi(FactionSpec.RedId, AiSpec.Default.Find(AiSpec.EasyId), battle, economy);
            return (NewMatch(battle, economy, seed, blue, red), blue, red);
        }

        private static string PlayAiMatch()
        {
            var (game, _, _) = AiMatch(seed: 7);
            for (var i = 0; i < 3000; i++)
            {
                game.Step();
            }

            return string.Join(
                "\n",
                game.Units.Select(unit => unit.Id + " " + unit.TypeId + " " + unit.Health + " "
                    + unit.Position.X.ToString("R", CultureInfo.InvariantCulture) + " " + unit.Position.Y.ToString("R", CultureInfo.InvariantCulture))
                .Concat(game.Buildings.Select(building => building.Id + " " + building.TypeId + " " + building.Health))
                .Concat(game.Factions.Select(faction => faction.Id + " " + faction.StockOf(ResourceSpec.OreId))));
        }

        // ticks 刻み進め、その間に AI が出した命令を返す。
        private static List<Command> Run(Game game, EnemyAi ai, int ticks)
        {
            var commands = new List<Command>();
            for (var i = 0; i < ticks; i++)
            {
                game.Step();
                foreach (var command in ai.Commands)
                {
                    if (!commands.Contains(command))
                    {
                        commands.Add(command);
                    }
                }
            }

            return commands;
        }

        private static bool Aims(Command command, int entityId, Vector2 position)
        {
            var target = command.Order.Target;
            return (target.Kind == OrderTargetKind.Entity && target.EntityId == entityId)
                || (target.Kind == OrderTargetKind.Point && Vector2.Distance(target.Point, position) < 3f);
        }
    }
}
