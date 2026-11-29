using System;
using UnityEngine;

namespace TopDown.Runtime
{
    // ブートストラップの差し替えの欄に入れる JSON の組。空の欄はキットの Resources/TopDown のファイルを読む。
    // 同じ Resources のパスにゲームの JSON を置かせないのは、同じパスのファイルが 2 つあると Resources.Load がどちらを返すか決まらないため。
    public sealed class TopDownFiles
    {
        public TextAsset Tuning { get; set; }

        public TextAsset Stamina { get; set; }

        public TextAsset Enemies { get; set; }

        public TextAsset Behaviors { get; set; }

        public TextAsset Rooms { get; set; }

        public TextAsset InputActions { get; set; }

        // 見つからないファイルは空の欄のままにし、キットのファイルを読ませる。
        public static TopDownFiles FromResources(string folder)
        {
            if (string.IsNullOrWhiteSpace(folder))
            {
                throw new ArgumentException("the Resources folder must not be empty", nameof(folder));
            }

            var root = folder.Replace('\\', '/').TrimEnd('/') + "/";
            return new TopDownFiles
            {
                Tuning = Resources.Load<TextAsset>(root + TopDownResources.TuningFile),
                Stamina = Resources.Load<TextAsset>(root + TopDownResources.StaminaFile),
                Enemies = Resources.Load<TextAsset>(root + TopDownResources.EnemiesFile),
                Behaviors = Resources.Load<TextAsset>(root + TopDownResources.BehaviorsFile),
                Rooms = Resources.Load<TextAsset>(root + TopDownResources.RoomsFile),
                InputActions = Resources.Load<TextAsset>(root + TopDownResources.InputActionsFile),
            };
        }
    }
}
