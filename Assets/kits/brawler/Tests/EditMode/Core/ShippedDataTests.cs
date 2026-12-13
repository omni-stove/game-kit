using System.Collections.Generic;
using GameKit.Core;
using NUnit.Framework;

namespace Brawler.Core.Tests
{
    // キットの Resources/Brawler の JSON が読めて、コードの既定値と同じ中身かを確かめる。既定値はコードにだけ置き、JSON はその写しとして
    // ゲームが書き換える元にするので、両者がずれると「JSON を消したら動きが変わる」ことになるため。
    public sealed class ShippedDataTests
    {
        private const string _tuningFile = "tuning.json";
        private const string _movesFile = "moves.json";
        private const string _enemiesFile = "enemies.json";
        private const string _stagesFile = "stages.json";
        private const string _viewFile = "view.json";
        private const string _inputFile = "input.json";

        [Test]
        public void TheShippedEnemiesMatchTheBuiltInEnemies()
        {
            var enemies = EnemyJson.Parse(Fights.ShippedText(_enemiesFile), _enemiesFile);
            var expected = EnemyCatalog.Default;

            Assert.That(enemies.Attackers, Is.EqualTo(expected.Attackers));
            Assert.That(enemies.WaitDistance, Is.EqualTo(expected.WaitDistance));
            Assert.That(enemies.SeparationRadius, Is.EqualTo(expected.SeparationRadius));
            Assert.That(enemies.SeparationStrength, Is.EqualTo(expected.SeparationStrength));
            Assert.That(enemies.Enemies, Has.Count.EqualTo(expected.Enemies.Count));
            for (var i = 0; i < expected.Enemies.Count; i++)
            {
                var want = expected.Enemies[i];
                var enemy = enemies.Enemies[i];
                Assert.That(enemy.Id, Is.EqualTo(want.Id));
                Assert.That(enemy.Health, Is.EqualTo(want.Health), want.Id);
                Assert.That(enemy.Attack, Is.EqualTo(want.Attack), want.Id);
                Assert.That(enemy.SpeedScale, Is.EqualTo(want.SpeedScale), want.Id);
                Assert.That(enemy.Grabbable, Is.EqualTo(want.Grabbable), want.Id);
                Assert.That(enemy.Score, Is.EqualTo(want.Score), want.Id);
                Assert.That(enemy.AttackInterval, Is.EqualTo(want.AttackInterval), want.Id);
                Assert.That(enemy.NameKey, Is.EqualTo(want.NameKey), want.Id);
            }
        }

        [Test]
        public void TheShippedStagesMatchTheBuiltInStages()
        {
            var stages = StageJson.Parse(Fights.ShippedText(_stagesFile), _stagesFile);
            var expected = StageCatalog.Default;

            Assert.That(stages.Lives, Is.EqualTo(expected.Lives));
            Assert.That(stages.Items, Has.Count.EqualTo(expected.Items.Count));
            for (var i = 0; i < expected.Items.Count; i++)
            {
                Assert.That(stages.Items[i].Id, Is.EqualTo(expected.Items[i].Id));
                Assert.That(stages.Items[i].Heal, Is.EqualTo(expected.Items[i].Heal), expected.Items[i].Id);
                Assert.That(stages.Items[i].Score, Is.EqualTo(expected.Items[i].Score), expected.Items[i].Id);
                Assert.That(stages.Items[i].NameKey, Is.EqualTo(expected.Items[i].NameKey), expected.Items[i].Id);
            }

            Assert.That(stages.Stages, Has.Count.EqualTo(expected.Stages.Count));
            for (var s = 0; s < expected.Stages.Count; s++)
            {
                var want = expected.Stages[s];
                var stage = stages.Stages[s];
                Assert.That(stage.Id, Is.EqualTo(want.Id));
                Assert.That(stage.NameKey, Is.EqualTo(want.NameKey), want.Id);
                Assert.That(stage.Left, Is.EqualTo(want.Left), want.Id);
                Assert.That(stage.PlayerX, Is.EqualTo(want.PlayerX), want.Id);
                Assert.That(stage.PlayerZ, Is.EqualTo(want.PlayerZ), want.Id);
                Assert.That(stage.Sections, Has.Count.EqualTo(want.Sections.Count), want.Id);
                for (var c = 0; c < want.Sections.Count; c++)
                {
                    AssertSameSection(stage.Sections[c], want.Sections[c]);
                }
            }
        }

