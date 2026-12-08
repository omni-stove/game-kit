using System;
using GameKit.Core;
using UnityEngine;

namespace GameKit.Runtime
{
    public sealed class ControlSettingsStore
    {
        // シューターのキットから移した型なので、前の版で保存した設定を読めるよう鍵はそのときのまま残す。
        public const string DefaultKey = "Shooter.ControlSettings";

        // キーを渡せるのは、テストで本物の設定を壊さないよう別のキーを使うため。
        // ゲームの形式を受け取るのは、ControlSettings の "game" に何を持つかはゲームが決めるため。null なら Game の無い設定を読み書きする。
        // 既定値を受け取るのは、どのデータ (チューニングの JSON など) から範囲と既定値を読むかはゲームが決めるため。null ならキットの既定値を使う。
        public ControlSettingsStore(string key = DefaultKey, IGameControlSettingsFormat game = null, ControlSettings defaults = null)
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
            Game = game;
            var kitDefaults = defaults ?? ControlSettings.Default;
            Defaults = game == null ? kitDefaults.WithGame(null)
                : kitDefaults.Game == null ? kitDefaults.WithGame(game.Defaults)
                : kitDefaults;
        }

        public string Key { get; }

        public IGameControlSettingsFormat Game { get; }

        public ControlSettings Defaults { get; }

        public ControlSettings Load()
        {
            if (!PlayerPrefs.HasKey(Key))
            {
                return Defaults;
            }

            // 同じキーに整数や小数が入っていると GetString は空文字を返し、壊れた値として初期値に戻る。
            var text = PlayerPrefs.GetString(Key, string.Empty);
            var settings = ControlSettings.FromJson(text, Defaults, Game, out var problems);
            foreach (var problem in problems)
            {
                Debug.LogWarning(ControlSettingsLog.Problem(Key, problem));
            }

            return settings;
        }

        public void Save(ControlSettings settings)
        {
            if (settings == null)
            {
                throw new ArgumentNullException(nameof(settings));
            }

            PlayerPrefs.SetString(Key, settings.ToJson());
            PlayerPrefs.Save();
        }

        public void Delete()
        {
            PlayerPrefs.DeleteKey(Key);
            PlayerPrefs.Save();
        }
    }
}
