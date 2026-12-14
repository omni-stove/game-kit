using System;
using System.Collections.Generic;
using GameKit.Core;
using UnityEngine;

namespace GameKit.Runtime
{
    // 持ち物の山の並びだけを保存する。山をどう重ねて入れるか (Stash) は保存先に関わらず同じなので、ここでは並びを読み書きするだけにする。
    public sealed class StashStore
    {
        public const string DefaultKey = "GameKit.Stash";

        // シューターキットにあった頃の版はこのキーに保存していた。
        public const string LegacyDefaultKey = "Shooter.Stash";

        public const string BrokenSuffix = ".broken";

        public StashStore()
            : this(DefaultKey, LegacyDefaultKey)
        {
        }

        // キーを渡せるのは、テストで本物の持ち物庫を壊さないよう別のキーを使うため。古いキーを渡さなければ移し替えはしない。
        public StashStore(string key, string legacyKey = null)
        {
            if (key == null)
            {
                throw new ArgumentNullException(nameof(key));
            }

            if (key.Length == 0)
            {
                throw new ArgumentException("key must not be empty", nameof(key));
            }

            if (legacyKey != null && legacyKey.Length == 0)
            {
                throw new ArgumentException("legacyKey must not be empty", nameof(legacyKey));
            }

            if (string.Equals(legacyKey, key, StringComparison.Ordinal))
            {
                throw new ArgumentException("legacyKey must differ from key", nameof(legacyKey));
            }

            Key = key;
            LegacyKey = legacyKey;
        }

        public string Key { get; }

        public string LegacyKey { get; }

        public string BrokenKey => Key + BrokenSuffix;

        public bool HasSave => PlayerPrefs.HasKey(Key) || HasLegacySave;

        private bool HasLegacySave => LegacyKey != null && PlayerPrefs.HasKey(LegacyKey);

        // 新しいキーに何も無いときだけ古いキーの中身を移す。両方にあれば新しいキーを正とし、古いキーには触れない。
        public bool MoveLegacySave()
        {
            if (PlayerPrefs.HasKey(Key) || !HasLegacySave)
            {
                return false;
            }

            PlayerPrefs.SetString(Key, PlayerPrefs.GetString(LegacyKey, string.Empty));
            // 古いキーを残すと、Delete の後や新しいキーが消えたときに前の版の持ち物が戻ってくるので消す。
            PlayerPrefs.DeleteKey(LegacyKey);
            PlayerPrefs.Save();
            Debug.Log(StashLog.MovedSave(LegacyKey, Key));
            return true;
        }

        // 保存が無いときと読めないときは false を返し、呼ぶ側が最初の持ち物から始める。
        public bool TryLoad(int capacity, out IReadOnlyList<StashEntry> stacks)
        {
            SpecGuard.AtLeast(capacity, 1, nameof(capacity));
            stacks = null;
            MoveLegacySave();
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
            if (LegacyKey != null)
            {
                PlayerPrefs.DeleteKey(LegacyKey);
                PlayerPrefs.DeleteKey(LegacyKey + BrokenSuffix);
            }

            PlayerPrefs.Save();
        }
    }
}
