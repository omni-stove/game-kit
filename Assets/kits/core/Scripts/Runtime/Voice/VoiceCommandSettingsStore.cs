using System;
using UnityEngine;

namespace GameKit.Runtime
{
    public sealed class VoiceCommandSettingsStore
    {
        public const string DefaultKey = "GameKit.VoiceCommandSettings";

        // キーを渡せるのは、テストで本物の設定を壊さないよう別のキーを使うため。
        public VoiceCommandSettingsStore(string key = DefaultKey)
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

        public static event Action<string, VoiceCommandSettings> Saved;

        public string Key { get; }

        public VoiceCommandSettings Defaults => VoiceCommandSettings.Default;

        public VoiceCommandSettings Load()
        {
            if (!PlayerPrefs.HasKey(Key))
            {
                return Defaults;
            }

            // 同じキーに整数や小数が入っていると GetString は空文字を返し、壊れた値として初期値に戻る
            var text = PlayerPrefs.GetString(Key, string.Empty);
            var settings = VoiceCommandSettings.FromJson(text, out var problems);
            foreach (var problem in problems)
            {
                Debug.LogWarning(VoiceCommandLog.Tag + " voice command settings '" + Key + "': " + problem + "; using the default value");
            }

            return settings;
        }

        public void Save(VoiceCommandSettings settings)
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
