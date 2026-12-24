using System;
using System.Collections.Generic;
using System.Linq;
using GameKit.Core;
using NUnit.Framework;

namespace Platformer.Core.Tests
{
    // 配る部屋を始めからゴールまで記録して流し直すと、同じ所で同じ状態に終わるかを確かめる。
    // 敵は配るものと同じ動きのまま、当たっても痛くないようにする。敵に当たる・当たらないで道筋が変わり、決まった入力でゴールに着けなくなるため。
    // Unity の EditMode テストと dotnet/Platformer.Core.Tests の両方でコンパイルする。どちらの NUnit でも通る書き方に留める
    public sealed class RunReplayTests
    {
        private const string _slot = "run";
        private const ulong _contentHash = 0x1234;

        private static readonly DateTime _recordedAt = new DateTime(2026, 12, 24, 12, 0, 0, DateTimeKind.Utc);

        [Test]
        public void ARunWithASaveAndAContinueReplaysToTheSameEnd()
        {
            var content = ShippedRoomsWithHarmlessEnemies();
            var storage = new MemoryStorage();
            var game = new Game(content, storage, _slot);
            var recorder = new RunRecorder(game, _contentHash, 0, _recordedAt);

            // 始まりの部屋: 右へ走るとセーブ地点に触れてセーブし、ダッシュを拾って穴の部屋へ。
            Drive(game, recorder, MapSpec.PitId, g => new InputFrame(1f, false, false, false));
            Assert.That(game.LastSave, Is.Not.Null);
            Assert.That(game.LastSave.SavePoint, Is.EqualTo("entry-save"));

            // 穴の部屋: 跳ばずに走って穴に落ち、負けてセーブへ戻る。セーブはダッシュを拾う前なので、ダッシュは拾い直す。
            Drive(game, recorder, null, g => new InputFrame(1f, false, false, false));
            Assert.That(game.Outcome, Is.EqualTo(Outcome.Lost));
            Assert.That(game.Continue(), Is.True);
            Assert.That(recorder.IsDiscarded, Is.False, "the run continued from the save it wrote");
            Assert.That(game.Room.Id, Is.EqualTo(MapSpec.EntryId));

            Drive(game, recorder, MapSpec.PitId, g => new InputFrame(1f, false, false, false));
            Drive(game, recorder, MapSpec.TowerId, TestContent.JumpThePit(9.8f));
            Drive(game, recorder, MapSpec.ShaftId, ShippedContentTests.ClimbTheLedge(8.5f));
            Drive(game, recorder, MapSpec.GoalId, ShippedContentTests.ClimbTheShaft());
            Assert.That(game.Outcome, Is.EqualTo(Outcome.Won));

            var replay = recorder.Finish();

            Assert.That(replay, Is.Not.Null);
            Assert.That(replay.StepCount, Is.EqualTo(recorder.StepCount));
            Assert.That(replay.Marks.Select(m => m.Id), Is.EqualTo(TestContent.Of(RunRecorder.ContinueMark)));
            Assert.That(replay.Header.FinalStateHash, Is.EqualTo(GameHash.Of(game).Value));
            Assert.That(replay.Header.KitId, Is.EqualTo(RunRecorder.KitId));

            var ghost = new GhostRun(content, replay);
            Assert.That(ghost.RunToEnd(), Is.EqualTo(replay.StepCount));
            Assert.That(ghost.IsEnded, Is.True);
            Assert.That(ghost.Matches, Is.True);
            Assert.That(ghost.Game.Outcome, Is.EqualTo(Outcome.Won));
            Assert.That(GameHash.Of(ghost.Game), Is.EqualTo(GameHash.Of(game)));
            Assert.That(ghost.Game.LastSave.SavePoint, Is.EqualTo(game.LastSave.SavePoint));

            // 保存先を通して読み直した記録でも、同じ所で終わる。
            var best = new BestRun(storage, _slot);
            Assert.That(best.Offer(replay), Is.True);
            var reread = new BestRun(storage, _slot).Load(_contentHash, content.Spec.StepsPerSecond);
            Assert.That(reread, Is.Not.Null);
            var again = new GhostRun(content, reread);
            again.RunToEnd();
            Assert.That(again.Matches, Is.True);
        }

        [Test]
        public void TheGhostNeverWritesToThePlayersSaves()
        {
            var content = ShippedRoomsWithHarmlessEnemies();
            var storage = new MemoryStorage();
            var game = new Game(content, storage, _slot);
            var recorder = new RunRecorder(game, _contentHash, 0, _recordedAt);
            Drive(game, recorder, MapSpec.PitId, g => new InputFrame(1f, false, false, false));
            Drive(game, recorder, MapSpec.TowerId, TestContent.JumpThePit(9.8f));
            Drive(game, recorder, MapSpec.ShaftId, ShippedContentTests.ClimbTheLedge(8.5f));
            Drive(game, recorder, MapSpec.GoalId, ShippedContentTests.ClimbTheShaft());
            var replay = recorder.Finish();
            var before = new Dictionary<string, string>(storage.Slots);

            var ghost = new GhostRun(content, replay);
            ghost.RunToEnd();

            Assert.That(ghost.Matches, Is.True);
            Assert.That(ghost.Game.LastSave, Is.Not.Null, "the ghost saved inside its own game");
            Assert.That(storage.Slots, Is.EqualTo(before));
            Assert.That(storage.Slots.Keys, Is.EqualTo(TestContent.Of(_slot)));
        }

