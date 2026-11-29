using System;
using System.Collections.Generic;
using GameKit.Core;

namespace Shooter.Core
{
    public static class MenuRoute
    {
        // 既定のシーンの Id。どのパスのシーンを開くかはシーンの表 (Resources/Tuning/scene-transition.json) が決める。
        public const string MainMenuSceneId = "MainMenu";
        public const string RangeSceneId = "Bootstrap";
        public const string CampaignSceneId = "Campaign01";

        // サーバーが -map を省いたときのマップの Id。クライアントは同じ Id でシーンの表を引く。
        public const string NetSceneId = "NetTest";

        public static IReadOnlyList<MenuDestination> Destinations { get; } = new[]
        {
            MenuDestination.Campaign,
            MenuDestination.QuickMatch,
            MenuDestination.Range,
            MenuDestination.Tutorial,
            MenuDestination.Quit,
        };

        public static MenuTransition Plan(MenuDestination destination)
        {
            return Plan(destination, MenuScenes.Default);
        }

        public static MenuTransition Plan(MenuDestination destination, MenuScenes scenes)
        {
            Require(scenes);
            switch (destination)
            {
                case MenuDestination.Campaign:
                    return MenuTransition.Switch(scenes.Campaign);
                case MenuDestination.QuickMatch:
                    throw new ArgumentException("online destinations are started by the online client, not by loading a scene", nameof(destination));
                case MenuDestination.Range:
                    return MenuTransition.Switch(scenes.Range);
                case MenuDestination.Tutorial:
                    return MenuTransition.Switch(scenes.Range, startsTutorial: true);
                case MenuDestination.Quit:
                    return MenuTransition.Quit;
                default:
                    throw new ArgumentOutOfRangeException(nameof(destination), destination, "unknown menu destination");
            }
        }

        public static MenuTransition BackToMenu()
        {
            return BackToMenu(MenuScenes.Default);
        }

        public static MenuTransition BackToMenu(MenuScenes scenes)
        {
            return MenuTransition.Switch(Require(scenes).MainMenu);
        }

        private static MenuScenes Require(MenuScenes scenes)
        {
            return scenes ?? throw new ArgumentNullException(nameof(scenes));
        }
    }
}
