using System;
using System.Collections.Generic;
using System.Linq;
using GameKit.Samples.Arena.Core;
using GameKit.Samples.Arena.Runtime;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;
using TournamentOutcome = GameKit.Core.TournamentOutcome;
using TournamentProgress = GameKit.Core.TournamentProgress;
using TournamentResult = GameKit.Core.TournamentResult;
using TournamentRound = GameKit.Core.TournamentRound;

namespace GameKit.Samples.Arena.Tests
{
    // 差し替えの欄はインスペクタで入れるものなので、テストでも SerializedObject から入れる。
    public sealed class BootstrapTests
    {
        private const string OneStage = "{ \"stages\": [ { \"id\": \"stage.small\", \"nameKey\": \"game.stage.small\", \"width\": 20, \"depth\": 20, "
            + "\"spawns\": [[0, -5], [0, 5]] } ] }";

        private const string OneRobot = "{ \"robots\": [ { \"id\": \"robot.only\", \"nameKey\": \"game.robot.only\", \"loadout\": { "
            + "\"frame\": \"frame.sturdy\", \"legs\": \"legs.spring\", \"gun\": \"gun.needle\", \"bomb\": \"bomb.lob\", \"pod\": \"pod.drifter\" } } ] }";

        private readonly List<Object> _made = new List<Object>();
        private Bootstrap _bootstrap;
        private ArenaStage _stage;

        [SetUp]
        public void SetUp()
        {
            ArenaSignals.ResetAll();

            // Edit Mode では AddComponent で Awake が走らないので、読み込みも音の用意もここでは起きない。
            _bootstrap = new GameObject("ArenaBootstrapTest").AddComponent<Bootstrap>();
            _made.Add(_bootstrap.gameObject);
        }

        [TearDown]
        public void TearDown()
        {
            if (_stage != null)
            {
                Object.DestroyImmediate(_stage.gameObject);
            }

            if (_bootstrap != null && _bootstrap.Stage != null)
            {
                Object.DestroyImmediate(_bootstrap.Stage.gameObject);
            }

            foreach (var made in _made)
            {
                if (made != null)
                {
                    Object.DestroyImmediate(made);
                }
            }

            _made.Clear();
            ArenaSignals.ResetAll();
        }

        [Test]
        public void WithNoReferenceSetTheContentIsTheKitJsonInResources()
        {
            var problems = new List<string>();

            var content = _bootstrap.ReadContent(problems);

            Assert.That(problems, Is.Empty);
            Assert.That(content, Is.Not.SameAs(Content.Default), "the Resources files were found and read");
            Assert.That(content.Spec.Gravity, Is.EqualTo(Spec.DefaultGravity));
            Assert.That(content.Robots.Contains(RobotCatalog.SwiftId), Is.True);
            Assert.That(content.HasStage(StageSpec.PillarsId), Is.True);
        }

        [Test]
        public void ASetTuningIsReadInsteadOfResources()
        {
            Set("_tuning", Text("custom-tuning", "{ \"cameraDistance\": 11, \"cameraHeight\": 5 }"));
            var problems = new List<string>();

            var content = _bootstrap.ReadContent(problems);

            Assert.That(problems, Is.Empty);
            Assert.That(content.Spec.CameraDistance, Is.EqualTo(11f));
            Assert.That(content.Spec.CameraHeight, Is.EqualTo(5f));
            Assert.That(content.HasStage(StageSpec.PillarsId), Is.True, "the stages still come from Resources");
        }

        [Test]
        public void SetStagesAreReadInsteadOfResources()
        {
            Set("_stages", Text("custom-stages", OneStage));
            var problems = new List<string>();

            var content = _bootstrap.ReadContent(problems);

            Assert.That(problems, Is.Empty);
            Assert.That(content.Stages, Has.Count.EqualTo(1));
            Assert.That(content.Stages[0].Id, Is.EqualTo("stage.small"));
        }

        [TestCase("_tuning")]
        [TestCase("_parts")]
        [TestCase("_robots")]
        [TestCase("_stages")]
        [TestCase("_behaviors")]
        public void ASetReferenceThatCannotBeReadIsReportedWithoutLookingInResources(string field)
        {
            Set(field, Text("broken" + field, "{ not json"));
            var problems = new List<string>();

            _bootstrap.ReadContent(problems);

            Assert.That(problems, Has.Count.EqualTo(1), "only the set file is rejected");
            Assert.That(problems[0], Does.StartWith(Log.Tag));
            Assert.That(problems[0], Does.Not.Contain("Resources/"));
        }

        [Test]
        public void ANewBootstrapHasNoFilesSetAndPicksTheKitMatch()
        {
            var files = _bootstrap.Files;

            Assert.That(files.Names, Is.EqualTo(ResourcePaths.DataFiles));
            Assert.That(ResourcePaths.DataFiles.Select(name => files[name]), Has.All.Null);
            Assert.That(_bootstrap.FirstRobotId, Is.EqualTo(RobotCatalog.BastionId));
            Assert.That(_bootstrap.Opponent, Is.InstanceOf<BrainOpponent>(), "a brain drives the opponent by default");
            Assert.That(((BrainOpponent)_bootstrap.Opponent).Seed, Is.EqualTo(_bootstrap.OpponentSeed));
            Assert.That(_bootstrap.Phase, Is.EqualTo(ArenaPhase.Loadout));
            Assert.That(_bootstrap.Career, Is.Null);
            Assert.That(_bootstrap.IsReady, Is.False, "nothing is read before Awake");
        }

        [Test]
        public void WithNoReferenceSetTheTournamentAndTheStarterAreTheKitJsonInResources()
        {
            var problems = new List<string>();
            var content = _bootstrap.ReadContent(problems);

            var tournament = _bootstrap.ReadTournament(content, problems);
            var starter = _bootstrap.ReadStarter(content, problems);

            Assert.That(problems, Is.Empty);
            Assert.That(tournament.Rounds, Has.Count.EqualTo(2));
            Assert.That(tournament.Rounds[0].RewardItemId, Is.EqualTo(Armory.GlideLegsId));
            Assert.That(starter.SameAs(Holdings.Starter), Is.True);
        }