        [Test]
        public void TheShippedFilesFitTogether()
        {
            var problems = new List<string>();

            var content = ContentJson.Read(
                new ContentSource(Fights.ShippedText(_tuningFile), _tuningFile),
                new ContentSource(Fights.ShippedText(_movesFile), _movesFile),
                new ContentSource(Fights.ShippedText(_enemiesFile), _enemiesFile),
                new ContentSource(Fights.ShippedText(_stagesFile), _stagesFile),
                problems);

            Assert.That(problems, Is.Empty);
            Assert.That(content, Is.Not.SameAs(Content.Default));
        }

        [Test]
        public void TheShippedTuningMatchesTheDefaults()
        {
            var tuning = TuningJson.Parse(Fights.ShippedText(_tuningFile), _tuningFile);
            var expected = Tuning.Default;

            Assert.That(tuning.StepsPerSecond, Is.EqualTo(expected.StepsPerSecond));
            Assert.That(tuning.WalkSpeed, Is.EqualTo(expected.WalkSpeed));
            Assert.That(tuning.DepthSpeed, Is.EqualTo(expected.DepthSpeed));
            Assert.That(tuning.RunSpeed, Is.EqualTo(expected.RunSpeed));
            Assert.That(tuning.JumpHeight, Is.EqualTo(expected.JumpHeight));
            Assert.That(tuning.JumpApexSeconds, Is.EqualTo(expected.JumpApexSeconds));
            Assert.That(tuning.GrabRange, Is.EqualTo(expected.GrabRange));
            Assert.That(tuning.LaneDepth, Is.EqualTo(expected.LaneDepth));
            Assert.That(tuning.HitDepth, Is.EqualTo(expected.HitDepth));
            Assert.That(tuning.BodyWidth, Is.EqualTo(expected.BodyWidth));
            Assert.That(tuning.BodyHeight, Is.EqualTo(expected.BodyHeight));
            Assert.That(tuning.MaxHealth, Is.EqualTo(expected.MaxHealth));
            Assert.That(tuning.DownFrames, Is.EqualTo(expected.DownFrames));
            Assert.That(tuning.GetUpFrames, Is.EqualTo(expected.GetUpFrames));
            Assert.That(tuning.MaxStepsPerFrame, Is.EqualTo(expected.MaxStepsPerFrame));
        }

        [Test]
        public void TheShippedMovesMatchTheBuiltInMoves()
        {
            var moves = MoveJson.Parse(Fights.ShippedText(_movesFile), _movesFile);
            var expected = MoveCatalog.Default;

            Assert.That(Ids(moves.Moves), Is.EqualTo(Ids(expected.Moves)));
            Assert.That(moves.Light.Id, Is.EqualTo(expected.Light.Id));
            Assert.That(moves.JumpAttack.Id, Is.EqualTo(expected.JumpAttack.Id));
            Assert.That(moves.DashAttack.Id, Is.EqualTo(expected.DashAttack.Id));
            Assert.That(moves.Grab.Id, Is.EqualTo(expected.Grab.Id));
            Assert.That(moves.Special.Id, Is.EqualTo(expected.Special.Id));
            foreach (var want in expected.Moves)
            {
                var move = moves.Find(want.Id);
                Assert.That(move.Startup, Is.EqualTo(want.Startup), want.Id);
                Assert.That(move.Active, Is.EqualTo(want.Active), want.Id);
                Assert.That(move.Recovery, Is.EqualTo(want.Recovery), want.Id);
                Assert.That(move.BoxX, Is.EqualTo(want.BoxX), want.Id);
                Assert.That(move.BoxY, Is.EqualTo(want.BoxY), want.Id);
                Assert.That(move.BoxWidth, Is.EqualTo(want.BoxWidth), want.Id);
                Assert.That(move.BoxHeight, Is.EqualTo(want.BoxHeight), want.Id);
                Assert.That(move.Damage, Is.EqualTo(want.Damage), want.Id);
                Assert.That(move.Hitstun, Is.EqualTo(want.Hitstun), want.Id);
                Assert.That(move.Knockback, Is.EqualTo(want.Knockback), want.Id);
                Assert.That(move.Launch, Is.EqualTo(want.Launch), want.Id);
                Assert.That(move.Knockdown, Is.EqualTo(want.Knockdown), want.Id);
                Assert.That(move.HitStop, Is.EqualTo(want.HitStop), want.Id);
                Assert.That(move.Next, Is.EqualTo(want.Next), want.Id);
                Assert.That(move.HealthCost, Is.EqualTo(want.HealthCost), want.Id);
                Assert.That(move.Advance, Is.EqualTo(want.Advance), want.Id);
                Assert.That(move.Invincible, Is.EqualTo(want.Invincible), want.Id);
                Assert.That(move.Grab, Is.EqualTo(want.Grab), want.Id);
            }
        }

