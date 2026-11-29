using System;
using GameKit.Core;
using GameKit.Runtime;
using Shooter.Core;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace Shooter.Runtime
{
    // キットのシーンの切り替えはすべてここから core の SceneTransitionRunner に渡し、暗転とロード画面を挟む。
    // 行き先はシーンの表の Id で受け、パスは表 (GameContent の SceneTransitionTuning、空なら Resources/Tuning/scene-transition) から引く。
    public static class ShooterScenes
    {
        public const string LogTag = ShooterScenesLog.Tag;

        public const string RunnerObjectName = "SceneTransitions";

        // ドメインの再読み込みを切っているので、Play の開始時に ResetOnPlay で戻す。
        private static SceneTransitionSpec _table;
        private static ILoadingScreen _screen;

        // 読み直すには null を入れる。テストは表を直に入れる。
        public static SceneTransitionSpec Table
        {
            get => _table ??= Load();
            set => _table = value;
        }

        // ゲームが作ったロード画面。空なら SceneTransitionRunner の欄の画面、それも無ければ SceneCurtain を使う。
        public static ILoadingScreen Screen
        {
            get => _screen;
            set => _screen = value;
        }

        public static bool IsSwitching => SceneTransitionRunner.Active != null && SceneTransitionRunner.Active.IsRunning;

        public static SceneTransition Current => SceneTransitionRunner.Active != null ? SceneTransitionRunner.Active.Current : null;

        public static SceneTransitionSpec Load()
        {
            return SceneTable.Rooted(KitTuning.SceneTransition, MenuSceneSettings.LoadSceneRoot());
        }

        public static SceneEntry Find(string sceneId)
        {
            return string.IsNullOrWhiteSpace(sceneId) ? null : Table.Find(sceneId);
        }

        public static string PathOf(string sceneId)
        {
            return Find(sceneId)?.ScenePath;
        }

        public static bool IsActive(string sceneId)
        {
            return SceneTable.IsScene(Table, sceneId, SceneManager.GetActiveScene().path);
        }

        public static string ActiveSceneId => SceneTable.IdOfPath(Table, SceneManager.GetActiveScene().path);

        public static bool InBuild(string scenePath)
        {
            return !string.IsNullOrWhiteSpace(scenePath) && SceneUtility.GetBuildIndexByScenePath(scenePath) >= 0;
        }

        // 始められたら切り替えを返し、始められなければ理由をログに出して null を返す。表に無い Id と Build Settings に無いシーンは、暗転する前に断る。
        public static SceneTransition Go(string sceneId, Object context = null)
        {
            if (!Application.isPlaying)
            {
                throw new InvalidOperationException("ShooterScenes.Go can only switch scenes in Play mode");
            }

            var table = Table;
            var entry = Find(sceneId);
            if (entry == null)
            {
                Debug.LogError(ShooterScenesLog.UnknownId(sceneId, SceneTable.Ids(table)), context);
                return null;
            }

            if (!InBuild(entry.ScenePath))
            {
                Debug.LogError(ShooterScenesLog.NotInBuild(entry.Id, entry.ScenePath), context);
                return null;
            }

            var runner = EnsureRunner();
            runner.Use(table);
            var screen = Alive(_screen);
            if (screen != null)
            {
                runner.Screen = screen;
            }
            else if (runner.Screen == null)
            {
                runner.Screen = EnsureCurtain(runner);
            }

            return runner.Go(entry.Id) ? runner.Current : null;
        }

        // 今のシーンをもう一度開く。今のシーンはパスしか分からないので、表を逆に引いて Id にする。
        public static bool Reload(Object context = null)
        {
            var path = SceneManager.GetActiveScene().path;
            var id = SceneTable.IdOfPath(Table, path);
            if (id == null)
            {
                Debug.LogError(ShooterScenesLog.NotInTable(path, SceneTable.Ids(Table)), context);
                return false;
            }

            Debug.Log(ShooterScenesLog.Reloading(id), context);
            return Go(id, context) != null;
        }

        private static SceneTransitionRunner EnsureRunner()
        {
            var active = SceneTransitionRunner.Active;
            if (active != null)
            {
                return active;
            }

            // Awake が Active に入れて DontDestroyOnLoad するので、根に置くだけでよい。
            return new GameObject(RunnerObjectName).AddComponent<SceneTransitionRunner>();
        }

        // 画面は切り替えの間も残るよう、常駐する SceneTransitionRunner の子に置く。
        private static ILoadingScreen EnsureCurtain(SceneTransitionRunner runner)
        {
            var curtain = runner.GetComponentInChildren<SceneCurtain>(true);
            if (curtain != null)
            {
                return curtain;
            }

            var go = new GameObject(SceneCurtain.ObjectName);
            go.transform.SetParent(runner.transform, false);
            return go.AddComponent<SceneCurtain>();
        }

        // 破棄されたロード画面は Unity の == null でしか分からないので、ここで null にそろえる。
        private static ILoadingScreen Alive(ILoadingScreen screen)
        {
            return screen is Object unityObject && unityObject == null ? null : screen;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetOnPlay()
        {
            _table = null;
            _screen = null;
        }
    }
}
