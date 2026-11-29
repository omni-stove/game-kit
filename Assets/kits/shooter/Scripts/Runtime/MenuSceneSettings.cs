using System;
using Shooter.Core;
using UnityEngine;

namespace Shooter.Runtime
{
    [CreateAssetMenu(fileName = "MenuSceneSettings", menuName = "Shooter/Menu Scene Settings")]
    public sealed class MenuSceneSettings : ScriptableObject
    {
        public const string ResourcePath = "Menu/MenuSceneSettings";

        public const string LogTag = "[Menu]";

        [SerializeField, Tooltip("ポーズ・切断から戻るメインメニューのシーンの Id (シーンの表 scene-transition.json の id)。空なら " + MenuRoute.MainMenuSceneId)]
        private string _mainMenu = MenuRoute.MainMenuSceneId;

        [SerializeField, Tooltip("射撃場とチュートリアルのシーンの Id。空なら " + MenuRoute.RangeSceneId)]
        private string _range = MenuRoute.RangeSceneId;

        [SerializeField, Tooltip("メニューのキャンペーンで開く最初のシーンの Id。空なら " + MenuRoute.CampaignSceneId)]
        private string _campaign = MenuRoute.CampaignSceneId;

        [SerializeField, Tooltip("シーンの表で Assets/ か Packages/ で始まらないパスを置くルートのフォルダ。空なら " + KitPaths.DefaultRoot)]
        private string _sceneRoot = string.Empty;

        public string MainMenu
        {
            get => _mainMenu;
            set => _mainMenu = value;
        }

        public string Range
        {
            get => _range;
            set => _range = value;
        }

        public string Campaign
        {
            get => _campaign;
            set => _campaign = value;
        }

        public string SceneRoot
        {
            get => _sceneRoot;
            set => _sceneRoot = value;
        }

        public static MenuSceneSettings Load()
        {
            var fromContent = GameContent.Pick(c => c.MenuScenes);
            return fromContent != null ? fromContent : Resources.Load<MenuSceneSettings>(ResourcePath);
        }

        public static MenuScenes LoadScenes()
        {
            var settings = Load();
            if (settings == null)
            {
                return MenuScenes.Default;
            }

            try
            {
                var scenes = settings.ToScenes();
                Debug.Log($"{LogTag} scenes from '{settings.name}': {scenes}", settings);
                return scenes;
            }
            catch (MenuSceneSettingsException e)
            {
                // 遷移先が決まらずメニューから出られなくなるよりは、既定のシーンで動かして設定の誤りをログで知らせる
                Debug.LogError($"{LogTag} {e.Message}; using the default scenes ({MenuScenes.Default})", settings);
                return MenuScenes.Default;
            }
        }

        public static string LoadSceneRoot()
        {
            var settings = Load();
            if (settings == null)
            {
                return KitPaths.DefaultRoot;
            }

            try
            {
                return settings.ToSceneRoot();
            }
            catch (MenuSceneSettingsException e)
            {
                Debug.LogError($"{LogTag} {e.Message}; using the default scene root ({KitPaths.DefaultRoot})", settings);
                return KitPaths.DefaultRoot;
            }
        }

        public string ToSceneRoot()
        {
            if (string.IsNullOrWhiteSpace(_sceneRoot))
            {
                return KitPaths.DefaultRoot;
            }

            try
            {
                return KitPaths.NormalizeRoot(_sceneRoot);
            }
            catch (ArgumentException e)
            {
                var source = string.IsNullOrEmpty(name) ? "(unnamed menu scene settings)" : name;
                throw new MenuSceneSettingsException($"menu scene settings '{source}': {e.Message}", e);
            }
        }

        public MenuScenes ToScenes()
        {
            try
            {
                return new MenuScenes(_mainMenu, _range, _campaign);
            }
            catch (ArgumentException e)
            {
                var source = string.IsNullOrEmpty(name) ? "(unnamed menu scene settings)" : name;
                throw new MenuSceneSettingsException($"menu scene settings '{source}': {e.Message}", e);
            }
        }

        public void ResetToDefaults()
        {
            _mainMenu = MenuRoute.MainMenuSceneId;
            _range = MenuRoute.RangeSceneId;
            _campaign = MenuRoute.CampaignSceneId;
            _sceneRoot = string.Empty;
        }
    }

    public sealed class MenuSceneSettingsException : Exception
    {
        public MenuSceneSettingsException(string message, Exception inner)
            : base(message, inner)
        {
        }
    }
}
