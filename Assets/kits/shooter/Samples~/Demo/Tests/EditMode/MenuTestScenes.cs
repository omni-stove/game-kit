using GameKit.Core;
using Shooter.Core;

namespace Shooter.Tests.EditMode
{
    // メニューのテストが MenuNavigator.Table に入れるシーンの表。ファイル名と Id をわざと違えた行で、名前ではなく Id で引いていることを確かめる。
    internal static class MenuTestScenes
    {
        public const string MainMenuScene = "Assets/kits/shooter/Scenes/MainMenu.unity";
        public const string RangeScene = "Assets/kits/shooter/Scenes/Bootstrap.unity";
        public const string CampaignScene = "Assets/kits/shooter/Scenes/Campaign01.unity";

        public const string ChapterId = "chapter-1";
        public const string ChapterScene = "Assets/Game/Levels/One/Opening.unity";

        public const string TitleId = "title";
        public const string TitleScene = "Assets/Game/Front/Title.unity";

        // 表にはあるが、テストのホストが Build Settings に無いことにするシーン。
        public const string NotBuiltId = "not-built";

        public static SceneTransitionSpec Table { get; } = new SceneTransitionSpec(scenes: new[]
        {
            new SceneEntry(MenuRoute.MainMenuSceneId, MainMenuScene),
            new SceneEntry(MenuRoute.RangeSceneId, RangeScene),
            new SceneEntry(MenuRoute.CampaignSceneId, CampaignScene),
            new SceneEntry(ChapterId, ChapterScene),
            new SceneEntry(TitleId, TitleScene),
            new SceneEntry(NotBuiltId, CampaignTestCatalog.NotBuiltScene),
        });
    }
}
