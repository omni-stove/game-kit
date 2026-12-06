using UnityEngine;

namespace Shooter.Runtime
{
    // 一人称の武器の動きを足す部品は、どれも同じ設定を読み、ViewmodelPresenter の体に付く。
    public static class ViewmodelHandling
    {
        public static void AttachIfEnabled(ViewmodelPresenter presenter)
        {
            if (presenter == null)
            {
                return;
            }

            var settings = ViewmodelHandlingSettings.Load();
            if (settings != null)
            {
                Attach<ViewmodelRunHold>(presenter, settings.SwingsOnMove);
                Attach<ViewmodelWallClearance>(presenter, settings.ClearsWalls);
                Attach<ViewmodelReloadPose>(presenter, settings.LowersOnReload);
            }

            var arms = FirstPersonArmsSettings.Load();
            Attach<FirstPersonArms>(presenter, arms != null && arms.ArmsPrefab != null);
        }

        internal static ViewmodelHandlingSettings Resolve(ViewmodelHandlingSettings assigned, ref ViewmodelHandlingSettings owned)
        {
            var resolved = assigned != null ? assigned : ViewmodelHandlingSettings.Load();
            if (resolved != null)
            {
                return resolved;
            }

            if (owned == null)
            {
                owned = ScriptableObject.CreateInstance<ViewmodelHandlingSettings>();
                owned.hideFlags = HideFlags.DontSave;
            }

            return owned;
        }

        internal static void DestroyOwned(Object owned)
        {
            if (owned == null)
            {
                return;
            }

            if (Application.isPlaying)
            {
                Object.Destroy(owned);
            }
            else
            {
                Object.DestroyImmediate(owned);
            }
        }

        private static void Attach<T>(ViewmodelPresenter presenter, bool enabled)
            where T : Component
        {
            if (enabled && presenter.GetComponent<T>() == null)
            {
                presenter.gameObject.AddComponent<T>();
            }
        }
    }
}
