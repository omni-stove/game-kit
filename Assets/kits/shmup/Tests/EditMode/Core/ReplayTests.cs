using System;
using System.Collections.Generic;
using System.IO;
using System.Numerics;
using GameKit.Core;
using NUnit.Framework;

namespace Shmup.Core.Tests
{
    public sealed class ReplayTests
    {
        // 既定のステージはボスの段の時間を足しても 2 分に収まるので、その倍を上限にして終わらないことを見つける。
        private const int _maxSteps = 60 * 240;

        private static readonly DateTime _recordedAt = new DateTime(2026, 12, 24, 9, 0, 0, DateTimeKind.Utc);

        [Test]
        public void AFrameComesBackFromItsBytesToTheBit()
        {
            var frames = new[]
            {
                InputFrame.None,
                new InputFrame(new Vector2(1f, 1f), true, false, true),
                new InputFrame(new Vector2(-0.3f, 0.7f), false, true, false),
                new InputFrame(new Vector2(-0f, 0f), true, true, true),
                new InputFrame(new Vector2(MathF.Cos(MathF.PI * 0.75f), MathF.Sin(MathF.PI * 0.75f)), false, false, false),
            };
            var bytes = new byte[InputFrameBytes.Size];

            for (var i = 0; i < frames.Length; i++)
            {
                var frame = frames[i];
                Array.Clear(bytes, 0, bytes.Length);
                InputFrameBytes.Write(frame, bytes);
                var read = InputFrameBytes.Read(bytes);

                Assert.That(BitConverter.SingleToInt32Bits(read.Move.X), Is.EqualTo(BitConverter.SingleToInt32Bits(frame.Move.X)), "frame " + i);
                Assert.That(BitConverter.SingleToInt32Bits(read.Move.Y), Is.EqualTo(BitConverter.SingleToInt32Bits(frame.Move.Y)), "frame " + i);
                Assert.That(read.Focus, Is.EqualTo(frame.Focus), "frame " + i);
                Assert.That(read.Shot, Is.EqualTo(frame.Shot), "frame " + i);
                Assert.That(read.Bomb, Is.EqualTo(frame.Bomb), "frame " + i);
            }
        }

        [Test]
        public void TheButtonsAreOneByteAfterTheMove()
        {
            var bytes = new byte[InputFrameBytes.Size];

            InputFrameBytes.Write(new InputFrame(Vector2.Zero, true, false, true), bytes);

            Assert.That(bytes[InputFrameBytes.Size - 1], Is.EqualTo(InputFrameBytes.FocusBit | InputFrameBytes.BombBit));
        }

        [Test]
        public void ARecordedMoveLongerThanOneIsCutBackAndABrokenOneIsNoMove()
        {
            var bytes = new byte[InputFrameBytes.Size];
            InputReplayBytes.WriteSingle(bytes, 3f);

            Assert.That(InputFrameBytes.Read(bytes).Move, Is.EqualTo(new Vector2(1f, 0f)));

            InputReplayBytes.WriteSingle(bytes, float.NaN);

            Assert.That(InputFrameBytes.Read(bytes).Move, Is.EqualTo(Vector2.Zero));
        }

        [Test]
        public void TooFewBytesAreRefused()
        {
            Assert.Throws<ArgumentException>(() => InputFrameBytes.Write(InputFrame.None, new byte[InputFrameBytes.Size - 1]));
            Assert.Throws<ArgumentException>(() => InputFrameBytes.Read(new byte[InputFrameBytes.Size - 1]));
        }

        [Test]
        public void AWholeRunOfTheShippedStagePlaysBackToTheSameEnd()
        {
            var content = ShippedDataTests.Read(new List<string>());
            var recorder = Replays.NewRecorder(content, _recordedAt);
            var game = new Game(content);
            var bombs = 0;
            var focusedSteps = 0;
            var shotSteps = 0;
            game.Bombed += _ => bombs++;

            while (!game.IsOver && game.Steps < _maxSteps)
            {
                var input = Script(game.Steps);
                focusedSteps += input.Focus ? 1 : 0;
                shotSteps += input.Shot ? 1 : 0;
                recorder.Record(input);
                game.Step(input);
            }

            Assert.That(game.IsOver, Is.True, "the run reaches its end");
            Assert.That(bombs, Is.GreaterThan(0));
            Assert.That(focusedSteps, Is.GreaterThan(0));
            Assert.That(shotSteps, Is.GreaterThan(0));
            var written = Replays.Finish(recorder, game);
            var read = InputReplayFile.Read(new MemoryStream(InputReplayFile.ToBytes(written)));

            var result = Replays.Play(content, read);

            Assert.That(result.Verdict, Is.EqualTo(InputReplayVerdict.Playable));
            Assert.That(result.Steps, Is.EqualTo(game.Steps));
            Assert.That(result.Outcome, Is.EqualTo(game.Outcome));
            Assert.That(result.FinalStateHash, Is.EqualTo(GameHash.State(game)));
            Assert.That(result.ExpectedStateHash, Is.EqualTo(GameHash.State(game)));
            Assert.That(result.Matches, Is.True);
        }

