using System;
using GameKit.Core;
using UnityEngine;

namespace GameKit.Runtime
{
    public sealed class GraphicsSettingsStore
    {
        // シューターのキットから移した型なので、前の版で保存した設定を読めるよう鍵はそのときのまま残す。
        public const string DefaultKey = "Shooter.GraphicsSettings";

        // 既定値を受け取るのは、どのデータ (チューニングの JSON など) から既定値を読むかはゲームが決めるため。
        public GraphicsSettingsStore(GraphicsSettings defaults)
            : this(DefaultKey, defaults)
        {
        }

        // キーを渡せるのは、テストで本物の設定を壊さないよう別のキーを使うため。
        public GraphicsSettingsStore(string key, GraphicsSettings defaults)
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

        public static event Action<string, GraphicsSettings> Saved;

        public string Key { get; }

        public GraphicsSettings Defaults { get; }

        public GraphicsSettings Load()
        {
            if (!PlayerPrefs.HasKey(Key))
            {
                return Defaults;
            }

            // 同じキーに整数や小数が入っていると GetString は空文字を返し、壊れた値として初期値に戻る。
            var text = PlayerPrefs.GetString(Key, string.Empty);
            var settings = GraphicsSettings.FromJson(text, Defaults, out var problems);
            foreach (var problem in problems)
            {
                Debug.LogWarning(GraphicsSettingsLog.Problem(Key, problem));
            }

            return settings;
        }

        public void Save(GraphicsSettings settings)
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
