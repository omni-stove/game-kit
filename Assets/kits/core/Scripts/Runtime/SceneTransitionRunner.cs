using System;
using GameKit.Core;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace GameKit.Runtime
{
    [DisallowMultipleComponent]
    public sealed class SceneTransitionRunner : MonoBehaviour
    {
        public const string LogTag = SceneTransitionLog.Tag;

        // Unity は allowSceneActivation の間 progress を 0.9 で止め、シーンを有効にしてから isDone にする。
        public const float EngineLoadedProgress = 0.9f;

        // isDone の前に 1 を返すと、状態機械が新しいシーンの有効になる前に明転を始めるので、それまでは 1 の手前で止める。
        public const float BeforeActivationProgress = 0.99f;

        [SerializeField, Tooltip("暗転と明転の長さ・ロード画面を見せる最低の時間・シーンの Id の表の JSON。空なら Resources/" + SceneTransitionJson.ResourcePath + " から読む")]
        private AssetOverride<TextAsset> _tuning;

        [SerializeField, Tooltip("ILoadingScreen を持つコンポーネント。シーンを替えても残るよう、この物の子に置く。空なら仮の暗転 (LoadingCurtain) を子に作る")]
        private MonoBehaviour _screen;

        private ILoadingScreen _screenOverride;
        private LoadingCurtain _curtain;
        private SceneTransitionSpec _spec;
        private SceneTransitionDriver _driver;

        public event Action<SceneTransition> Ended;

        // ドメインの再読み込みを切っているので、Play の開始時に ResetOnPlay で戻す。
        public static SceneTransitionRunner Active { get; private set; }

        public SceneTransitionSpec Spec => _spec ??= LoadSpec();

        public SceneTransition Current => _driver?.Current;

        public bool IsRunning => _driver != null && _driver.IsRunning;

        // 欄に入れた画面より、コードで渡した画面を先に使う。ゲームが画面を実行中に作るときにも差し替えられるようにするため。
        // 破棄された画面は Unity の == null でしか分からないので、それも空とみなして仮の暗転に替える。
        public ILoadingScreen Screen
        {
            get
            {
                if (_screenOverride != null && !(_screenOverride is UnityEngine.Object destroyed && destroyed == null))
                {
                    return _screenOverride;
                }

                if (_screen != null)
                {
                    if (_screen is ILoadingScreen screen)
                    {
                        return screen;
                    }

                    Debug.LogError($"{LogTag} {_screen.GetType().Name} on {name} is not an {nameof(ILoadingScreen)}; using the {nameof(LoadingCurtain)}", this);
                }

                return Curtain;
            }

            set => _screenOverride = value;
        }

        // 画面の欄も、コードで渡した画面も無いときの仮の暗転。切り替えの間も残るよう、常駐するこの物の子に置く。
        public LoadingCurtain Curtain
        {
            get
            {
                if (_curtain == null)
                {
                    _curtain = GetComponentInChildren<LoadingCurtain>(true);
                }

                if (_curtain == null)
                {
                    var host = new GameObject(LoadingCurtain.ObjectName);
                    host.transform.SetParent(transform, false);
                    _curtain = host.AddComponent<LoadingCurtain>();
                }

                return _curtain;
            }
        }

        public static SceneTransitionSpec ReadSpec(string text, string sourceName)
        {
            if (text == null)
            {
                Debug.LogError($"{LogTag} no scene transition data at Resources/{SceneTransitionJson.ResourcePath}.json; no scene id can be switched to");
                return SceneTransitionSpec.Default;
            }

            try
            {
                return SceneTransitionJson.Parse(text, sourceName);
            }
            catch (TuningJsonException e)
            {
                // 誤りで切り替えの全部を止めず、既定の長さで続けて誤りの場所をログに残す。既定の表は空なので、どの Id も失敗として返る。
                Debug.LogError($"{LogTag} {e.Message}; using the built-in defaults");
                return SceneTransitionSpec.Default;
            }
        }

        public static float ProgressOf(float operationProgress, bool isDone)
        {
            if (isDone)
            {
                return 1f;
            }

            return Mathf.Min(Mathf.Clamp01(operationProgress / EngineLoadedProgress), BeforeActivationProgress);
        }

        public void Use(SceneTransitionSpec spec)
        {
            _spec = spec ?? throw new ArgumentNullException(nameof(spec));
        }

        public bool Go(string sceneId)
        {
            if (IsRunning)
            {
                Debug.LogWarning($"{LogTag} already switching to {Current.SceneId}; ignoring the switch to {sceneId}", this);
                return false;
            }

            var transition = Driver.Begin(Spec, sceneId, Screen);
            if (transition.Stage == SceneTransitionStage.Failed)
            {
                return false;
            }

            Debug.Log(SceneTransitionLog.Started(transition), this);
            return true;
        }

        private SceneTransitionDriver Driver
        {
            get
            {
                if (_driver == null)
                {
                    _driver = new SceneTransitionDriver(StartLoad);
                    _driver.Ended += OnEnded;
                }

                return _driver;
            }
        }

        private static Func<float> StartLoad(string scenePath)
        {
            var operation = SceneManager.LoadSceneAsync(scenePath, LoadSceneMode.Single);
            if (operation == null)
            {
                return null;
            }

            return () => ProgressOf(operation.progress, operation.isDone);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetOnPlay()
        {
            Active = null;
        }

        private void Awake()
        {
            // 読み込み先のシーンにも同じ物があると切り替えの途中で二つになるので、先に残っている方を使い、後から来た方を捨てる。
            if (Active != null && Active != this)
            {
                Destroy(gameObject);
                return;
            }

            Active = this;
            if (transform.parent != null)
            {
                Debug.LogError($"{LogTag} {name} is not a root object, so it is unloaded with its scene; the switch stops halfway", this);
                return;
            }

            DontDestroyOnLoad(gameObject);
        }

        private void OnDestroy()
        {
            if (Active == this)
            {
                Active = null;
            }

            if (_driver != null)
            {
                _driver.Ended -= OnEnded;
            }
        }

        private void Update()
        {
            if (IsRunning)
            {
                // 一時停止で時間の速さを 0 にしていても、切り替えは止めない。
                Driver.Step(Time.unscaledDeltaTime);
            }
        }

        private SceneTransitionSpec LoadSpec()
        {
            var tuning = _tuning.Resolve(() => Resources.Load<TextAsset>(SceneTransitionJson.ResourcePath));
            return ReadSpec(tuning != null ? tuning.text : null, tuning != null ? tuning.name : SceneTransitionJson.ResourcePath);
        }

        private void OnEnded(SceneTransition transition)
        {
            if (transition.Stage == SceneTransitionStage.Failed)
            {
                Debug.LogError(SceneTransitionLog.Failed(transition), this);
            }
            else
            {
                Debug.Log(SceneTransitionLog.Finished(transition), this);
            }

            Ended?.Invoke(transition);
        }
    }
}
