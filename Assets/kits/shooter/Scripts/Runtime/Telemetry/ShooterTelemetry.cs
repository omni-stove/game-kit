using GameKit.Core;
using GameKit.Runtime;
using Shooter.Core;
using UnityEngine;

namespace Shooter.Runtime
{
    // core の TelemetryHost に、shooter の設定の置き場所と試合の状態の signal を渡す。
    public static class ShooterTelemetry
    {
        public static TelemetrySpec LoadSpec()
        {
            return KitTuning.Load(c => c.TelemetryTuning, TelemetryJson.ResourcePath, TelemetryJson.Parse, TelemetrySpec.Default);
        }

        public static ClientTelemetry CreateDefault()
        {
            return ClientTelemetry.CreateDefault(LoadSpec(), GameSignals.ModeStatus);
        }

        public static TelemetryHost Install()
        {
            return TelemetryHost.Install(CreateDefault);
        }

        // 専用サーバーの記録はサーバーが持つ。ここで足すと送り元が client の行が混ざるため、サーバーのビルドでは置かない
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void InstallOnLoad()
        {
            if (NetStartup.IsDedicatedServerBuild)
            {
                return;
            }

            Install();
        }
    }
}
