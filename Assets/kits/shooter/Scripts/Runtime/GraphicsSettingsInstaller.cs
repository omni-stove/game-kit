using GameKit.Runtime;
using Shooter.Core;
using UnityEngine;

namespace Shooter.Runtime
{
    // GameKit.Runtime の AppliedGraphicsSettings はシューターの NetStartup も KitTuning も知らないので、ここで渡す。
    public static class GraphicsSettingsInstaller
    {
        // 実行の種類を引数で受けるのは、Edit Mode のテストが専用サーバーや画面の無いクライアントのときの値を確かめられるようにするため。
        public static AppliedGraphicsOptions OptionsFor(bool isEditor, bool isBatchMode, bool isDedicatedServer)
        {
            var headless = NetStartup.IsHeadlessPlayer(isEditor, isBatchMode, isDedicatedServer);
            return new AppliedGraphicsOptions(() => KitTuning.Graphics, () => headless, isDedicatedServer);
        }

        public static void Install()
        {
            AppliedGraphicsSettings.Configure(OptionsFor(Application.isEditor, Application.isBatchMode, NetStartup.IsDedicatedServerBuild));
        }

        // AppliedGraphicsSettings は BeforeSceneLoad で保存した設定を読むので、その前の AfterAssembliesLoaded で渡す。
#if UNITY_EDITOR
        [UnityEditor.InitializeOnLoadMethod]
#endif
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterAssembliesLoaded)]
        private static void InstallOnLoad()
        {
            Install();
        }
    }
}
