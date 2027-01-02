using System;
using Adv.Core;
using GameKit.Core;
using GameKit.Runtime;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Adv.Runtime
{
    // 効果音・手触り・BGM・ポーズと設定・タッチ操作を core の KitHost でつなぐ。進行 (Adv.Core) には音・手触り・UI の型を持たせない。
    public sealed partial class Bootstrap
    {
        public const string DefaultSettingsKeyPrefix = "Adv";

        // ヒットストップは台詞の窓やカーソルと合わず、手触りは振動と画面効果だけにするので外す。
        // 用意した設定の画面は Esc で開くが、このキットの Esc は戻るなので、画面は自前の操作で映す。
        // ボタンの絵柄を出す画面は無いので、入力機器を見張らない。
        public const KitHostParts HostParts = KitHostParts.All & ~(KitHostParts.HitStop | KitHostParts.PauseScreen | KitHostParts.ButtonGlyphs);

        [SerializeField, Tooltip("sounds.json の clips の Id ごとの効果音。空なら Resources のカタログを使い、それも無ければ鳴らさない")]
        private SoundCatalog _soundCatalog;

        [SerializeField, Tooltip("タイトル (メニュー)・遊んでいる間 (試合中)・ゲームオーバー (負け)・結末 (終わり) の曲。空なら Resources のカタログを使い、それも無ければ無音のまま続ける")]
        private MusicCatalog _musicCatalog;

        [SerializeField, Tooltip("音量・操作・割り当ての設定を保存するキーの頭")]
        private string _settingsKeyPrefix = DefaultSettingsKeyPrefix;

        [SerializeField, Tooltip("設定の画面の Prefab (SettingsMenuView を持つ)。空なら core の仮の画面を OnGUI で描く")]
        private AssetOverride<SettingsMenuView> _settingsMenuPrefab;

        [SerializeField, Tooltip("設定の画面で取り返しのつかない命令を確かめるダイアログの Prefab (ConfirmDialogView を持つ)。空なら core の仮のダイアログを OnGUI で描く")]
        private AssetOverride<ConfirmDialogView> _confirmDialogPrefab;

        private KitHost _host;
        private SoundPlayer _soundPlayer;
        private FeedbackPlayer _feedbackPlayer;
        private MusicPlayback _music;
        private SettingsMenuHost _settings;
        private IPauseState _pause;
        private SettingsMenuPresenter _settingsPresenter;
        private InputAction _settingsNavigate;
        private InputAction _settingsSubmit;
        private InputAction _settingsCancel;

        // ポーズを見た後、まだ 1 度も進めていないか。閉じたフレームの押下を捨てるのに使う。
        private bool _pauseHeld;

        // 鳴らした効果音のキー。SoundPlayer が無くても、クリップが無くても知らせる。音を字で見せるゲームが受け取る。
        public event Action<string> SoundCued;

        // 出した手触りのキー。FeedbackPlayer が無くても知らせる。
        public event Action<string> FeedbackCued;

        // Play の Awake が用意する。EditMode のテストや Awake を通さないゲームでは null
        public KitHost Host => _host;

        public SoundPlayer Sounds => _soundPlayer;

        public FeedbackPlayer Feedback => _feedbackPlayer;

        public MusicPlayback Music => _music;

        public SettingsMenuHost Settings => _settings;

        public SettingsMenuPresenter SettingsPresenter => _settingsPresenter;

        // 設定の画面か、ウィンドウを離れた自動のポーズで止まっている。
        public bool IsPaused => _pause != null && _pause.IsOpen;

        public void Use(SoundPlayer sounds)
        {
            _soundPlayer = sounds;
        }

        public void Use(FeedbackPlayer feedback)
        {
            _feedbackPlayer = feedback;
        }

        // 事件を始めた後に渡されても、今の場面の曲から鳴らす。
        public void Use(MusicPlayback music)
        {
            _music = music;
            if (Content != null)
            {
                PlayMusic(CurrentMusicCue());
            }
        }

        // システムメニューに設定の行を出し、開いている間は進行を止める。null なら設定の行を出さない。
        public void UseSettings(SettingsMenuHost settings)
        {
            ReleaseSettings();
            _settings = settings;
            _pause = settings;
            _screensDirty = true;
            if (settings == null)
            {
                return;
            }

            settings.Opened += OnSettingsOpened;
            settings.Closed += OnSettingsClosed;
            _settingsPresenter = new SettingsMenuPresenter(settings, CreateSettingsView, CreateConfirmDialogView);
            _settingsPresenter.Use(() => _text.Source?.Invoke(), SettingsLanguage);
            EnsureSettingsInput();
        }

        // 設定の画面を持たないゲームが、自分のポーズを渡す口。開いている間は進行を止める。
        public void UsePause(IPauseState pause)
        {
            _pause = pause;
        }

        private static GameLanguage SettingsLanguage()
        {
            return GameLanguages.Current.ForSystemLanguage(Application.systemLanguage.ToString());
        }

        private static bool Pressed(InputAction action)
        {
            return action != null && action.enabled && action.WasPressedThisFrame();
        }

        // Controls を読んだ後に呼ぶ。設定の画面はキットの入力のマップを割り当て直し、開いている間はそのマップを止める。
        private void PrepareHost(DataFileSet data)
        {
            _host = GetComponent<KitHost>();
            if (_host == null)
            {
                _host = gameObject.AddComponent<KitHost>();
            }

            if (!_host.IsPrepared && !PrepareHostParts(data))
            {
                return;
            }

            var sounds = _host.Sounds;
            if (sounds != null)
            {
                // ブートストラップが鳴らすキーはキットの sounds.json に書くので、置いてある SoundPlayer にもこちらを入れる。
                var tuning = data.Get(ResourcePaths.SoundsFile);
                if (tuning != null)
                {
                    sounds.Use(SoundPlayer.ReadSpec(tuning.text, tuning.name));
                }

                if (_soundCatalog != null)
                {
                    sounds.Catalog = _soundCatalog;
                }
            }

            var feedback = data.Get(ResourcePaths.FeedbackFile);
            if (_host.Feedback != null && feedback != null)
            {
                _host.Feedback.Use(FeedbackPlayer.ReadSpec(feedback.text, feedback.name));
            }

            if (_host.Music != null && _musicCatalog != null)
            {
                _host.Music.Catalog = _musicCatalog;
            }

            Use(sounds);
            Use(_host.Feedback);
            Use(_host.Music);
            UseSettings(_host.PauseMenu);
        }

        private bool PrepareHostParts(DataFileSet data)
        {
            // KitHost は Resources/Tuning のタッチ操作を読むので、キットの組のファイルを渡す。ゲームが読み方を渡していればそちらに任せる。
            var touch = data.Get(ResourcePaths.TouchControlsFile);
            if (touch != null && _host.ResourceReader == null)
            {
                _host.ResourceReader = path => string.Equals(path, TouchControlsJson.ResourcePath, StringComparison.Ordinal) ? touch : Resources.Load<TextAsset>(path);
            }

            var prefix = string.IsNullOrWhiteSpace(_settingsKeyPrefix) ? DefaultSettingsKeyPrefix : _settingsKeyPrefix.Trim();
            try
            {
                _host.Prepare(new KitHostOptions(prefix, Controls.Actions, Controls.MapName, parts: HostParts));
                return true;
            }
            catch (ArgumentException e)
            {
                // 保存先の頭が使えない文字などで断られても、音と設定の無いまま事件は遊べるようにする。
                Debug.LogError(Log.HostRejected(e.Message), this);
                return false;
            }
        }

        private void Cue(string soundKey, string feedbackKey = null)
        {
            SoundCued?.Invoke(soundKey);
            if (_soundPlayer != null)
            {
                _soundPlayer.Play(soundKey);
            }

            if (feedbackKey == null)
            {
                return;
            }

            FeedbackCued?.Invoke(feedbackKey);
            if (_feedbackPlayer != null)
            {
                _feedbackPlayer.Play(feedbackKey);
            }
        }

        private MusicCue CurrentMusicCue()
        {
            if (IsAtTitle || Progress == null)
            {
                return MusicCue.Menu;
            }

            if (_run is EndingStageRun)
            {
                return MusicCue.MatchEnd;
            }

            return Confrontation != null && Confrontation.IsOver ? MusicCue.Defeat : MusicCue.Match;
        }

        private void PlayMusic(MusicCue cue)
        {
            if (_music != null)
            {
                _music.Play(cue);
            }
        }

        // 新しい事件を始める前に、前の遊びのポーズで止めた時間・振動・下げた BGM を持ち越さない。
        private void SettlePresentation()
        {
            if (_host != null && _host.IsPrepared)
            {
                _host.Settle();
            }
            else if (_settings != null)
            {
                _settings.Close();
            }

            _pauseHeld = false;
        }

        // 止まっている間と、閉じた後の最初の 1 回は true を返す。
        private bool HeldByPause()
        {
            if (IsPaused)
            {
                if (!_pauseHeld)
                {
                    _pauseHeld = true;
                    HoldWindow();
                }

                return true;
            }

            if (!_pauseHeld)
            {
                return false;
            }

            _pauseHeld = false;
            HoldWindow();
            return true;
        }

        private void OnSettingsOpened()
        {
            _pauseHeld = true;
            HoldWindow();
        }

        private void OnSettingsClosed()
        {
            HoldWindow();
            _screensDirty = true;
        }

        private void ReleaseSettings()
        {
            // 壊れた部品でも購読は外せるよう、Unity の == でなく参照で比べる。
            if (_settings is object)
            {
                _settings.Opened -= OnSettingsOpened;
                _settings.Closed -= OnSettingsClosed;
            }

            _settingsPresenter?.Dispose();
            _settingsPresenter = null;
        }

        // 自前のアクションはどのマップにも属さないので、設定の画面がキットのマップを止めている間も読める。
        // EditMode では Update が来ず、有効にしたまま片付けられないので、Play の間だけ作る。
        private void EnsureSettingsInput()
        {
            if (!Application.isPlaying || _settingsNavigate != null)
            {
                return;
            }

            _settingsNavigate = SettingsMenuScreen.CreateNavigateAction();
            _settingsSubmit = SettingsMenuScreen.CreateButtonAction("Submit", SettingsMenuScreen.DefaultSubmitPaths);
            _settingsCancel = SettingsMenuScreen.CreateButtonAction("Cancel", SettingsMenuScreen.DefaultCancelPaths);
            EnableSettingsInput(isActiveAndEnabled);
        }

        private void EnableSettingsInput(bool enable)
        {
            foreach (var action in new[] { _settingsNavigate, _settingsSubmit, _settingsCancel })
            {
                if (action == null)
                {
                    continue;
                }

                if (enable)
                {
                    action.Enable();
                }
                else
                {
                    action.Disable();
                }
            }
        }

        private void DisposeSettingsInput()
        {
            foreach (var action in new[] { _settingsNavigate, _settingsSubmit, _settingsCancel })
            {
                action?.Dispose();
            }

            _settingsNavigate = null;
            _settingsSubmit = null;
            _settingsCancel = null;
        }

        // Pause はいつも押していないものとして渡す。閉じている間は開かず、設定はシステムメニューから開くため。
        private void HandleSettingsInput()
        {
            if (_settingsPresenter == null)
            {
                return;
            }

            var navigate = _settingsNavigate != null && _settingsNavigate.enabled ? _settingsNavigate.ReadValue<Vector2>() : Vector2.zero;
            _settingsPresenter.Handle(new SettingsMenuInput(navigate, Pressed(_settingsSubmit), Pressed(_settingsCancel), false, Time.unscaledTime));
        }

        private SettingsMenuView CreateSettingsView()
        {
            return StandIns.CreateOrPrefab<SettingsMenuView, StandInSettingsMenuView>(_settingsMenuPrefab, transform, SettingsMenuScreen.StandInName);
        }

        private ConfirmDialogView CreateConfirmDialogView()
        {
            return StandIns.CreateOrPrefab<ConfirmDialogView, StandInConfirmDialogView>(_confirmDialogPrefab, transform, ConfirmDialogPresenter.StandInName);
        }
    }
}
