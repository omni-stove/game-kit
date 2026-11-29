using System;
using GameKit.Core;
using UnityEngine;

namespace GameKit.Runtime
{
    public sealed class VolumeSettingsStore
    {
        public const string DefaultKey = "GameKit.VolumeSettings";

        public VolumeSettingsStore()
            : this(DefaultKey, VolumeSettings.Default)
        {
        }

        // 既定値を受け取るのは、どのデータ (チューニングの JSON など) から既定値を読むかはゲームが決めるため。
        public VolumeSettingsStore(VolumeSettings defaults)
            : this(DefaultKey, defaults)
        {
        }

        // キーを渡せるのは、テストで本物の設定を壊さないよう別のキーを使うため。
        public VolumeSettingsStore(string key, VolumeSettings defaults)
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
            Defaults = defaults ?? throw new ArgumentNullException(nameof(defaults));
        }

        public static event Action<string, VolumeSettings> Saved;

        public string Key { get; }

        public VolumeSettings Defaults { get; }

        public VolumeSettings Load()
        {
            if (!PlayerPrefs.HasKey(Key))
            {
                return Defaults;
            }

            // 同じキーに整数や小数が入っていると GetString は空文字を返し、壊れた値として初期値に戻る。
            var text = PlayerPrefs.GetString(Key, string.Empty);
            var settings = VolumeSettings.FromJson(text, Defaults, out var problems);
            foreach (var problem in problems)
            {
                Debug.LogWarning(VolumeSettingsLog.Problem(Key, problem));
            }

            return settings;
        }

        public void Save(VolumeSettings settings)
        {
            if (settings == null)
            {
                throw new ArgumentNullException(nameof(settings));
            }

            PlayerPrefs.SetString(Key, settings.ToJson());
            PlayerPrefs.Save();
            Saved?.Invoke(Key, settings);
        }

        public void Delete()
        {
            PlayerPrefs.DeleteKey(Key);
            PlayerPrefs.Save();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetOnPlay()
        {
            Saved = null;
        }
    }
}
