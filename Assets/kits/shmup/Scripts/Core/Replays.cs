using System;
using GameKit.Core;

namespace Shmup.Core
{
    // 1 回の遊びの入力を core の InputReplay に記録し、新しい Game を同じ刻みで進め直して終わりの状態を比べる。
    public static class Replays
    {
        public const string KitId = "shmup";

        // 進行に乱数を使わないので、記録の種は使わず 0 にする。
        public const ulong Seed = 0UL;

        public static InputReplayHeader Header(Content content, DateTime recordedAtUtc)
        {
            if (content == null)
            {
                throw new ArgumentNullException(nameof(content));
            }

            return new InputReplayHeader(KitId, GameHash.Content(content), content.Spec.StepsPerSecond, Seed, recordedAtUtc);
        }

        public static InputReplayRecorder<InputFrame> NewRecorder(Content content, DateTime recordedAtUtc)
        {
            return new InputReplayRecorder<InputFrame>(Header(content, recordedAtUtc), InputFrameBytes.Size, InputFrameBytes.Write);
        }

        public static InputReplay Finish(InputReplayRecorder<InputFrame> recorder, Game game)
        {
            if (recorder == null)
            {
                throw new ArgumentNullException(nameof(recorder));
            }

            return recorder.Finish(GameHash.State(game));
        }

        public static InputReplayPlayer<InputFrame> NewPlayer(InputReplay replay)
        {
            return new InputReplayPlayer<InputFrame>(replay, InputFrameBytes.Read);
        }

        // 入力の長さが違う記録はこのキットの形で書かれていないので、別のキットの記録として断る。
        public static InputReplayVerdict Check(InputReplay replay, Content content)
        {
            if (replay == null)
            {
                throw new ArgumentNullException(nameof(replay));
            }

            if (content == null)
            {
                throw new ArgumentNullException(nameof(content));
            }

            if (replay.InputBytes != InputFrameBytes.Size)
            {
                return InputReplayVerdict.OtherKit;
            }

            return replay.Check(KitId, GameHash.Content(content), content.Spec.StepsPerSecond);
        }

        public static ReplayResult Play(Content content, InputReplay replay)
        {
            var verdict = Check(replay, content);
            if (verdict != InputReplayVerdict.Playable)
            {
                return new ReplayResult(verdict, 0, replay.Header.FinalStateHash, 0UL, Outcome.None);
            }

            var game = new Game(content);
            var player = NewPlayer(replay);
            while (!game.IsOver && player.TryNext(out var input))
            {
                game.Step(input);
            }

            return Result(game, replay);
        }

        public static ReplayResult Result(Game game, InputReplay replay)
        {
            if (game == null)
            {
                throw new ArgumentNullException(nameof(game));
            }

            if (replay == null)
            {
                throw new ArgumentNullException(nameof(replay));
            }

            return new ReplayResult(InputReplayVerdict.Playable, game.Steps, replay.Header.FinalStateHash, GameHash.State(game), game.Outcome);
        }
    }
}
