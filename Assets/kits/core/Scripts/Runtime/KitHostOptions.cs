using System;
using GameKit.Core;
using UnityEngine.InputSystem;

namespace GameKit.Runtime
{
    public sealed class KitHostOptions
    {
        // Pause の操作を渡されなかったとき、マップの中から引くアクションの名前。Unity の既定の Input Actions には無いので、見つからなければ SettingsMenuScreen の既定のキーだけで開く。
        public const string DefaultPauseActionName = "Pause";

        // keyPrefix に既定値を置かないのは、キット同士で音量や割り当ての保存が混ざらないようにするため。
        // actions が null なら InputSystem.actions を使う。pause が null なら mapName のマップから DefaultPauseActionName を引く。
        // telemetry は同意を得た記録係をゲームが作って渡すときだけ渡す。null ならクラッシュを拾わない。
        public KitHostOptions(
            string keyPrefix,
            InputActionAsset actions = null,
            string mapName = PlayerBindingsOptions.DefaultMapName,
            InputAction pause = null,
            KitHostParts parts = KitHostParts.All,
            TelemetryRecorder telemetry = null)
        {
            if (string.IsNullOrWhiteSpace(keyPrefix))
            {
                throw new ArgumentException("a settings key prefix such as the kit name is required", nameof(keyPrefix));
            }

            if (string.IsNullOrWhiteSpace(mapName))
            {
                throw new ArgumentException("an action map name such as Player is required", nameof(mapName));
            }

            if ((parts & ~KitHostParts.All) != 0)
            {
                throw new ArgumentOutOfRangeException(nameof(parts), parts, "unknown kit host parts");
            }

            KeyPrefix = keyPrefix.Trim();
            Actions = actions;
            MapName = mapName.Trim();
            Pause = pause;
            Parts = parts;
            Telemetry = telemetry;
        }

        public string KeyPrefix { get; }

        public InputActionAsset Actions { get; }

        public string MapName { get; }

        public InputAction Pause { get; }

        public KitHostParts Parts { get; }

        public TelemetryRecorder Telemetry { get; }

        public bool Uses(KitHostParts part)
        {
            return (Parts & part) == part;
        }

        public KitHostOptions Without(KitHostParts parts)
        {
            return new KitHostOptions(KeyPrefix, Actions, MapName, Pause, Parts & ~parts, Telemetry);
        }
    }
}
