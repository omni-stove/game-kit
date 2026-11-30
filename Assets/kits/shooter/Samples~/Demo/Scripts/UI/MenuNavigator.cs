using System;
using GameKit.Core;
using Shooter.Core;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Shooter.Runtime
{
    public static class MenuNavigator
    {
        public const string LogTag = "[Menu]";

        private static IMenuSceneHost _host = SceneManagerHost.Instance;
        private static MenuReturnReason _returnReason;
        private static bool _pendingTutorial;
        private static MenuScenes _scenes;
        private static SceneTransitionSpec _table;

        public static event Action ReturningToMenu;

        public static IMenuSceneHost Host
        {
            get => _host;
            set => _host = value ?? SceneManagerHost.Instance;
        }

        public static MenuScenes Scenes
        {
            get => _scenes ??= MenuSceneSettings.LoadScenes();
            set => _scenes = value;
        }

        // 空なら Scenes.Table (GameContent のシーンの表をシーンのルートに合わせたもの) を引く。テストは表を直に入れる。
        public static SceneTransitionSpec Table
        {
            get => _table ?? Shooter.Runtime.Scenes.Table;
            set => _table = value;
        }

        public static MenuTransition Plan(MenuDestination destination)
        {
            return MenuRoute.Plan(destination, Scenes);
        }

        // 行き先のシーンのパス。表に無い Id はパスが分からないので、知らせに Id をそのまま出す。
        public static string ScenePathOf(MenuDestination destination)
        {
            var transition = Plan(destination);
            if (transition.Kind == MenuTransitionKind.Quit)
            {
                return null;
            }

            return Table.Find(transition.SceneId)?.ScenePath ?? transition.SceneId;
        }

        public static bool PendingTutorial => _pendingTutorial;

        public static MenuReturnReason PendingReturnReason => _returnReason;

        public static bool Go(MenuDestination destination)
        {
            return Go(destination, out _);
        }

        public static bool Go(MenuDestination destination, out LocalizedText refusal)
        {
            refusal = default;
            if (IsOnline(destination))
            {
                var starter = GameUi.OnlineStarter;
                if (starter == null)
                {
                    Debug.LogError(LogTag + " " + destination + ": no online client is installed (is the Shooter.NetV2 assembly in the build?)");
                    return false;
                }

                Debug.Log(LogTag + " " + destination + " -> " + starter.GetType().Name);
                var started = starter.Start(destination, out var reason);
                if (!started)
                {
                    Debug.Log(LogTag + " " + destination + " refused" + (reason != null ? " (" + reason.Describe() + ")" : ""));
                    refusal = DisconnectNoticeText.For(reason);
                }

                return started;
            }

            return Execute(Plan(destination));
        }

        public static bool IsOnline(MenuDestination destination)
        {
            return destination == MenuDestination.QuickMatch;
        }

        // beforeLoad (「最初から」でセーブを消すなど) は、シーンが表と Build Settings にあると確かめてから呼ぶ。先に呼ぶと、始められないままセーブだけ消える。
        public static bool StartCampaign(MissionCatalog catalog, CampaignLaunch launch, Action beforeLoad = null)
        {
            if (catalog == null)
            {
                throw new ArgumentNullException(nameof(catalog));
            }

            if (launch == null)
            {
                throw new ArgumentNullException(nameof(launch));
            }

            if (!catalog.TryFind(launch.MissionId, out var entry))
            {
                throw new ArgumentException($"mission '{launch.MissionId}' is not in mission catalog '{catalog.name}'", nameof(launch));
            }

            // ミッションの一覧はシーンをパスで持つので、表を逆に引いて Id にする。
            var sceneId = SceneTable.IdOfPath(Table, entry.ScenePath);
            if (sceneId == null)
            {
                LogNotInTable(entry.ScenePath);
                return false;
            }

            if (_host.BuildIndexOf(entry.ScenePath) < 0)
            {
                LogMissingScene(entry.ScenePath, "Shooter.Editor.CampaignSceneBuilder.Build");
                return false;
            }

            beforeLoad?.Invoke();
            try
            {
                CampaignLaunchSelection.Launch(catalog, launch.MissionId, launch.Difficulty, path =>
                {
                    _pendingTutorial = false;
                    Debug.Log(LogTag + " campaign " + launch + " -> " + sceneId + " (" + path + ")");
                    if (!_host.Go(sceneId))
                    {
                        throw new InvalidOperationException("cannot switch to " + sceneId);
                    }
                });
            }
            catch (InvalidOperationException e)
            {
                // 選択は Launch が戻しているので、メニューに留まって押し直せるようにする。
                Debug.LogError(LogTag + " campaign " + launch + " did not start: " + e.Message);
                return false;
            }

            return true;
        }

        public static bool ReturnToMenu(MenuReturnReason reason = null)
        {
            var transition = MenuRoute.BackToMenu(Scenes);
            var scene = Table.Find(transition.SceneId);
            if (scene == null)
            {
                LogUnknownScene(transition.SceneId);
                return false;
            }

            if (_host.BuildIndexOf(scene.ScenePath) < 0)
            {
                LogMissingScene(scene.ScenePath, "Shooter.Editor.MenuSceneBuilder.Build");
                return false;
            }

            // 別の切り替えが動いている間は Go が断られる。片付けや理由を入れた後で断られないよう、先に断る
            if (Shooter.Runtime.Scenes.IsSwitching)
            {
                Debug.LogWarning(LogTag + " back to the menu refused: a scene switch is already running");
                return false;
            }

            var handlers = ReturningToMenu;
            if (handlers != null)
            {
                foreach (Action handler in handlers.GetInvocationList())
                {
                    try
                    {
                        handler();
                    }
                    catch (Exception e)
                    {
                        // 片付けの 1 つが失敗しても、メニューに戻れずに止まるよりは戻るほうがよい
                        Debug.LogException(e);
                    }
                }
            }

            Time.timeScale = 1f;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            _pendingTutorial = false;
            _returnReason = reason;

            Debug.Log(LogTag + " back to the menu" + (_returnReason == null ? "" : " (" + _returnReason.Describe() + ")"));
            return _host.Go(transition.SceneId);
        }

        public static bool TakeTutorialRequest()
        {
            var requested = _pendingTutorial;
            _pendingTutorial = false;
            return requested;
        }

        public static MenuReturnReason TakeReturnReason()
        {
            var reason = _returnReason;
            _returnReason = null;
            return reason;
        }

        private static bool Execute(MenuTransition transition)
        {
            if (transition.Kind == MenuTransitionKind.Quit)
            {
                Debug.Log(LogTag + " quit");
                _host.Quit();
                return true;
            }

            var scene = Table.Find(transition.SceneId);
            if (scene == null)
            {
                LogUnknownScene(transition.SceneId);
                return false;
            }

            if (_host.BuildIndexOf(scene.ScenePath) < 0)
            {
                LogMissingScene(scene.ScenePath, "its scene builder");
                return false;
            }

            _pendingTutorial = transition.StartsTutorial;
            Debug.Log(LogTag + " " + transition + " (" + scene.ScenePath + ")");
            if (!_host.Go(transition.SceneId))
            {
                _pendingTutorial = false;
                return false;
            }

            return true;
        }

        private static void LogUnknownScene(string sceneId)
        {
            Debug.LogError(LogTag + " " + sceneId + " is not an id in the scene table (" + string.Join(", ", SceneTable.Ids(Table))
                + "); add it to Resources/" + KitTuning.SceneTransitionResourcePath + ".json or the GameContent's scene table");
        }

        private static void LogNotInTable(string scenePath)
        {
            Debug.LogError(LogTag + " " + scenePath + " is not in the scene table; add it with an id to Resources/"
                + KitTuning.SceneTransitionResourcePath + ".json or the GameContent's scene table");
        }

        private static void LogMissingScene(string path, string builder)
        {
            Debug.LogError(LogTag + " " + path + " is not in the build settings; run " + builder
                + " (or Shooter/Register Build Scenes) and rebuild");
        }

        // Enter Play Mode でドメインを読み直さない設定でも、前の Play の要求や購読を持ち越さない。
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            _host = SceneManagerHost.Instance;
            _pendingTutorial = false;
            _returnReason = null;
            _scenes = null;
            _table = null;
            ReturningToMenu = null;
        }

        private sealed class SceneManagerHost : IMenuSceneHost
        {
            public static readonly SceneManagerHost Instance = new SceneManagerHost();

            public int BuildIndexOf(string path)
            {
                return SceneUtility.GetBuildIndexByScenePath(path);
            }

            // 暗転とロード画面を挟むため、SceneManager を直に呼ばず Scenes (SceneTransitionRunner) に任せる。
            public bool Go(string sceneId)
            {
                return Shooter.Runtime.Scenes.Go(sceneId) != null;
            }

            public void Quit()
            {
#if UNITY_EDITOR
                // Application.Quit はエディタでは何もしないので、Play Mode を止めて終わったことにする
                UnityEditor.EditorApplication.isPlaying = false;
#else
                Application.Quit();
#endif
            }
        }
    }
}
