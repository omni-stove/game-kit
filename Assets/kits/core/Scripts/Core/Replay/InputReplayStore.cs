using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

namespace GameKit.Core
{
    // ISaveStorage は中身の一覧を返せないので、残している Id を古い順に並べた目次のスロットを別に持つ。
    // 本体を先に書いてから目次を書き、消すのは目次を書いた後にする。途中で落ちても、目次にある Id の本体が先に消えないようにするため。
    public sealed class InputReplayStore
    {
        public const string IndexSuffix = ".index";

        private const string _idFormat = "yyyyMMdd-HHmmss";

        private readonly ISaveStorage _storage;

        public InputReplayStore(ISaveStorage storage, string slotPrefix, int maxReplays = ReplaySpec.DefaultMaxReplays)
        {
            _storage = storage ?? throw new ArgumentNullException(nameof(storage));
            if (string.IsNullOrWhiteSpace(slotPrefix))
            {
                throw new ArgumentException("slotPrefix must not be empty", nameof(slotPrefix));
            }

            if (maxReplays < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(maxReplays), maxReplays, "maxReplays must be at least 1");
            }

            SlotPrefix = slotPrefix;
            MaxReplays = maxReplays;
        }

        public string SlotPrefix { get; }

        public int MaxReplays { get; }

        public string IndexSlot => SlotPrefix + IndexSuffix;

        public string SlotFor(string id)
        {
            if (!IsValidId(id))
            {
                throw new ArgumentException("an input replay id is letters, digits and '-' only", nameof(id));
            }

            return SlotPrefix + "-" + id;
        }

        // 古い順に並べる。
        public IReadOnlyList<string> Ids()
        {
            var ids = new List<string>();
            if (!_storage.TryRead(IndexSlot, out var text) || text == null)
            {
                return ids;
            }

            var seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (var line in text.Split('\n'))
            {
                var id = line.Trim();
                // 手で直された目次や途中で切れた行で一覧全体を失わないよう、読めない行だけを飛ばす。
                if (IsValidId(id) && seen.Add(id))
                {
                    ids.Add(id);
                }
            }

            return ids;
        }

        // 保存した Id を返す。数を MaxReplays に収めるよう、古いものから消す。
        public string Save(InputReplay replay)
        {
            if (replay == null)
            {
                throw new ArgumentNullException(nameof(replay));
            }

            var ids = new List<string>(Ids());
            var stem = replay.Header.RecordedAtUtc.ToString(_idFormat, CultureInfo.InvariantCulture);
            var id = stem;
            for (var n = 2; ids.Contains(id); n++)
            {
                id = stem + "-" + n.ToString(CultureInfo.InvariantCulture);
            }

            _storage.Write(SlotFor(id), InputReplayFile.ToText(replay));
            ids.Add(id);
            var pruned = new List<string>();
            while (ids.Count > MaxReplays)
            {
                pruned.Add(ids[0]);
                ids.RemoveAt(0);
            }

            WriteIndex(ids);
            foreach (var old in pruned)
            {
                _storage.Delete(SlotFor(old));
            }

            return id;
        }

        // 壊れたものは例外にせず Corrupt で返す。一つの壊れた記録で一覧全体を出せなくしないため。
        public InputReplayRead Read(string id, string kitId, ulong contentHash, int stepsPerSecond)
        {
            if (!IsValidId(id) || !_storage.TryRead(SlotFor(id), out var text) || text == null)
            {
                return InputReplayRead.Missing;
            }

            InputReplay replay;
            try
            {
                replay = InputReplayFile.FromText(text);
            }
            catch (InvalidDataException e)
            {
                return InputReplayRead.Corrupt(e.Message);
            }

            return InputReplayRead.Checked(replay, kitId, contentHash, stepsPerSecond);
        }

        public bool Delete(string id)
        {
            var ids = new List<string>(Ids());
            if (!ids.Remove(id))
            {
                return false;
            }

            WriteIndex(ids);
            _storage.Delete(SlotFor(id));
            return true;
        }

        private void WriteIndex(List<string> ids)
        {
            var text = new StringBuilder();
            foreach (var id in ids)
            {
                text.Append(id).Append('\n');
            }

            _storage.Write(IndexSlot, text.ToString());
        }

        private static bool IsValidId(string id)
        {
            if (string.IsNullOrEmpty(id) || id.Length > InputReplayFile.MaxTextLength)
            {
                return false;
            }

            foreach (var c in id)
            {
                if (!((c >= '0' && c <= '9') || (c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z') || c == '-'))
                {
                    return false;
                }
            }

            return true;
        }
    }
}
