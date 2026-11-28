using System;
using GameKit.Core;

namespace GameKit.Samples.Minimal
{
    public sealed class MinimalRecordStore
    {
        public const string DefaultSlot = "minimal-record";

        private readonly ISaveStorage _storage;
        private readonly Action<string> _warn;

        public MinimalRecordStore(ISaveStorage storage, string slot = DefaultSlot, Action<string> warn = null)
        {
            _storage = storage ?? throw new ArgumentNullException(nameof(storage));
            if (string.IsNullOrWhiteSpace(slot))
            {
                throw new ArgumentException("slot must not be empty", nameof(slot));
            }

            Slot = slot;
            _warn = warn;
        }

        public string Slot { get; }

        // 壊れた保存で遊べなくならないよう、読めなければ警告して記録無しから始める。次に保存したときに上書きする。
        public MinimalRecord Load()
        {
            if (!_storage.TryRead(Slot, out var text))
            {
                return MinimalRecord.Empty;
            }

            try
            {
                return MinimalRecord.FromJson(text);
            }
            catch (FormatException e)
            {
                _warn?.Invoke("save slot '" + Slot + "' could not be read; starting from no record: " + e.Message);
                return MinimalRecord.Empty;
            }
        }

        public void Save(MinimalRecord record)
        {
            if (record == null)
            {
                throw new ArgumentNullException(nameof(record));
            }

            _storage.Write(Slot, record.ToJson());
        }

        public void Delete()
        {
            _storage.Delete(Slot);
        }
    }
}