        [TestCase("_tournament")]
        [TestCase("_starter")]
        public void ASetTournamentOrStarterThatCannotBeReadIsReportedAndTheBuiltInIsUsed(string field)
        {
            Set(field, Text("broken" + field, "{ not json"));
            var problems = new List<string>();
            var content = _bootstrap.ReadContent(problems);

            var career = _bootstrap.LoadCareer(content, null, problems);

            Assert.That(problems, Has.Count.EqualTo(1), "only the set file is rejected");
            Assert.That(problems[0], Does.StartWith(Log.Tag));
            Assert.That(problems[0], Does.Not.Contain("Resources/"));
            Assert.That(career.Tournament.Rounds, Has.Count.EqualTo(ArenaTournament.Default.Rounds.Count));
            Assert.That(career.Owned.SameAs(Holdings.Starter), Is.True);
        }

        [Test]
        public void OpeningShowsTheLoadoutOfTheOwnedParts()
        {
            var content = Content.Default;
            var career = new Career(content, ArenaTournament.Default, Holdings.Starter);

            _bootstrap.Open(content, career);

            Assert.That(_bootstrap.Phase, Is.EqualTo(ArenaPhase.Loadout));
            Assert.That(_bootstrap.Content, Is.SameAs(content));
            Assert.That(_bootstrap.Career, Is.SameAs(career));
            Assert.That(ArenaSignals.Loadout.Value, Is.SameAs(career), "the career is shown to be re-equipped");
            Assert.That(career.Owned.SameAs(Holdings.Starter), Is.True);
            Assert.That(_bootstrap.Game, Is.Null, "no match is played before the loadout is confirmed");
            Assert.Throws<ArgumentException>(() => _bootstrap.Open(_bootstrap.ReadContent(new List<string>()), career), "the career belongs to other content");
            Assert.Throws<ArgumentNullException>(() => _bootstrap.Open(content, null));
        }

        [Test]
        public void ConfirmingTheLoadoutOnTheScreenStartsTheNextRoundWithTheChosenParts()
        {
            var storage = new MemoryStorage();
            var problems = new List<string>();
            var content = _bootstrap.ReadContent(problems);
            _bootstrap.Open(content, _bootstrap.LoadCareer(content, storage, problems));
            Assert.That(problems, Is.Empty);
            var screen = new GameObject("ArenaLoadoutTest").AddComponent<LoadoutScreen>();
            _made.Add(screen.gameObject);
            screen.Attach();
            Game started = null;
            _bootstrap.GameStarted += game => started = game;

            Assert.That(screen.Career, Is.SameAs(_bootstrap.Career));
            Assert.That(screen.Cycle(1), Is.True, "the frame slot is chosen first and the nimble frame is owned");
            Assert.That(screen.Confirm(), Is.True);

            Assert.That(_bootstrap.Phase, Is.EqualTo(ArenaPhase.Match));
            Assert.That(started, Is.SameAs(_bootstrap.Game));
            Assert.That(screen.IsVisible, Is.False, "the screen closes for the match");
            Assert.That(_bootstrap.Game.State, Is.EqualTo(GameKit.Core.GameModeState.Playing));
            Assert.That(_bootstrap.Game.First().Health.Max, Is.EqualTo(500), "the nimble frame takes 100 from the 600 of the base stats");
            Assert.That(_bootstrap.Game.RobotSpecOf(DuelSeats.FirstId).Id, Is.EqualTo(RobotCatalog.BastionId), "the robot id only picks the look");
            Assert.That(_bootstrap.Game.RobotSpecOf(DuelSeats.SecondId).Id, Is.EqualTo(RobotCatalog.BastionId), "the first round of tournament.json");
            Assert.That(_bootstrap.Game.Stage.Spec.Id, Is.EqualTo(StageSpec.OpenId));
            Assert.That(_bootstrap.Stage.Fits(_bootstrap.Game), Is.True);
            Assert.That(ArenaSignals.LocalRobot.HasValue, Is.True);
            Assert.That(ArenaSignals.LocalRobot.Value.MaxHealth, Is.EqualTo(500));
            Assert.That(HoldingsJson.TryLoad(PartsSaves(storage, content), content.Armory, out var saved), Is.True, "the confirmed loadout is saved");
            Assert.That(saved.ItemIn(Armory.FrameSlotId), Is.EqualTo(Armory.NimbleFrameId));
            screen.Detach();
        }

        [Test]
        public void WinningARoundAddsItsRewardToTheLoadoutAndSavesIt()
        {
            var storage = new MemoryStorage();
            var problems = new List<string>();
            var content = _bootstrap.ReadContent(problems);
            _bootstrap.Open(content, _bootstrap.LoadCareer(content, storage, problems));
            TournamentResult decided = null;
            _bootstrap.RoundDecided += result => decided = result;
            Assert.That(_bootstrap.Career.Owned.ChoicesIn(content.Armory, Armory.LegsSlotId), Has.Count.EqualTo(1));

            _bootstrap.StartMatch();
            Defeat(_bootstrap.Game, DuelSeats.SecondId);

            Assert.That(_bootstrap.Phase, Is.EqualTo(ArenaPhase.Result));
            Assert.That(decided, Is.Not.Null);
            Assert.That(decided.Outcome, Is.EqualTo(TournamentOutcome.Advanced));
            Assert.That(decided.RewardItemId, Is.EqualTo(Armory.GlideLegsId));
            Assert.That(decided.RewardIsNew, Is.True);
            Assert.That(_bootstrap.Career.Progress.Cleared, Is.EqualTo(1));
            Assert.That(_bootstrap.Career.Inventory.CountOf(Armory.GlideLegsId), Is.EqualTo(1), "the reward goes into the inventory");
            Assert.That(storage.Files.ContainsKey(HoldingsJson.DefaultSlot), Is.True);
            Assert.That(storage.Files.ContainsKey(ArenaTournamentJson.DefaultSlot), Is.True);
            Assert.That(HoldingsJson.TryLoad(PartsSaves(storage, content), content.Armory, out var saved), Is.True);
            Assert.That(saved.Owns(Armory.GlideLegsId), Is.True, "the reward is saved with the owned parts");

            _bootstrap.ShowLoadout();

            Assert.That(_bootstrap.Phase, Is.EqualTo(ArenaPhase.Loadout));
            Assert.That(ArenaSignals.Loadout.Value, Is.SameAs(_bootstrap.Career));
            Assert.That(ArenaSignals.LocalRobot.HasValue, Is.False, "the robot is cleared once the match is left");
            Assert.That(_bootstrap.Career.Owned.ChoicesIn(content.Armory, Armory.LegsSlotId), Has.Count.EqualTo(2), "the reward can be chosen");
            Assert.That(content.Armory.Equipment.FindItem(Armory.GlideLegsId).Fits(Armory.LegsSlotId), Is.True);
        }

