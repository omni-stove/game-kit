using System;

namespace Shooter.Core
{
    // メニューから移るシーンを、シーンの表 (SceneTransitionSpec) の Id で持つ。シーンを動かしたり名前を変えたりしても、表を書き換えるだけで済ませるため。
    public sealed class MenuScenes
    {
        public static MenuScenes Default { get; } = new MenuScenes(null, null, null);

        public MenuScenes(string mainMenu, string range, string campaign)
        {
            MainMenu = Resolve(mainMenu, MenuRoute.MainMenuSceneId, nameof(mainMenu));
            Range = Resolve(range, MenuRoute.RangeSceneId, nameof(range));
            Campaign = Resolve(campaign, MenuRoute.CampaignSceneId, nameof(campaign));
        }

        public string MainMenu { get; }

        public string Range { get; }

        public string Campaign { get; }

        public override string ToString()
        {
            return $"mainMenu={MainMenu} range={Range} campaign={Campaign}";
        }

        private static string Resolve(string id, string fallback, string parameterName)
        {
            if (string.IsNullOrWhiteSpace(id))
            {
                return fallback;
            }

            var trimmed = id.Trim();

            // パスは表の側に書くので、パスやファイル名を入れた設定は Id の取り違えとして早く知らせる。
            if (trimmed.Contains('/') || trimmed.Contains('\\') || trimmed.EndsWith(KitPaths.SceneExtension, StringComparison.OrdinalIgnoreCase))
            {
                throw new ArgumentException(
                    $"scene id '{id}' must be an id from the scene table, not a scene path or file name", parameterName);
            }

            return trimmed;
        }
    }
}
