using System;
using GameKit.Core;
using UnityEngine;

namespace GameKit.Runtime
{
    // 台帳を ISaveStorage に置くのは、キャンペーンやプロフィールと同じ保存先 (手元のファイル、クラウド同期を挟むもの) をそのまま使えるようにするため。
    public sealed class WorldStateStore : IWorldStateSource
    {
        public const string LogTag = "[Save]";

        private readonly ISaveStorage _storage;
        private readonly Action<string> _warn;

        // 警告の出し先を渡せるのは、テストで壊れた保存の警告を拾うため。
        public WorldStateStore(ISaveStorage storage, string slot = WorldStateLedger.DefaultSlot, Action<string> warn = null)
        {
            _storage = storage ?? throw new ArgumentNullException(nameof(storage));
            FileSaveStorage.ValidateSlot(slot);
            Slot = slot;
            _warn = warn ?? (message => Debug.LogWarning(message));
            WorldState = new WorldStateLedger();
            Reload();
        }

        public string Slot { get; }

        public WorldStateLedger WorldState { get; }

        // 読めない保存は記録無しと読み、消さずに残す。次に Save するまで元のファイルを調べられるようにするため。
        public void Reload()
        {
            WorldState.Clear();
            if (!_storage.TryRead(Slot, out var text))
            {
                return;
            }

            WorldStateLedger loaded;
            try
            {
                loaded = WorldStateLedger.FromJson(text);
            }
            catch (FormatException e)
            {
                _warn($"{LogTag} ワールドの状態のセーブ slot={Slot} を読めないため、記録無しとして始めます: {e.Message}");
                return;
            }

            foreach (var entry in loaded.Entries)
            {
                WorldState.Set(entry.SceneId, entry.ObjectId, entry.State);
            }
        }

        public void Save()
        {
            _storage.Write(Slot, WorldState.ToJson());
        }

        public void Delete()
        {
            _storage.Delete(Slot);
            WorldState.Clear();
        }
    }
}