        [Test]
        public void ANewBootstrapOnTheSameSavesGoesOnFromTheNextRoundWithTheReward()
        {
            var storage = new MemoryStorage();
            var problems = new List<string>();
            var content = _bootstrap.ReadContent(problems);
            _bootstrap.Open(content, _bootstrap.LoadCareer(content, storage, problems));
            _bootstrap.StartMatch();
            Defeat(_bootstrap.Game, DuelSeats.SecondId);

            var again = new GameObject("ArenaBootstrapAgain").AddComponent<Bootstrap>();
            _made.Add(again.gameObject);
            var career = again.LoadCareer(again.ReadContent(problems), storage, problems);

            Assert.That(problems, Is.Empty);
            Assert.That(career.Progress.Cleared, Is.EqualTo(1));
            Assert.That(career.NextRound.OpponentIds[0], Is.EqualTo(RobotCatalog.SwiftId));
            Assert.That(career.NextRound.StageId, Is.EqualTo(StageSpec.PillarsId));
            Assert.That(career.Owned.Owns(Armory.GlideLegsId), Is.True);
        }

        [Test]
        public void LosingARoundKeepsTheSameOpponent()
        {
            var problems = new List<string>();
            var content = _bootstrap.ReadContent(problems);
            _bootstrap.Open(content, _bootstrap.LoadCareer(content, new MemoryStorage(), problems));
            TournamentResult decided = null;
            _bootstrap.RoundDecided += result => decided = result;

            _bootstrap.StartMatch();
            Defeat(_bootstrap.Game, DuelSeats.FirstId);

            Assert.That(decided.Outcome, Is.EqualTo(TournamentOutcome.Retry));
            Assert.That(decided.RewardItemId, Is.Empty);
            Assert.That(_bootstrap.Career.Progress.Cleared, Is.Zero);
            Assert.That(_bootstrap.Career.Owned.Owns(Armory.GlideLegsId), Is.False);
        }

        [Test]
        public void WinningTheLastRoundIsTheChampionshipAndTheNextMatchStartsOver()
        {
            var content = Content.Default;
            var tournament = ArenaTournament.Default;
            _bootstrap.Open(content, new Career(content, tournament, Holdings.Starter, new TournamentProgress(tournament, tournament.Rounds.Count - 1)));
            TournamentResult decided = null;
            _bootstrap.RoundDecided += result => decided = result;

            _bootstrap.StartMatch();
            Assert.That(_bootstrap.Game.Stage.Spec.Id, Is.EqualTo(StageSpec.CrossfireId), "the last round is the two on two");
            Assert.That(_bootstrap.Game.Robots, Has.Count.EqualTo(4));
            Assert.That(_bootstrap.Stage.Fits(_bootstrap.Game), Is.True, "the stage is built with a robot for each entrant");
            Assert.That(_bootstrap.LocalRobotId, Is.EqualTo(Career.PlayerRobotId));
            Defeat(_bootstrap.Game, 2, 3);

            Assert.That(decided.Outcome, Is.EqualTo(TournamentOutcome.Champion));
            Assert.That(_bootstrap.Career.Progress.IsChampion, Is.True);

            _bootstrap.ShowLoadout();
            _bootstrap.StartMatch();

            Assert.That(_bootstrap.Career.Progress.Cleared, Is.Zero);
            Assert.That(_bootstrap.Game.Robots, Has.Count.EqualTo(2));
            Assert.That(_bootstrap.Game.RobotSpecOf(DuelSeats.SecondId).Id, Is.EqualTo(tournament.Rounds[0].OpponentIds[0]));
            Assert.That(_bootstrap.Game.Stage.Spec.Id, Is.EqualTo(tournament.Rounds[0].StageId), "the stage is rebuilt for the round");
            Assert.That(_bootstrap.Stage.Fits(_bootstrap.Game), Is.True);
        }

