using System;
using System.Collections.Generic;
using System.IO;
using GameKit.Core;

namespace Platformer.Core
{
    // 一番速くゴールした記録を 1 本だけ残す。速さは刻みの数で比べ、同じ数なら先に残した方を残す。
    // 保存先が null なら、記録はこの BestRun の中にだけ残る。
    public sealed class BestRun
    {
        public const string SlotSuffix = ".ghost";

        public const int KeptRuns = 1;

        private readonly InputReplayStore _store;
        private readonly Action<string> _log;

        public BestRun(ISaveStorage storage, string saveSlot, Action<string> log = null)
        {
            var slot = SpecGuard.RequiredReferenceId(saveSlot, nameof(saveSlot));
            _store = storage == null ? null : new InputReplayStore(storage, slot + SlotSuffix, KeptRuns);
            _log = log;
        }

        public InputReplay Best { get; private set; }

        public string SlotPrefix => _store?.SlotPrefix;

        // 違うキット・違う JSON・違う刻みの記録は、同じ入力で同じ進みにならないので読まない。
        public InputReplay Load(ulong contentHash, int stepsPerSecond)
        {
            Best = null;
            if (_store == null)
            {
                return null;
            }

            IReadOnlyList<string> ids;
            InputReplayRead read;
            try
            {
                ids = _store.Ids();
                if (ids.Count == 0)
                {
                    return null;
                }

                read = _store.Read(ids[ids.Count - 1], RunRecorder.KitId, contentHash, stepsPerSecond);
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                Write(Log.GhostUnreadable(e.Message));
                return null;
            }

            switch (read.Status)
            {
                case InputReplayReadStatus.Found:
                    Best = read.Replay;
                    Write(Log.GhostLoaded(Best.StepCount, Best.Header.DurationSeconds));
                    break;
                case InputReplayReadStatus.Corrupt:
                    Write(Log.GhostUnreadable(read.Problem));
                    break;
                case InputReplayReadStatus.Missing:
                    break;
                default:
                    Write(Log.GhostOutdated(read.Status.ToString()));
                    break;
            }

            return Best;
        }

        // 残したら true。遅いか同じ速さの記録は、前の記録を上書きしない。保存先に書けなくても、この BestRun の中には残す。
        public bool Offer(InputReplay replay)
        {
            if (replay == null)
            {
                throw new ArgumentNullException(nameof(replay));
            }

            if (Best != null && replay.StepCount >= Best.StepCount)
            {
                Write(Log.GhostKeptFaster(replay.StepCount, Best.StepCount));
                return false;
            }

            Best = replay;
            if (_store != null)
            {
                try
                {
                    _store.Save(replay);
                }
                catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
                {
                    Write(Log.GhostSaveFailed(e.Message));
                    return true;
                }
            }

            Write(Log.GhostSaved(replay.StepCount, replay.Header.DurationSeconds));
            return true;
        }

        private void Write(string line)
        {
            _log?.Invoke(line);
        }
    }
}
