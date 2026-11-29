using System;
using System.Collections.Generic;

namespace GameKit.Core
{
    public sealed class SceneTransitionSpec
    {
        public const float DefaultFadeOutSeconds = 0.3f;
        public const float DefaultFadeInSeconds = 0.3f;
        public const float DefaultMinimumLoadingSeconds = 1f;

        // どのシーンがあるかはゲームが決めるので、キットは空の表を既定にする。
        public static IReadOnlyList<SceneEntry> DefaultScenes { get; } = Array.Empty<SceneEntry>();

        public static SceneTransitionSpec Default { get; } = new SceneTransitionSpec();

        public SceneTransitionSpec(
            float fadeOutSeconds = DefaultFadeOutSeconds,
            float fadeInSeconds = DefaultFadeInSeconds,
            float minimumLoadingSeconds = DefaultMinimumLoadingSeconds,
            IReadOnlyList<SceneEntry> scenes = null)
        {
            FadeOutSeconds = SpecGuard.NonNegativeFinite(fadeOutSeconds, nameof(fadeOutSeconds));
            FadeInSeconds = SpecGuard.NonNegativeFinite(fadeInSeconds, nameof(fadeInSeconds));
            MinimumLoadingSeconds = SpecGuard.NonNegativeFinite(minimumLoadingSeconds, nameof(minimumLoadingSeconds));

            // 渡された一覧をそのまま持たないのは、渡した側が後で書き換えると表まで変わってしまうため。
            Scenes = scenes == null ? DefaultScenes : SpecLists.UniqueById(scenes, s => s.Id, nameof(scenes));
        }

        public float FadeOutSeconds { get; }

        public float FadeInSeconds { get; }

        // 読み込みがすぐ終わってもロード画面を一瞬で消さず、この秒数は読み込みの段階に留める。画面がちらつくだけにならないようにするため。
        public float MinimumLoadingSeconds { get; }

        public IReadOnlyList<SceneEntry> Scenes { get; }

        public SceneEntry Find(string id)
        {
            return SpecLists.FindById(Scenes, s => s.Id, id);
        }

        // 暗転・明転・最低の時間はロード画面を見せるための長さなので、見せる画面が無いときは待たずに切り替える。
        public SceneTransitionSpec WithoutScreen()
        {
            return new SceneTransitionSpec(0f, 0f, 0f, Scenes);
        }
    }
}
