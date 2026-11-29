using System;
using GameKit.Core;
using Object = UnityEngine.Object;

namespace GameKit.Runtime
{
    // SceneManager を MonoBehaviour から切り離して持つのは、エディターのテストでは Play を始めずにシーンを読み込めないため。
    public sealed class SceneTransitionDriver
    {
        private readonly Func<string, Func<float>> _startLoad;
        private ILoadingScreen _screen;
        private Func<float> _loadProgress;
        private bool _loadStarted;

        // startLoad に AsyncOperation でなく進み具合 (読み終えたら 1) を返す関数を返させるのは、AsyncOperation をテストで作れないため。始められなければ null を返させる。
        public SceneTransitionDriver(Func<string, Func<float>> startLoad)
        {
            _startLoad = startLoad ?? throw new ArgumentNullException(nameof(startLoad));
        }

        public event Action<SceneTransition> Ended;

        public SceneTransition Current { get; private set; }

        public bool IsRunning => Current != null && !Current.IsOver;

        public SceneTransition Begin(SceneTransitionSpec spec, string sceneId, ILoadingScreen screen)
        {
            if (spec == null)
            {
                throw new ArgumentNullException(nameof(spec));
            }

            if (IsRunning)
            {
                throw new InvalidOperationException("a scene transition to " + Current.SceneId + " is already running");
            }

            _screen = Alive(screen);
            _loadProgress = null;
            _loadStarted = false;
            Current = new SceneTransition(_screen != null ? spec : spec.WithoutScreen(), sceneId);
            Settle();
            return Current;
        }

        public void Step(float deltaSeconds)
        {
            if (!IsRunning)
            {
                return;
            }

            Current.Advance(deltaSeconds, _loadProgress != null ? _loadProgress() : 0f);
            Settle();
        }

        // 破棄されたロード画面は Unity の == null でしか分からず、C# の null 判定では残って見えるので、ここで null にそろえる。
        private static ILoadingScreen Alive(ILoadingScreen screen)
        {
            return screen is Object unityObject && unityObject == null ? null : screen;
        }

        private void Settle()
        {
            if (Current.Stage == SceneTransitionStage.Loading && !_loadStarted)
            {
                _loadStarted = true;
                _loadProgress = _startLoad(Current.ScenePath);
                if (_loadProgress == null)
                {
                    Current.Fail(SceneTransitionFailure.LoadRefused);
                }
            }

            // 前のシーンにあったロード画面は読み込みで消えることがあるので、映すたびに確かめる。
            _screen = Alive(_screen);
            _screen?.Show(Current.Darkness, Current.Progress);

            if (Current.IsOver)
            {
                _loadProgress = null;
                _screen = null;
                Ended?.Invoke(Current);
            }
        }
    }
}