        [Test]
        public void ARunThatContinuesFromAnOlderSaveIsNotKept()
        {
            var content = ShippedRoomsWithHarmlessEnemies();
            var storage = new MemoryStorage();
            storage.Slots[_slot] = ProgressJson.Write(new Progress(MapSpec.PitId, "pit-save", TestContent.Of(AbilityCatalog.DashId), TestContent.Of("dash-orb")));
            var game = new Game(content, storage, _slot);
            var recorder = new RunRecorder(game, _contentHash, 0, _recordedAt);
            TestContent.Frames(game, InputFrame.None, 10);

            Assert.That(game.Continue(), Is.True);

            Assert.That(recorder.IsDiscarded, Is.True, "the save was there before this run");
            Assert.That(game.Room.Id, Is.EqualTo(MapSpec.PitId));

            // 戻った先からゴールまで進めても残さない。
            Drive(game, recorder, MapSpec.TowerId, g => new InputFrame(1f, false, false, false));
            Drive(game, recorder, MapSpec.ShaftId, ShippedContentTests.ClimbTheLedge(8.5f));
            Drive(game, recorder, MapSpec.GoalId, ShippedContentTests.ClimbTheShaft());
            Assert.That(game.Outcome, Is.EqualTo(Outcome.Won));
            Assert.That(recorder.Finish(), Is.Null);
            Assert.That(new BestRun(storage, _slot).Load(_contentHash, content.Spec.StepsPerSecond), Is.Null);
        }

        [Test]
        public void ARunThatContinuesAfterASaveItCouldNotWriteIsNotKept()
        {
            var content = ShippedRoomsWithHarmlessEnemies();
            var storage = new MemoryStorage { FailWrites = true };
            var game = new Game(content, storage, _slot);
            var recorder = new RunRecorder(game, _contentHash, 0, _recordedAt);
            var failed = new List<Progress>();
            game.SaveFailed += failed.Add;

            TestContent.Frames(game, new InputFrame(1f, false, false, false), 30);
            Assert.That(failed.Select(p => p.SavePoint), Is.EqualTo(TestContent.Of("entry-save")));
            Assert.That(game.LastSave, Is.Null);

            game.Continue();

            Assert.That(recorder.IsDiscarded, Is.True, "a ghost game would have kept the save the player could not write");
        }

        [Test]
        public void ContinuingBeforeAnySaveStartsOverAndIsStillKept()
        {
            var content = ShippedRoomsWithHarmlessEnemies();
            var game = new Game(content, new MemoryStorage(), _slot);
            var recorder = new RunRecorder(game, _contentHash, 0, _recordedAt);
            recorder.Record(InputFrame.None);
            game.Step(InputFrame.None);

            Assert.That(game.Continue(), Is.False);

            Assert.That(recorder.IsDiscarded, Is.False, "a game without a save also starts over");
        }

        [Test]
        public void ASlowerRunDoesNotReplaceAFasterOne()
        {
            var storage = new MemoryStorage();
            var best = new BestRun(storage, _slot);

            Assert.That(best.Offer(Replay(100, 0)), Is.True);
            Assert.That(best.Offer(Replay(200, 1)), Is.False);
            Assert.That(best.Offer(Replay(100, 2)), Is.False, "a run as fast as the kept one does not replace it");

            Assert.That(best.Best.StepCount, Is.EqualTo(100));
            Assert.That(new BestRun(storage, _slot).Load(_contentHash, Spec.DefaultStepsPerSecond).StepCount, Is.EqualTo(100));

            Assert.That(best.Offer(Replay(50, 3)), Is.True);
            Assert.That(new BestRun(storage, _slot).Load(_contentHash, Spec.DefaultStepsPerSecond).StepCount, Is.EqualTo(50));
            Assert.That(storage.Slots.Keys.Count(k => k.StartsWith(_slot + BestRun.SlotSuffix + "-", StringComparison.Ordinal)), Is.EqualTo(BestRun.KeptRuns));
        }

        [Test]
        public void ARunForOtherDataIsNotLoaded()
        {
            var storage = new MemoryStorage();
            Assert.That(new BestRun(storage, _slot).Offer(Replay(100, 0)), Is.True);
            var lines = new List<string>();

            var best = new BestRun(storage, _slot, lines.Add);

            Assert.That(best.Load(_contentHash + 1, Spec.DefaultStepsPerSecond), Is.Null);
            Assert.That(best.Best, Is.Null);
            Assert.That(lines, Has.Some.StartWith(Log.Tag + " the kept ghost was recorded for other data"));
            Assert.That(best.Load(_contentHash, Spec.DefaultStepsPerSecond + 1), Is.Null);
            Assert.That(best.Load(_contentHash, Spec.DefaultStepsPerSecond), Is.Not.Null);
        }