        [Test]
        public void EachMatchIsFramedByTheCoreRigWithTheTuningOfTheContent()
        {
            var camera = new GameObject("ArenaCameraTest").AddComponent<Camera>();
            _made.Add(camera.gameObject);
            _bootstrap.Wire(null, camera);
            var content = Content.Default;
            var tight = new Content(new Spec(cameraFitMargin: 0.3f), content.Armory, content.Robots, content.Stages, content.Behaviors);
            var tournament = ArenaTournament.Default;
            _bootstrap.Open(tight, new Career(tight, tournament, Holdings.Starter, new TournamentProgress(tournament, tournament.Rounds.Count - 1)));
            Assert.That(_bootstrap.Rig, Is.Null, "no rig before a match");

            _bootstrap.StartMatch();

            var rig = _bootstrap.Rig;
            Assert.That(rig, Is.Not.Null);
            Assert.That(rig.gameObject, Is.SameAs(camera.gameObject));
            Assert.That(rig.FollowsGroup, Is.True);
            Assert.That(rig.FramingSource, Is.EqualTo(GameKit.Runtime.CameraRig.GivenSource), "the framing comes from tuning.json, not from the rig's own JSON");
            Assert.That(rig.FramingSpec.FitMargin, Is.EqualTo(0.3f));
            Assert.That(rig.FramingSpec.Distance, Is.EqualTo(tight.Spec.CameraDistance));
            Assert.That(rig.FramingSpec.TargetHeight, Is.EqualTo(tight.Spec.RobotHeight));

            var game = _bootstrap.Game;
            var pose = MatchFraming.Frame(game, _bootstrap.LocalRobotId, camera.fieldOfView, camera.aspect);
            Assert.That(Vector3.Distance(camera.transform.position, pose.position), Is.LessThan(1e-3f), "placed at once when the match starts");
            Assert.That(Quaternion.Angle(camera.transform.rotation, pose.rotation), Is.LessThan(0.01f));

            Defeat(game, 2, 3);
            _bootstrap.ShowLoadout();
            _bootstrap.StartMatch();

            Assert.That(_bootstrap.Rig, Is.SameAs(rig), "the same rig frames the next match");
            Assert.That(camera.GetComponents<GameKit.Runtime.CameraRig>(), Has.Length.EqualTo(1));
            pose = MatchFraming.Frame(_bootstrap.Game, _bootstrap.LocalRobotId, camera.fieldOfView, camera.aspect);
            Assert.That(Vector3.Distance(camera.transform.position, pose.position), Is.LessThan(1e-3f), "the next match is framed on its own stage");
        }

