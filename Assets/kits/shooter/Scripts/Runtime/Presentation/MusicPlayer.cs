using GameKit.Core;
using GameKit.Runtime;
using Shooter.Core;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Shooter.Runtime
{
    // シーンをまたいで曲をつなぐため、シーンには置かず起動時に 1 つだけ作って常駐させる。
    // 場面はメインメニューのシーンにいるかと GameSignals.ModeStatus から決め、モードやメニューの画面には手を入れない。
    // 曲を鳴らして切り替えるのは GameKit.Runtime の MusicPlayback に任せ、ここは場面を決めて渡すだけにする。
    [DisallowMultipleComponent]
    [RequireComponent(typeof(MusicPlayback))]
    public sealed class MusicPlayer : MonoBehaviour
    {
        public const string ObjectName = "MusicPlayer";

        private static MusicPlayer _instance;

        private MusicPlayback _playback;
        private MenuScenes _scenes;
        private bool _inMenu;
        private bool _attached;

        public static MusicPlayer Instance => _instance;

        public MusicPlayback Playback => EnsurePlayback();

        public MusicCue Cue => Playback.Cue;

        public bool InMenu => _inMenu;

        public bool IsAttached => _attached;

        public static MusicCatalog LoadCatalog()
        {
            return MusicCatalog.Load(() => GameContent.Pick(c => c.Music));
        }

        // ドメインの再読み込みを切った Play で、前の Play やテストのものへの参照が残らないようにする。
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetOnPlay()
        {
            _instance = null;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void InstallOnLoad()
        {
            if (NetStartup.ShouldDisablePresentation(NetStartup.IsDedicatedServerBuild))
            {
                return;
            }

            Install();
        }

        public static MusicPlayer Install()
        {
            if (_instance != null)
            {
                return _instance;
            }

            var go = new GameObject(ObjectName);
            // Edit Mode では DontDestroyOnLoad が例外を投げるので、Play の間だけ常駐させる。
            if (Application.isPlaying)
            {
                DontDestroyOnLoad(go);
            }

            // 全体の音量をかける VolumeApplier は、シーンをまたいで 1 つだけあればよいので、常駐するこの物に一緒に置く。
            // 音を鳴らさない専用サーバーではこの物を作らないので、音量も読まない。
            go.AddComponent<VolumeApplier>();
            var player = go.AddComponent<MusicPlayer>();
            _instance = player;
            // Edit Mode では OnEnable が呼ばれないので、入口から聞き始める。Play では OnEnable と重なっても Attach が二度目を無視する。
            player.Attach();
            return player;
        }

        public void Attach()
        {
            if (_attached)
            {
                return;
            }

            _attached = true;
            var playback = EnsurePlayback();
            playback.Attach();
            _scenes = MenuSceneSettings.LoadScenes();
            GameSignals.ModeStatus.Changed += OnModeStatusChanged;
            SceneManager.activeSceneChanged += OnActiveSceneChanged;
            _inMenu = MusicCues.IsMenuScene(SceneManager.GetActiveScene().path, _scenes, Scenes.Table);
            Refresh();
        }

        public void Detach()
        {
            if (!_attached)
            {
                return;
            }

            _attached = false;
            GameSignals.ModeStatus.Changed -= OnModeStatusChanged;
            SceneManager.activeSceneChanged -= OnActiveSceneChanged;
            if (_playback != null)
            {
                _playback.Detach();
            }
        }

        public void SetInMenu(bool inMenu)
        {
            if (inMenu != _inMenu)
            {
                Debug.Log(MusicPlayerLog.MenuChanged(inMenu), this);
            }

            _inMenu = inMenu;
            Refresh();
        }

        public void Refresh()
        {
            Playback.Play(MusicCues.Pick(_inMenu, GameSignals.ModeStatus.Value));
        }

        private void OnEnable()
        {
            if (_instance == this)
            {
                Attach();
            }
        }

        private void OnDisable()
        {
            Detach();
        }

        private void OnDestroy()
        {
            Detach();
            if (_instance == this)
            {
                _instance = null;
            }
        }

        private void OnModeStatusChanged(ModeStatus status)
        {
            Refresh();
        }

        private void OnActiveSceneChanged(Scene previous, Scene next)
        {
            SetInMenu(MusicCues.IsMenuScene(next.path, _scenes ?? MenuScenes.Default, Scenes.Table));
        }

        private MusicPlayback EnsurePlayback()
        {
            if (_playback != null)
            {
                return _playback;
            }

            // RequireComponent が足すのは AddComponent のときだけで、後から外されたときには足さないので、無ければここで足す。
            _playback = GetComponent<MusicPlayback>();
            if (_playback == null)
            {
                _playback = gameObject.AddComponent<MusicPlayback>();
            }

            _playback.CatalogSource = LoadCatalog;
            return _playback;
        }
    }
}
