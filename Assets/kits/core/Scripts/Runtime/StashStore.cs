using System;
using System.Collections.Generic;
using GameKit.Core;
using UnityEngine;

namespace GameKit.Runtime
{
    // 持ち物の山の並びだけを保存する。山をどう重ねて入れるか (持ち物庫の型) はキットが持つので、ここでは並びを読み書きするだけにする。
    public sealed class StashStore
    {
        public const string DefaultKey = "Shooter.Stash";

        public const string BrokenSuffix = ".broken";

        // キーを渡せるのは、テストで本物の持ち物庫を壊さないよう別のキーを使うため。
        public StashStore(string key = DefaultKey)
        {
            if (key == null)
            {
                throw new ArgumentNullException(nameof(key));
            }

            if (key.Length == 0)
            {
                throw new ArgumentException("key must not be empty", nameof(key));
            }

            Key = key;
        }

        public string Key { get; }

        public string BrokenKey => Key + BrokenSuffix;

        public bool HasSave => PlayerPrefs.HasKey(Key);

        // 保存が無いときと読めないときは false を返し、呼ぶ側が最初の持ち物から始める。
        public bool TryLoad(int capacity, out IReadOnlyList<StashEntry> stacks)
        {
            SpecGuard.AtLeast(capacity, 1, nameof(capacity));
            stacks = null;
            if (!PlayerPrefs.HasKey(Key))
            {
                return false;
            }

            var text = PlayerPrefs.GetString(Key, string.Empty);
            var read = StashSave.FromJson(text, out var problem);
            if (read == null)
            {
                // 次の保存で読めなかった中身が上書きされると直す手が無くなるので、別のキーに写してから始め直す。
                PlayerPrefs.SetString(BrokenKey, text);
                PlayerPrefs.Save();
                Debug.LogWarning(StashLog.BrokenSave(Key, BrokenKey, problem));
                return false;
            }

            if (read.Count > capacity)
            {
                Debug.LogWarning(StashLog.OverCapacity(Key, read.Count, capacity));
            }

            stacks = read;
            return true;
        }

        public void Save(IReadOnlyList<StashEntry> stacks)
        {
            if (stacks == null)
            {
                throw new ArgumentNullException(nameof(stacks));
            }

            PlayerPrefs.SetString(Key, StashSave.ToJson(stacks));
            PlayerPrefs.Save();
        }

        public void Delete()
        {
            PlayerPrefs.DeleteKey(Key);
            PlayerPrefs.DeleteKey(BrokenKey);
            PlayerPrefs.Save();
        }
    }
}
