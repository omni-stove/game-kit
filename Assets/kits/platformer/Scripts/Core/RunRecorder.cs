using System;
using GameKit.Core;

namespace Platformer.Core
{
    // 始めからゴールまでの 1 回の入力を記録する。Continue は入力ではないので、刻みの間に印 (ContinueMark) として入れる。
    // 再生は保存先を持たない Game で行い、セーブはその Game の中にしか残らない。その回で書いたセーブとは別のセーブへ戻った回は、
    // 入力だけでは同じ所へ戻れないので捨てる。
    public sealed class RunRecorder : IDisposable
    {
        public const string KitId = "platformer";

        public const int ContinueMark = 1;

        private readonly Game _game;
        private readonly InputReplayRecorder<InputFrame> _recorder;

        // その回で最後に書けたセーブの文。まだ書いていなければ null で、そのときに戻れるのは始めだけ。
        private string _runSave;

        // 書けなかったセーブも再生の Game には残るので、次に書けるまでは Continue で戻る先が食い違う。
        private bool _saveLost;
        private bool _detached;

        public RunRecorder(Game game, ulong contentHash, int seed, DateTime startedAtUtc)
        {
            _game = game ?? throw new ArgumentNullException(nameof(game));
            var header = new InputReplayHeader(KitId, contentHash, game.Spec.StepsPerSecond, SeedBits(seed), startedAtUtc);
            _recorder = new InputReplayRecorder<InputFrame>(header, InputFrameBytes.Size, InputFrameBytes.Write);
            _game.Saved += OnSaved;
            _game.SaveFailed += OnSaveFailed;
            _game.Continued += OnContinued;
        }

        public Game Game => _game;

        public int StepCount => _recorder.StepCount;

        // 捨てた回は、ゴールしても記録を返さない。
        public bool IsDiscarded { get; private set; }

        public bool IsFinished => _recorder.IsFinished;

        // 記録の頭は符号の無い数で持つので、負の種もビットのまま入れて SeedOf で戻す。
        public static ulong SeedBits(int seed)
        {
            return unchecked((uint)seed);
        }

        public static int SeedOf(InputReplayHeader header)
        {
            if (header == null)
            {
                throw new ArgumentNullException(nameof(header));
            }

            return unchecked((int)(uint)header.Seed);
        }

        // Game.Step と同じ入力を、Game.Step の直前に渡す。進まなかった刻みは渡さない。
        public void Record(InputFrame input)
        {
            if (IsDiscarded || _recorder.IsFinished)
            {
                return;
            }

            _recorder.Record(input);
        }

        // 勝っていない回と捨てた回は null を返す。
        public InputReplay Finish()
        {
            if (IsDiscarded || _recorder.IsFinished || _game.Outcome != Outcome.Won)
            {
                return null;
            }

            var replay = _recorder.Finish(GameHash.Of(_game).Value);
            Dispose();
            return replay;
        }

        public void Dispose()
        {
            if (_detached)
            {
                return;
            }

            _detached = true;
            _game.Saved -= OnSaved;
            _game.SaveFailed -= OnSaveFailed;
            _game.Continued -= OnContinued;
        }

        private void OnSaved(Progress progress)
        {
            _runSave = ProgressJson.Write(progress);
            _saveLost = false;
        }

        private void OnSaveFailed(Progress progress)
        {
            _saveLost = true;
        }

        // Continue が戻った先 (LastSave) が、その回で書いたセーブと同じなら再生でも同じ所へ戻れる。
        // 書けなかったセーブや、前からあるセーブに戻ったときは、保存先を持たない再生の Game とは戻る先が食い違う。
        private void OnContinued()
        {
            if (IsDiscarded || _recorder.IsFinished)
            {
                return;
            }

            var returnedTo = _game.LastSave == null ? null : ProgressJson.Write(_game.LastSave);
            if (_saveLost || !string.Equals(returnedTo, _runSave, StringComparison.Ordinal))
            {
                IsDiscarded = true;
                return;
            }

            _recorder.Mark(ContinueMark);
        }
    }
}