        [Test]
        public void ARecordOfOtherTuningIsRefused()
        {
            var replay = Record(Content.Default, 30, Script);
            var retuned = new Content(new Spec(moveSpeed: Spec.DefaultMoveSpeed + 1f), Content.Default.Patterns, Content.Default.Enemies, Content.Default.Stage);

            var result = Replays.Play(retuned, replay);

            Assert.That(Replays.Check(replay, retuned), Is.EqualTo(InputReplayVerdict.OtherContent));
            Assert.That(result.Verdict, Is.EqualTo(InputReplayVerdict.OtherContent));
            Assert.That(result.IsPlayable, Is.False);
            Assert.That(result.Matches, Is.False);
            Assert.That(result.Steps, Is.Zero);
        }

        [Test]
        public void ARecordOfAnotherStageIsRefused()
        {
            var replay = Record(Content.Default, 30, Script);
            var spawns = new List<SpawnSpec>(StageSpec.Default.Spawns);
            spawns.RemoveAt(spawns.Count - 1);
            var shorter = new Content(Spec.Default, PatternCatalog.Default, EnemyCatalog.Default, new StageSpec(spawns, StageSpec.Default.Boss));

            Assert.That(Replays.Check(replay, shorter), Is.EqualTo(InputReplayVerdict.OtherContent));
        }

        [Test]
        public void ARecordOfAnotherKitOrInputShapeIsRefused()
        {
            var contentHash = GameHash.Content(Content.Default);
            var otherKit = new InputReplayRecorder<InputFrame>(
                new InputReplayHeader("platformer", contentHash, Spec.DefaultStepsPerSecond, Replays.Seed, _recordedAt), InputFrameBytes.Size, InputFrameBytes.Write);
            otherKit.Record(InputFrame.None);
            var otherShape = new InputReplayRecorder<InputFrame>(Replays.Header(Content.Default, _recordedAt), 4, (input, bytes) => bytes[0] = 1);
            otherShape.Record(InputFrame.None);

            Assert.That(Replays.Check(otherKit.Finish(0UL), Content.Default), Is.EqualTo(InputReplayVerdict.OtherKit));
            Assert.That(Replays.Check(otherShape.Finish(0UL), Content.Default), Is.EqualTo(InputReplayVerdict.OtherKit));
        }

        [Test]
        public void ARecordEndingInAnotherStateIsPlayedButDoesNotMatch()
        {
            var recorder = Replays.NewRecorder(Content.Default, _recordedAt);
            var game = new Game(Content.Default);
            for (var i = 0; i < 30; i++)
            {
                recorder.Record(Script(i));
                game.Step(Script(i));
            }

            var replay = recorder.Finish(GameHash.State(game) ^ 1UL);

            var result = Replays.Play(Content.Default, replay);

            Assert.That(result.IsPlayable, Is.True);
            Assert.That(result.Steps, Is.EqualTo(30));
            Assert.That(result.FinalStateHash, Is.EqualTo(GameHash.State(game)));
            Assert.That(result.Matches, Is.False);
        }

        [Test]
        public void LooksDoNotChangeTheContentHashButTheRulesDo()
        {
            var looks = new Spec(playerVisualId: "ship.red", hitboxVisualId: "dot", blinkSeconds: 0.5f, enemyDownSeconds: 0f, maxStepsPerFrame: 2, maxReplays: 3);
            var rules = new Spec(hitRadius: Spec.DefaultHitRadius + 0.5f);

            Assert.That(GameHash.Content(With(looks)), Is.EqualTo(GameHash.Content(Content.Default)));
            Assert.That(GameHash.Content(With(rules)), Is.Not.EqualTo(GameHash.Content(Content.Default)));
        }

        [Test]
        public void TheStateHashFollowsTheGame()
        {
            var first = new Game(Content.Default);
            var second = new Game(Content.Default);
            Assert.That(GameHash.State(first), Is.EqualTo(GameHash.State(second)));

            first.Step(Script(0));
            Assert.That(GameHash.State(first), Is.Not.EqualTo(GameHash.State(second)));

            second.Step(Script(0));
            Assert.That(GameHash.State(first), Is.EqualTo(GameHash.State(second)));

            first.Step(new InputFrame(new Vector2(1f, 0f), false, false, false));
            second.Step(new InputFrame(new Vector2(-1f, 0f), false, false, false));
            Assert.That(GameHash.State(first), Is.Not.EqualTo(GameHash.State(second)));
        }

        // 動き・低速・ショット・ボムを刻みの番号だけから決め、記録と同じ入力を何度でも作れるようにする。
        private static InputFrame Script(int step)
        {
            var segment = step / 40;
            var angle = (segment % 8) * MathF.PI / 4f;
            var move = segment % 5 == 4 ? Vector2.Zero : new Vector2(MathF.Cos(angle), MathF.Sin(angle));
            return new InputFrame(move, segment % 3 == 1, segment % 4 != 3, step % 300 == 150);
        }

        private static InputReplay Record(Content content, int steps, Func<int, InputFrame> script)
        {
            var recorder = Replays.NewRecorder(content, _recordedAt);
            var game = new Game(content);
            for (var i = 0; i < steps; i++)
            {
                recorder.Record(script(i));
                game.Step(script(i));
            }

            return Replays.Finish(recorder, game);
        }

        private static Content With(Spec spec)
        {
            return new Content(spec, Content.Default.Patterns, Content.Default.Enemies, Content.Default.Stage);
        }
    }
}