        [Test]
        public void DestroyingTheBootstrapStopsTheRigFollowingItsGame()
        {
            var camera = new GameObject("ArenaCameraTest").AddComponent<Camera>();
            _made.Add(camera.gameObject);
            _bootstrap.Wire(null, camera);
            _bootstrap.Open(Content.Default, new Career(Content.Default, ArenaTournament.Default, Holdings.Starter));
            _bootstrap.StartMatch();
            var rig = _bootstrap.Rig;
            Assert.That(rig.FollowsGroup, Is.True);

            // Edit Mode では AddComponent した MonoBehaviour の OnDestroy が走らないので、直に呼ぶ。
            typeof(Bootstrap).GetMethod("OnDestroy", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
                .Invoke(_bootstrap, null);

            Assert.That(rig.FollowsGroup, Is.False);
            Assert.That(rig.HasTarget, Is.False);
        }

        [Test]
        public void AMatchStartsOnlyFromTheLoadout()
        {
            Assert.Throws<InvalidOperationException>(() => _bootstrap.StartMatch(), "nothing is open");
            Assert.Throws<InvalidOperationException>(() => _bootstrap.ShowLoadout());

            var content = Content.Default;
            _bootstrap.Open(content, new Career(content, ArenaTournament.Default, Holdings.Starter));
            _bootstrap.StartMatch();

            Assert.Throws<InvalidOperationException>(() => _bootstrap.StartMatch(), "a match is being played");

            _bootstrap.ShowLoadout();

            Assert.That(_bootstrap.Career.IsPlaying, Is.False, "leaving a match does not count it");
            Assert.That(_bootstrap.Career.Progress.Cleared, Is.Zero);
        }

        [Test]
        public void ASaveThatCannotBeReadStartsFromTheStarter()
        {
            var storage = new MemoryStorage();
            storage.Files[HoldingsJson.DefaultSlot] = "{ not json";
            storage.Files[ArenaTournamentJson.DefaultSlot] = "{ \"version\": 1, \"cleared\": 99 }";
            var problems = new List<string>();
            var content = _bootstrap.ReadContent(problems);

            var career = _bootstrap.LoadCareer(content, storage, problems);

            Assert.That(career.Owned.SameAs(Holdings.Starter), Is.True);
            Assert.That(career.Progress.Cleared, Is.Zero);
        }

        [Test]
        public void ASaveOfTheFirstVersionStartsFromTheStarter()
        {
            var storage = new MemoryStorage();
            storage.Files[HoldingsJson.DefaultSlot] =
                "{ \"version\": 1, \"parts\": [\"frame.sturdy\", \"frame.nimble\"], \"loadout\": { \"frame\": \"frame.nimble\" } }";
            var problems = new List<string>();
            var content = _bootstrap.ReadContent(problems);

            var career = _bootstrap.LoadCareer(content, storage, problems);

            Assert.That(career.Owned.SameAs(Holdings.Starter), Is.True, "the parts saved by name cannot be read as items");
        }

        [Test]
        public void TheSavesGoToTheChosenSlots()
        {
            Assert.That(_bootstrap.PartsSlot, Is.EqualTo(HoldingsJson.DefaultSlot));
            Assert.That(_bootstrap.ProgressSlot, Is.EqualTo(ArenaTournamentJson.DefaultSlot));
            var storage = new MemoryStorage();
            _bootstrap.UseSaveSlots("game-parts", "game-progress");
            var problems = new List<string>();
            var content = _bootstrap.ReadContent(problems);
            _bootstrap.Open(content, _bootstrap.LoadCareer(content, storage, problems));

            _bootstrap.StartMatch();
            Defeat(_bootstrap.Game, DuelSeats.SecondId);

            Assert.That(storage.Files.ContainsKey("game-parts"), Is.True);
            Assert.That(storage.Files.ContainsKey("game-progress"), Is.True);
            Assert.That(storage.Files.ContainsKey(HoldingsJson.DefaultSlot), Is.False);
            Assert.That(storage.Files.ContainsKey(ArenaTournamentJson.DefaultSlot), Is.False);
            Assert.That(_bootstrap.LoadCareer(content, storage, problems).Progress.Cleared, Is.EqualTo(1));
            Assert.Throws<ArgumentException>(() => _bootstrap.UseSaveSlots("game.parts", "game-progress"));
            Assert.Throws<ArgumentException>(() => _bootstrap.UseSaveSlots("game-parts", "game-parts"));
            Assert.Throws<ArgumentException>(() => _bootstrap.UseSaveSlots(null, "game-progress"));
        }

        [Test]
        public void UsedFilesFillTheSlotsAndAreReadInsteadOfResources()
        {
            var stages = Text("used-stages", OneStage);
            var input = Text("used-input", Resources.Load<TextAsset>(ResourcePaths.InputActionsPath).text);

            _bootstrap.Use(ResourcePaths.NewFiles().Set(ResourcePaths.StagesFile, stages).Set(ResourcePaths.InputActionsFile, input));

            var serialized = new SerializedObject(_bootstrap);
            Assert.That(serialized.FindProperty("_stages._asset").objectReferenceValue, Is.SameAs(stages), "the slot is saved with the scene");
            Assert.That(_bootstrap.Files[ResourcePaths.StagesFile], Is.SameAs(stages));
            Assert.That(_bootstrap.Files[ResourcePaths.TuningFile], Is.Null);
            Assert.That(_bootstrap.ResolveInputActions(), Is.SameAs(input));
            var problems = new List<string>();
            var content = _bootstrap.ReadContent(problems);
            Assert.That(problems, Is.Empty);
            Assert.That(content.Stages[0].Id, Is.EqualTo("stage.small"));
        }

        [Test]
        public void AUsedTournamentIsReadInsteadOfResources()
        {
            var tournament = Text("used-tournament", "{ \"rounds\": [ { \"robotId\": \"robot.swift\", \"stageId\": \"stage.pillars\" } ] }");
            var starter = Text("used-starter", "{ \"items\": [\"" + Armory.NimbleFrameId + "\", \"" + Armory.GlideLegsId + "\"] }");

            _bootstrap.Use(ResourcePaths.NewFiles().Set(ResourcePaths.TournamentFile, tournament).Set(ResourcePaths.StarterFile, starter));

            Assert.That(_bootstrap.Files[ResourcePaths.TournamentFile], Is.SameAs(tournament));
            Assert.That(_bootstrap.Files[ResourcePaths.StarterFile], Is.SameAs(starter));
            var problems = new List<string>();
            var career = _bootstrap.LoadCareer(_bootstrap.ReadContent(problems), null, problems);
            Assert.That(problems, Is.Empty);
            Assert.That(career.Tournament.Rounds, Has.Count.EqualTo(1));
            Assert.That(career.NextRound.OpponentIds[0], Is.EqualTo(RobotCatalog.SwiftId));
            Assert.That(career.Owned.Owns(Armory.GlideLegsId), Is.True);
            Assert.That(career.Equipment.Equipped, Is.EqualTo(Holdings.Starter.Equipped), "the equipped list left out is the built-in one");
        }

        [Test]
        public void UsingNoFilesEmptiesTheSlots()
        {
            Set("_tuning", Text("custom-tuning", "{ \"cameraDistance\": 11 }"));

            _bootstrap.Use(ResourcePaths.NewFiles());

            Assert.That(_bootstrap.Files[ResourcePaths.TuningFile], Is.Null);
            Assert.That(_bootstrap.ReadContent(new List<string>()).Spec.CameraDistance, Is.EqualTo(Spec.DefaultCameraDistance));
            Assert.Throws<ArgumentNullException>(() => _bootstrap.Use(null));
        }

        [Test]
        public void FilesWithoutEveryKitNameAreRefusedAndChangeNoSlot()
        {
            var tuning = Text("kept-tuning", "{ \"cameraDistance\": 11 }");
            Set("_tuning", tuning);
            var stages = Text("refused-stages", OneStage);
            var fewer = new GameKit.Runtime.DataFileSet(new[] { ResourcePaths.TuningFile, ResourcePaths.StagesFile }).Set(ResourcePaths.StagesFile, stages);

            Assert.Throws<ArgumentException>(() => _bootstrap.Use(fewer));

            Assert.That(_bootstrap.Files[ResourcePaths.TuningFile], Is.SameAs(tuning));
            Assert.That(_bootstrap.Files[ResourcePaths.StagesFile], Is.Null);
        }

        [Test]
        public void FilesFromAResourcesFolderAreFoundByTheKitFileNames()
        {
            var files = ResourcePaths.FilesIn(ResourcePaths.Folder + "/");

            Assert.That(files[ResourcePaths.TuningFile], Is.SameAs(Resources.Load<TextAsset>(ResourcePaths.TuningPath)));
            Assert.That(files[ResourcePaths.PartsFile], Is.SameAs(Resources.Load<TextAsset>(ResourcePaths.PartsPath)));
            Assert.That(files[ResourcePaths.RobotsFile], Is.SameAs(Resources.Load<TextAsset>(ResourcePaths.RobotsPath)));
            Assert.That(files[ResourcePaths.StagesFile], Is.SameAs(Resources.Load<TextAsset>(ResourcePaths.StagesPath)));
            Assert.That(files[ResourcePaths.BehaviorsFile], Is.SameAs(Resources.Load<TextAsset>(ResourcePaths.BehaviorsPath)));
            Assert.That(files[ResourcePaths.StarterFile], Is.SameAs(Resources.Load<TextAsset>(ResourcePaths.StarterPath)));
            Assert.That(files[ResourcePaths.TournamentFile], Is.SameAs(Resources.Load<TextAsset>(ResourcePaths.TournamentPath)));
            Assert.That(files[ResourcePaths.InputActionsFile], Is.SameAs(Resources.Load<TextAsset>(ResourcePaths.InputActionsPath)));
            Assert.That(files[ResourcePaths.SoundsFile], Is.SameAs(Resources.Load<TextAsset>(ResourcePaths.SoundsPath)));
            Assert.That(files[ResourcePaths.FeedbackFile], Is.SameAs(Resources.Load<TextAsset>(ResourcePaths.FeedbackPath)));

            var missing = ResourcePaths.FilesIn("ArenaNoSuchFolder");
            Assert.That(ResourcePaths.DataFiles.Select(name => missing[name]), Has.All.Null);
            Assert.Throws<ArgumentException>(() => ResourcePaths.FilesIn(" "));
        }

        [Test]
        public void LoadingFilesWithEmptySlotsReadsTheKitResourcesForThem()
        {
            Set("_tuning", Text("custom-tuning", "{ \"cameraDistance\": 11 }"));
            var problems = new List<string>();

            var content = Bootstrap.LoadContent(ResourcePaths.FilesIn("ArenaNoSuchFolder").Set(ResourcePaths.TuningFile, _bootstrap.Files[ResourcePaths.TuningFile]), problems);

            Assert.That(problems, Is.Empty, "the empty slots are filled from Resources/GameKitArena");
            Assert.That(content.Spec.CameraDistance, Is.EqualTo(11f));
        }

        [Test]
        public void WithNoInputActionsSetTheKitFileIsUsed()
        {
            Assert.That(_bootstrap.ResolveInputActions(), Is.SameAs(Resources.Load<TextAsset>(ResourcePaths.InputActionsPath)));
        }

        [Test]
        public void SetInputActionsAreUsedInsteadOfTheKitFile()
        {
            var input = Text("custom-input", Resources.Load<TextAsset>(ResourcePaths.InputActionsPath).text);
            Set("_inputActions", input);

            Assert.That(_bootstrap.ResolveInputActions(), Is.SameAs(input));
        }

        [Test]
        public void TheRoundPicksTheOpponentAndTheStageOfTheGame()
        {
            var problems = new List<string>();

            var game = _bootstrap.CreateGame(Content.Default, new TournamentRound(new[] { RobotCatalog.SwiftId }, null, StageSpec.PillarsId), problems);

            Assert.That(problems, Is.Empty);
            Assert.That(game.RobotSpecOf(DuelSeats.FirstId).Id, Is.EqualTo(RobotCatalog.BastionId));
            Assert.That(game.RobotSpecOf(DuelSeats.SecondId).Id, Is.EqualTo(RobotCatalog.SwiftId));
            Assert.That(game.Stage.Spec.Id, Is.EqualTo(StageSpec.PillarsId));
            Assert.Throws<ArgumentNullException>(() => _bootstrap.CreateGame(Content.Default, null, problems));
        }

        [Test]
        public void ARoundWithAlliesPutsThePickedRobotFirstAndTheAlliesOnItsTeam()
        {
            var problems = new List<string>();

            var game = _bootstrap.CreateGame(Content.Default, ArenaTournament.Default.Rounds[2], problems);

            Assert.That(problems, Is.Empty);
            Assert.That(game.Robots, Has.Count.EqualTo(4));
            Assert.That(game.RobotSpecOf(Career.PlayerRobotId).Id, Is.EqualTo(RobotCatalog.BastionId));
            Assert.That(game.SideOf(Career.PlayerRobotId), Is.EqualTo(Career.PlayerSide));
            Assert.That(game.SideOf(1), Is.EqualTo(Career.PlayerSide), "the ally comes right after the player");
            Assert.That(game.AreEnemies(Career.PlayerRobotId, 2), Is.True);
            Assert.That(game.AreEnemies(Career.PlayerRobotId, 3), Is.True);
        }

        [Test]
        public void AFirstRobotIdMissingFromTheJsonFallsBackToTheFirstRobotAndIsReported()
        {
            var serialized = new SerializedObject(_bootstrap);
            serialized.FindProperty("_firstRobotId").stringValue = "robot.gone";
            serialized.ApplyModifiedPropertiesWithoutUndo();
            var problems = new List<string>();

            var game = _bootstrap.CreateGame(Content.Default, ArenaTournament.Default.Rounds[1], problems);

            Assert.That(game.RobotSpecOf(DuelSeats.FirstId).Id, Is.EqualTo(RobotCatalog.Default.Robots[0].Id));
            Assert.That(problems, Is.EqualTo(new[] { Log.PickMissing(Bootstrap.RobotKind, "robot.gone", RobotCatalog.Default.Robots[0].Id) }));
        }

        [Test]
        public void WithOneRobotInTheJsonTheTournamentFallsBackToIt()
        {
            Set("_robots", Text("one-robot", OneRobot));
            var problems = new List<string>();
            var content = _bootstrap.ReadContent(problems);
            Assert.That(problems, Is.Empty);

            var tournament = _bootstrap.ReadTournament(content, problems);
            var game = _bootstrap.CreateGame(content, tournament.Rounds[0], problems);

            Assert.That(tournament.Rounds, Has.Count.EqualTo(1));
            Assert.That(game.RobotSpecOf(DuelSeats.FirstId).Id, Is.EqualTo("robot.only"));
            Assert.That(game.RobotSpecOf(DuelSeats.SecondId).Id, Is.EqualTo("robot.only"));
            Assert.That(problems, Has.Count.EqualTo(2), "the kit tournament and the kit robot are not in the game's JSON");
            Assert.Throws<ArgumentNullException>(() => Bootstrap.PickRobot(null, "robot.only", 0, problems));
        }

        [Test]
        public void AnOpponentCanBePluggedInAndClearedBackToTheBrain()
        {
            var driver = new ScriptedOpponent();

            _bootstrap.Opponent = driver;
            Assert.That(_bootstrap.Opponent, Is.SameAs(driver));

            _bootstrap.Opponent = null;
            Assert.That(_bootstrap.Opponent, Is.InstanceOf<BrainOpponent>());
            var game = LookTests.Duel(StageSpec.OpenId);
            var frame = IdleOpponent.Instance.Drive(game, DuelSeats.SecondId, 0.02f);
            Assert.That(frame.Move, Is.EqualTo(System.Numerics.Vector2.Zero));
            Assert.That(frame.Jump || frame.Dash || frame.FiresAny, Is.False);
        }

        [Test]
        public void TheBrainOpponentMovesTheOpponentOfEachMatch()
        {
            var opponent = new BrainOpponent(7);
            var game = LookTests.Duel(StageSpec.OpenId);
            game.Start();

            opponent.Drive(game, DuelSeats.SecondId, 0.02f);
            var brain = opponent.Brain;

            Assert.That(brain.RobotId, Is.EqualTo(DuelSeats.SecondId));
            Assert.That(brain.Tree, Is.Not.Null);
            opponent.Drive(game, DuelSeats.SecondId, 0.02f);
            Assert.That(opponent.Brain, Is.SameAs(brain), "the same match keeps its brain");

            var next = LookTests.Duel(StageSpec.PillarsId);
            next.Start();
            opponent.Drive(next, DuelSeats.SecondId, 0.02f);
            Assert.That(opponent.Brain, Is.Not.SameAs(brain), "a new match gets a new brain");
            Assert.That(opponent.BrainOf(DuelSeats.SecondId), Is.SameAs(opponent.Brain));
            Assert.Throws<ArgumentNullException>(() => opponent.Drive(null, DuelSeats.SecondId, 0.02f));
        }

        [Test]
        public void TheBrainOpponentKeepsABrainForEachRobotItMoves()
        {
            var opponent = new BrainOpponent(7);
            var game = _bootstrap.CreateGame(Content.Default, ArenaTournament.Default.Rounds[2], new List<string>());
            game.Start();

            for (var id = 1; id < game.Robots.Count; id++)
            {
                opponent.Drive(game, id, 0.02f);
            }

            Assert.That(opponent.BrainOf(Career.PlayerRobotId), Is.Null, "the player's robot is left to the controls");
            for (var id = 1; id < game.Robots.Count; id++)
            {
                Assert.That(opponent.BrainOf(id).RobotId, Is.EqualTo(id));
                Assert.That(game.AreEnemies(id, opponent.BrainOf(id).Opponent.Id), Is.True, "each brain takes on an enemy");
            }

            Assert.That(opponent.BrainOf(1), Is.Not.SameAs(opponent.BrainOf(2)));
            Assert.That(opponent.Brain, Is.SameAs(opponent.BrainOf(game.Robots.Count - 1)));
        }

        [Test]
        public void ANewBootstrapHasNoLookOrSoundsToSwapIn()
        {
            var look = _bootstrap.Look;
            Assert.That(look.Floor.IsSet || look.Wall.IsSet || look.Obstacle.IsSet || look.Robot.IsSet || look.Shot.IsSet
                || look.HealthBar.IsSet || look.Material.IsSet, Is.False);
            Assert.That(look.Robots, Is.Empty);

            Assert.That(_bootstrap.SoundCatalog, Is.Null, "an empty catalog falls back to Resources, and plays nothing without one");
            Assert.That(_bootstrap.Sounds, Is.Null, "the sound player comes from the kit host in Awake");
            Assert.That(_bootstrap.Feedback, Is.Null);
            Assert.That(_bootstrap.PauseMenu, Is.Null);
            Assert.That(_bootstrap.Kit, Is.Null);

            _stage = ArenaStage.Create(LookTests.Duel(StageSpec.OpenId), _bootstrap.Look);
            Assert.That(_stage.Robots[0].Find(ArenaStage.BodyName).GetComponent<GameKit.Runtime.StandInTint>(), Is.Not.Null, "the robot is the stand-in capsule");
        }

        [Test]
        public void TheSettingsAreSavedUnderTheSampleNameAndOnlyTheUsedPartsArePrepared()
        {
            Assert.That(_bootstrap.SettingsPrefix, Is.EqualTo("Arena"));
            Assert.That(Bootstrap.SettingsKeyPrefix, Is.EqualTo("Arena"));
            Assert.That(GameKit.Core.SettingsMenuKeys.IsValidPrefix(_bootstrap.SettingsPrefix), Is.True);

            var parts = _bootstrap.KitParts;
            Assert.That(parts, Is.EqualTo(Bootstrap.DefaultKitParts));
            foreach (var used in new[]
            {
                GameKit.Runtime.KitHostParts.Sounds, GameKit.Runtime.KitHostParts.Feedback, GameKit.Runtime.KitHostParts.HitStop,
                GameKit.Runtime.KitHostParts.PauseMenu, GameKit.Runtime.KitHostParts.PauseScreen, GameKit.Runtime.KitHostParts.AutoPause,
            })
            {
                Assert.That(parts & used, Is.EqualTo(used), used.ToString());
            }

            foreach (var unused in new[]
            {
                GameKit.Runtime.KitHostParts.Music, GameKit.Runtime.KitHostParts.SpeechDucking, GameKit.Runtime.KitHostParts.TouchControls,
                GameKit.Runtime.KitHostParts.ButtonGlyphs, GameKit.Runtime.KitHostParts.SceneTransitions,
            })
            {
                Assert.That(parts & unused, Is.EqualTo(GameKit.Runtime.KitHostParts.None), unused.ToString());
            }
        }

        [Test]
        public void WithNoReferenceSetTheSoundsAndTheFeedbackAreTheKitJsonInResources()
        {
            var problems = new List<string>();

            var sounds = _bootstrap.ReadSounds(problems);
            var feedback = _bootstrap.ReadFeedback(problems);

            Assert.That(problems, Is.Empty);
            Assert.That(sounds.Find(ArenaCues.Fire), Is.Not.Null);
            Assert.That(feedback.Find(ArenaCues.KnockedDown), Is.Not.Null);
        }

        [Test]
        public void SetSoundsAndFeedbackAreReadInsteadOfResources()
        {
            Set("_sounds", Text("custom-sounds", "{ \"sounds\": [ { \"key\": \"fire\", \"clips\": [\"laser\"] } ] }"));
            Set("_feedback", Text("custom-feedback", "{ \"feedbacks\": [ { \"key\": \"hit\", \"rumble\": { \"low\": 0.1, \"high\": 0.1, \"seconds\": 0.1 } } ] }"));
            var problems = new List<string>();

            var sounds = _bootstrap.ReadSounds(problems);
            var feedback = _bootstrap.ReadFeedback(problems);

            Assert.That(problems, Is.Empty);
            Assert.That(sounds.Sounds, Has.Count.EqualTo(1));
            Assert.That(sounds.Find(ArenaCues.Fire).Clips, Is.EqualTo(new[] { "laser" }));
            Assert.That(feedback.Feedbacks, Has.Count.EqualTo(1));
            Assert.That(feedback.Find(ArenaCues.Hit), Is.Not.Null, "a game can give any event a feedback in the data");
            Assert.That(_bootstrap.Files[ResourcePaths.SoundsFile].name, Is.EqualTo("custom-sounds"));
            Assert.That(_bootstrap.Files[ResourcePaths.FeedbackFile].name, Is.EqualTo("custom-feedback"));
        }

        [TestCase("_sounds")]
        [TestCase("_feedback")]
        public void SoundsOrFeedbackThatCannotBeReadAreReportedAndNothingIsPlayed(string field)
        {
            Set(field, Text("broken" + field, "{ not json"));
            var problems = new List<string>();

            var sounds = _bootstrap.ReadSounds(problems);
            var feedback = _bootstrap.ReadFeedback(problems);

            Assert.That(problems, Has.Count.EqualTo(1), "only the set file is rejected");
            Assert.That(problems[0], Does.StartWith(Log.Tag));
            Assert.That(field == "_sounds" ? sounds.Sounds.Count : feedback.Feedbacks.Count, Is.Zero);
        }

        [Test]
        public void ASoundCatalogIsKeptForTheSoundPlayerOfPlay()
        {
            var catalog = ScriptableObject.CreateInstance<GameKit.Runtime.SoundCatalog>();
            _made.Add(catalog);

            _bootstrap.UseSoundCatalog(catalog);

            Assert.That(_bootstrap.SoundCatalog, Is.SameAs(catalog));
            Assert.That(new SerializedObject(_bootstrap).FindProperty("_soundCatalog").objectReferenceValue, Is.SameAs(catalog), "the slot is saved with the scene");

            _bootstrap.UseSoundCatalog(null);

            Assert.That(_bootstrap.SoundCatalog, Is.Null);
        }

        [Test]
        public void ThePresentationPartsCanBeLeftOut()
        {
            _bootstrap.UsePresentation(null, null, null);
            _bootstrap.Open(Content.Default, new Career(Content.Default, ArenaTournament.Default, Holdings.Starter));
            _bootstrap.StartMatch();

            _bootstrap.Advance(new InputFrame(System.Numerics.Vector2.Zero, false, false, InputFrame.FireBit(0)), 0.02f);
            Defeat(_bootstrap.Game, DuelSeats.SecondId);

            Assert.That(_bootstrap.Phase, Is.EqualTo(ArenaPhase.Result), "the match plays without sounds or feedback");
        }

        [Test]
        public void ARobotPrefabSetOnTheBootstrapIsBuiltIntoTheStage()
        {
            var prefab = new GameObject("CustomRobot");
            _made.Add(prefab);
            Set("_look._robot", prefab);

            _stage = ArenaStage.Create(LookTests.Duel(StageSpec.OpenId), _bootstrap.Look);

            Assert.That(_bootstrap.Look.Robot.Asset, Is.SameAs(prefab));
            Assert.That(_stage.Robots[0].Find(ArenaStage.BodyName).GetComponent<GameKit.Runtime.StandInTint>(), Is.Null, "the robot is a copy of the prefab");
            Assert.That(_stage.Walls[0].Find(ArenaStage.BodyName).GetComponent<GameKit.Runtime.StandInTint>(), Is.Not.Null, "the walls stay stand-ins");
        }

        private TextAsset Text(string name, string text)
        {
            var asset = new TextAsset(text) { name = name };
            _made.Add(asset);
            return asset;
        }

        private void Set(string field, Object asset)
        {
            var serialized = new SerializedObject(_bootstrap);
            var property = serialized.FindProperty(field + "._asset");
            Assert.That(property, Is.Not.Null, field);
            property.objectReferenceValue = asset;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        // 決着は Game の体力からしか決まらないので、負かす陣営の機体の体力を空にして 1 刻み進める。
        private static void Defeat(Game game, params int[] robotIds)
        {
            foreach (var robotId in robotIds)
            {
                var health = game.RobotOf(robotId).Health;
                health.TakeDamage(health.Max);
            }

            game.Step(new InputFrame[game.Robots.Count], 0.02f);
            Assert.That(game.State, Is.EqualTo(GameKit.Core.GameModeState.Ended));
        }

        private static GameKit.Core.SaveBundle PartsSaves(GameKit.Core.ISaveStorage storage, Content content)
        {
            return HoldingsJson.OpenSaves(storage, GameKit.Core.BackupSaveSpec.Default, content.Armory, _ => { });
        }

        private sealed class ScriptedOpponent : IOpponentDriver
        {
            public InputFrame Drive(Game game, int robotId, float deltaSeconds) => new InputFrame(System.Numerics.Vector2.UnitY, false, false, InputFrame.FireBit(0));
        }

        // テストがディスクのセーブに触れないよう、セーブスロットをメモリに置く。
        private sealed class MemoryStorage : GameKit.Core.ISaveStorage
        {
            public Dictionary<string, string> Files { get; } = new Dictionary<string, string>(StringComparer.Ordinal);

            public bool TryRead(string slot, out string text)
            {
                return Files.TryGetValue(slot, out text);
            }

            public void Write(string slot, string text)
            {
                Files[slot] = text;
            }

            public void Delete(string slot)
            {
                Files.Remove(slot);
            }
        }
    }
}
