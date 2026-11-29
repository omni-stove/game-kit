using UnityEngine;

namespace GameKit.Runtime.Universal
{
    public static class UniversalRenderScaleInstaller
    {
        private static UniversalRenderScaleTarget _target;

        // 設定を読んで入れる BeforeSceneLoad より前に入れる。ゲームが自分の入れ先を先に入れていたら、それを残す。
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Install()
        {
            _target ??= new UniversalRenderScaleTarget();
            if (AppliedGraphicsSettings.RenderScaleTarget == null)
            {
                AppliedGraphicsSettings.RenderScaleTarget = _target;
            }

            // エディターでは Play を止めたときにも quitting が来る。書き換えたアセットをそのまま保存させないよう、ここで戻す。
            Application.quitting -= RestoreOnQuit;
            Application.quitting += RestoreOnQuit;
        }

        private static void RestoreOnQuit()
        {
            _target?.Restore();
        }
    }
}