        [Test]
        public void EveryShippedMoveStopsWithAKnownHitStopStrength()
        {
            var moves = MoveJson.Parse(Fights.ShippedText(_movesFile), _movesFile);

            foreach (var move in moves.Moves)
            {
                Assert.That(HitStopSpec.Default.Find(move.HitStop), Is.Not.Null, move.Id);
            }
        }

        // 段の数も、どの段で倒れるかも moves.json から読むので、弱攻撃の段を増やしたり減らしたりするとこのテストは落ちる。
        [Test]
        public void TheThirdStageOfTheShippedJabChainKnocksTheEnemyDown()
        {
            var tuning = TuningJson.Parse(Fights.ShippedText(_tuningFile), _tuningFile);
            var moves = MoveJson.Parse(Fights.ShippedText(_movesFile), _movesFile);
            var chain = moves.ChainFrom(moves.Light);
            Assert.That(chain, Has.Count.EqualTo(3));

            var brawl = Fights.Make(SlowMotion.Off, tuning, moves);
            brawl.Add(Fights.Players, 0f, 1f, 1);
            var enemy = brawl.Add(Fights.Enemies, 0.8f, 1f, -1);
            var events = new List<BrawlEvent>();
            for (var i = 0; i < 300 && Fights.Of(events, BrawlEventKind.Down).Count == 0; i++)
            {
                brawl.Step(new[] { Fights.Attack, InputFrame.None }, events);
            }

            var hits = Fights.Of(events, BrawlEventKind.Hit);
            Assert.That(hits.ConvertAll(h => h.MoveId), Is.EqualTo(Ids(chain)));
            Assert.That(chain[2].Knockdown, Is.True);
            Assert.That(chain[0].Knockdown || chain[1].Knockdown, Is.False);

            var down = events.FindIndex(e => e.Kind == BrawlEventKind.Down);
            Assert.That(down, Is.GreaterThan(events.FindLastIndex(e => e.Kind == BrawlEventKind.Hit)));
            Assert.That(events[down].Target, Is.EqualTo(enemy));
            Assert.That(brawl.Fighters[enemy].State, Is.EqualTo(FighterState.Down));
            Assert.That(brawl.Fighters[enemy].Health, Is.EqualTo(tuning.MaxHealth - chain[0].Damage - chain[1].Damage - chain[2].Damage));
        }

        [Test]
        public void TheShippedViewMatchesTheBuiltInView()
        {
            var view = ViewJson.Parse(Fights.ShippedText(_viewFile), _viewFile);
            var expected = ViewSpec.Default;

            Assert.That(view.CameraHeight, Is.EqualTo(expected.CameraHeight));
            Assert.That(view.CameraDistance, Is.EqualTo(expected.CameraDistance));
            Assert.That(view.LookHeight, Is.EqualTo(expected.LookHeight));
            Assert.That(view.FieldOfView, Is.EqualTo(expected.FieldOfView));
            Assert.That(view.FollowSharpness, Is.EqualTo(expected.FollowSharpness));
            Assert.That(view.HitPulse, Is.EqualTo(expected.HitPulse));
            Assert.That(view.SpecialPulse, Is.EqualTo(expected.SpecialPulse));
            Assert.That(view.NearClip, Is.EqualTo(expected.NearClip));
            Assert.That(view.FarClip, Is.EqualTo(expected.FarClip));
            Assert.That(view.DownTilt, Is.EqualTo(expected.DownTilt));
            Assert.That(view.LaunchedTilt, Is.EqualTo(expected.LaunchedTilt));
            Assert.That(view.GroundThickness, Is.EqualTo(expected.GroundThickness));
            Assert.That(view.GroundFront, Is.EqualTo(expected.GroundFront));
            Assert.That(view.BackdropGap, Is.EqualTo(expected.BackdropGap));
            Assert.That(view.BackdropHeight, Is.EqualTo(expected.BackdropHeight));
            Assert.That(view.PropSize, Is.EqualTo(expected.PropSize));
            Assert.That(view.PickupSize, Is.EqualTo(expected.PickupSize));
            Assert.That(view.HealthBar.Facing, Is.EqualTo(expected.HealthBar.Facing));
            Assert.That(view.Flipbook.FallbackClipId, Is.EqualTo(expected.Flipbook.FallbackClipId));
            Assert.That(view.Flipbook.States, Has.Count.EqualTo(expected.Flipbook.States.Count));
            for (var i = 0; i < expected.Flipbook.States.Count; i++)
            {
                Assert.That(view.Flipbook.States[i].StateKey, Is.EqualTo(expected.Flipbook.States[i].StateKey));
                Assert.That(view.Flipbook.States[i].ClipId, Is.EqualTo(expected.Flipbook.States[i].ClipId));
            }
        }