        [Test]
        public void ABrokenRunIsSkippedWithoutStoppingTheGame()
        {
            var storage = new MemoryStorage();
            var best = new BestRun(storage, _slot);
            Assert.That(best.Offer(Replay(100, 0)), Is.True);
            var slot = storage.Slots.Keys.Single(k => k.StartsWith(_slot + BestRun.SlotSuffix + "-", StringComparison.Ordinal));
            storage.Slots[slot] = "not base64!";
            var lines = new List<string>();

            var reread = new BestRun(storage, _slot, lines.Add).Load(_contentHash, Spec.DefaultStepsPerSecond);

            Assert.That(reread, Is.Null);
            Assert.That(lines, Has.Some.StartWith(Log.Tag + " the ghost could not be read"));
        }

        [Test]
        public void WithoutAStorageTheFastestRunIsKeptInMemory()
        {
            var best = new BestRun(null, _slot);

            Assert.That(best.Load(_contentHash, Spec.DefaultStepsPerSecond), Is.Null);
            Assert.That(best.Offer(Replay(80, 0)), Is.True);
            Assert.That(best.Offer(Replay(90, 1)), Is.False);
            Assert.That(best.Best.StepCount, Is.EqualTo(80));
            Assert.That(best.SlotPrefix, Is.Null);
        }

        [Test]
        public void AStorageThatCannotBeWrittenStillKeepsTheRunInMemory()
        {
            var storage = new MemoryStorage { FailWrites = true };
            var lines = new List<string>();
            var best = new BestRun(storage, _slot, lines.Add);

            Assert.That(best.Offer(Replay(80, 0)), Is.True);

            Assert.That(best.Best.StepCount, Is.EqualTo(80));
            Assert.That(lines, Has.Some.StartWith(Log.Tag + " could not write the ghost"));
        }

        [Test]
        public void AnUnfinishedRunGivesNoRecord()
        {
            var game = new Game(ShippedRoomsWithHarmlessEnemies());
            var recorder = new RunRecorder(game, _contentHash, 0, _recordedAt);
            recorder.Record(InputFrame.None);
            game.Step(InputFrame.None);

            Assert.That(recorder.Finish(), Is.Null);
            Assert.That(recorder.IsFinished, Is.False);
        }

        [Test]
        public void TheSeedGoesIntoTheRecordAndComesBack()
        {
            Assert.That(RunRecorder.SeedOf(new InputReplayHeader(RunRecorder.KitId, 0, 60, RunRecorder.SeedBits(-7), _recordedAt)), Is.EqualTo(-7));
            Assert.That(RunRecorder.SeedOf(new InputReplayHeader(RunRecorder.KitId, 0, 60, RunRecorder.SeedBits(42), _recordedAt)), Is.EqualTo(42));
        }

        private static InputReplay Replay(int steps, int minutes)
        {
            var header = new InputReplayHeader(RunRecorder.KitId, _contentHash, Spec.DefaultStepsPerSecond, 0, _recordedAt.AddMinutes(minutes));
            var recorder = new InputReplayRecorder<InputFrame>(header, InputFrameBytes.Size, InputFrameBytes.Write);
            for (var i = 0; i < steps; i++)
            {
                recorder.Record(new InputFrame(1f, false, false, false));
            }

            return recorder.Finish(0);
        }

        // until が null なら、勝ち負けが決まるまで進める。
        private static void Drive(Game game, RunRecorder recorder, string until, Func<Game, InputFrame> decide, int maxFrames = 3000)
        {
            for (var i = 0; i < maxFrames; i++)
            {
                if ((until != null && game.Room.Id == until) || game.Outcome != Outcome.None)
                {
                    return;
                }

                var input = decide(game);
                recorder.Record(input);
                game.Step(input);
            }

            Assert.Fail("did not reach room '" + until + "' within " + maxFrames + " frames; still in '" + game.Room.Id + "' at " + game.Player.Body.Feet);
        }

        private static Content ShippedRoomsWithHarmlessEnemies()
        {
            var problems = new List<string>();
            var shipped = ShippedContentTests.Read(problems);
            Assert.That(problems, Is.Empty);
            var harmless = new EnemyCatalog(shipped.Enemies.Kinds.Select(k => new EnemySpec(
                k.Id,
                k.BehaviorId,
                k.NameKey,
                k.VisualId,
                k.MaxHealth,
                k.Width,
                k.Height,
                k.MoveSpeed,
                contactDamage: 0,
                shotSpeed: k.ShotSpeed,
                shotDamage: 0,
                shotCooldownSeconds: k.ShotCooldownSeconds,
                shotRange: k.ShotRange,
                shotSize: k.ShotSize)));
            return new Content(shipped.Spec, shipped.Abilities, harmless, shipped.Behaviors, shipped.Map);
        }
    }
}
