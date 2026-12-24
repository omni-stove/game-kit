using System;
using GameKit.Core;

namespace Platformer.Core
{
    // 記録を、保存先とログを渡さない 2 つ目の Game で流し直す。保存先を渡さないのは、ゴーストのセーブで遊ぶ人のセーブを書き換えないため。
    // ゴーストの Game は遊ぶ人の Game と何も分け合わないので、当たり・敵・セーブに触れない。
    public sealed class GhostRun
    {
        private readonly InputReplayPlayer<InputFrame> _player;

        public GhostRun(Content content, InputReplay replay)
        {
            if (content == null)
            {
                throw new ArgumentNullException(nameof(content));
            }

            Replay = replay ?? throw new ArgumentNullException(nameof(replay));
            if (replay.InputBytes != InputFrameBytes.Size)
            {
                throw new ArgumentException(
                    "the replay holds " + replay.InputBytes + "-byte inputs but a platformer input is " + InputFrameBytes.Size + " bytes", nameof(replay));
            }

            Game = new Game(content, null, Game.DefaultSaveSlot, null, RunRecorder.SeedOf(replay.Header));
            _player = new InputReplayPlayer<InputFrame>(replay, InputFrameBytes.Read);
        }

        public InputReplay Replay { get; }

        public Game Game { get; }

        public int Step => _player.Step;

        public bool IsEnded => _player.IsEnded;

        // 流し終えて、終わりの状態が記録と同じになったか。流し終えるまでは false。
        public bool Matches => IsEnded && GameHash.Of(Game).Value == Replay.Header.FinalStateHash;

        // 遊ぶ人の Game が 1 刻み進むたびに 1 度呼ぶ。印 (Continue) は、その刻みの入力より先に受ける。
        public bool Advance()
        {
            while (_player.TryTakeMark(out var mark))
            {
                if (mark == RunRecorder.ContinueMark)
                {
                    Game.Continue();
                }
            }

            if (!_player.TryNext(out var input))
            {
                return false;
            }

            Game.Step(input);
            return true;
        }

        // 記録の終わりまで流し、進めた刻みの数を返す。
        public int RunToEnd()
        {
            var steps = 0;
            while (Advance())
            {
                steps++;
            }

            return steps;
        }
    }
}