        [Test]
        public void TheShippedInputHasAnActionForEveryInput()
        {
            var root = new JsonParser(Fights.ShippedText(_inputFile)).ParseDocument();
            var map = Member(root, "maps").Elements.Find(m => Text(m, "name") == InputActions.MapName);
            Assert.That(map, Is.Not.Null, "the input has a '" + InputActions.MapName + "' map");

            var actions = Member(map, "actions").Elements.ConvertAll(a => Text(a, "name"));
            Assert.That(actions, Is.EquivalentTo(InputActions.All));

            var bindings = Member(map, "bindings").Elements;
            foreach (var action in InputActions.All)
            {
                Assert.That(bindings.Exists(b => Bound(b, action, "<Keyboard>")), Is.True, action + " on the keyboard");
                Assert.That(bindings.Exists(b => Bound(b, action, "<Gamepad>")), Is.True, action + " on a gamepad");
            }
        }

        private static bool Bound(JsonNode binding, string action, string device)
        {
            var path = Text(binding, "path");
            return Text(binding, "action") == action && path != null && path.StartsWith(device, System.StringComparison.Ordinal);
        }

        private static JsonNode Member(JsonNode node, string name)
        {
            return node.Members.Find(m => m.Key == name).Value;
        }

        private static string Text(JsonNode node, string name)
        {
            var member = Member(node, name);
            return member == null || member.Kind != JsonNodeKind.String ? null : member.Text;
        }

        private static void AssertSameSection(SectionSpec section, SectionSpec want)
        {
            Assert.That(section.Id, Is.EqualTo(want.Id));
            Assert.That(section.Right, Is.EqualTo(want.Right), want.Id);
            Assert.That(section.Waves, Has.Count.EqualTo(want.Waves.Count), want.Id);
            for (var w = 0; w < want.Waves.Count; w++)
            {
                var spawns = section.Waves[w].Enemies;
                var wanted = want.Waves[w].Enemies;
                Assert.That(spawns, Has.Count.EqualTo(wanted.Count), want.Id);
                for (var e = 0; e < wanted.Count; e++)
                {
                    Assert.That(spawns[e].Enemy, Is.EqualTo(wanted[e].Enemy), want.Id);
                    Assert.That(spawns[e].X, Is.EqualTo(wanted[e].X), want.Id);
                    Assert.That(spawns[e].Z, Is.EqualTo(wanted[e].Z), want.Id);
                    Assert.That(spawns[e].Boss, Is.EqualTo(wanted[e].Boss), want.Id);
                }
            }

            Assert.That(section.Props, Has.Count.EqualTo(want.Props.Count), want.Id);
            for (var p = 0; p < want.Props.Count; p++)
            {
                Assert.That(section.Props[p].X, Is.EqualTo(want.Props[p].X), want.Id);
                Assert.That(section.Props[p].Z, Is.EqualTo(want.Props[p].Z), want.Id);
                Assert.That(section.Props[p].Health, Is.EqualTo(want.Props[p].Health), want.Id);
                Assert.That(section.Props[p].Drop, Is.EqualTo(want.Props[p].Drop), want.Id);
            }
        }

        private static List<string> Ids(IEnumerable<MoveSpec> moves)
        {
            var ids = new List<string>();
            foreach (var move in moves)
            {
                ids.Add(move.Id);
            }

            return ids;
        }
    }
}
