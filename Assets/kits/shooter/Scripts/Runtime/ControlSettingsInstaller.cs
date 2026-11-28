using GameKit.Core;
using GameKit.Runtime;
using Shooter.Core;
using UnityEngine;

namespace Shooter.Runtime
{
    // GameKit.Runtime の AppliedControlSettings はシューターの値も演出も知らないので、ここで渡す。
    public static class ControlSettingsInstaller
    {
        public static AppliedControlSettingsOptions Options { get; } =
            new AppliedControlSettingsOptions(ShooterControlSettings.Format, ApplyPresentation);

        public static ControlSettingsStore CreateStore(string key = ControlSettingsStore.DefaultKey)
        {
            return new ControlSettingsStore(key, ShooterControlSettings.Format);
        }

        public static void Install()
        {
            AppliedControlSettings.Configure(Options);
        }

        // 演出の倍率と血の表示は、プレイヤーが作り直されても保たれるよう各演出が全体で持つので、Changed の購読ではなく入れるたびに入れる。
        public static void ApplyPresentation(ControlSettings settings)
        {
            var shooter = settings.Shooter();
            CameraShake.GlobalMultiplier = settings.CameraShakeIntensity;
            ViewmodelMotion.GlobalMultiplier = shooter.ViewmodelMotionIntensity;
            BloodPresenter.BloodEnabled = shooter.ShowBlood;
        }

        // AppliedControlSettings は BeforeSceneLoad で保存した設定を読むので、その前の AfterAssembliesLoaded で渡す。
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
