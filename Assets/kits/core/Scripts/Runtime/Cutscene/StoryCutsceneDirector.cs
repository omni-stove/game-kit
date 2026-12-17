using System;
using GameKit.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace GameKit.Runtime
{
    // スクリプトの cutscene・shot の命令を CutscenePlayer で流し、既読・スキップ・イベントスキップ・セーブからの再開でカメラをそろえる。
    // 台詞の窓・カメラ・カットの一覧はゲームが組み立てて Bind で渡す。
    [DisallowMultipleComponent]
    public sealed class StoryCutsceneDirector : MonoBehaviour
    {
        public const string LogTag = StoryCutsceneLog.Tag;

        public const string ResumeReason = "resume";

        public const string EventSkipReason = "eventSkip";

        // 要求は秒数で切れるので、スクリプトの長さを決めずに済むよう、この秒数で出して半分を切ったら出し直す。
        // 毎フレーム出し直すと受けるたびにログが出るため、間を空ける。
        public const float TimeScaleLeaseSeconds = 60f;

        [SerializeField, Tooltip("入力ロック・時間停止・イベントスキップの JSON。空なら Resources/" + StoryCutsceneJson.ResourcePath + " から読み、それも無ければ既定値で動く")]
        private AssetOverride<TextAsset> _tuning;

        [SerializeField, Tooltip("イベントを丸ごと飛ばす入力。空なら SkipEvent() でしか飛ばせない")]
        private InputActionReference _skipEventAction;

        [SerializeField, Range(CutscenePlayer.DefaultTimeScale, 1f), Tooltip("timeScaleReason が空でないときに TimeScaleArbiter へ求める速さ")]
        private float _timeScale = CutscenePlayer.DefaultTimeScale;

        private StoryCutsceneSpec _spec;
        private StoryScriptRunner _runner;
        private CutscenePlayer _player;
        private MessageWindow _window;
        private CutsceneCatalog _catalog;

        // 自分が CutscenePlayer に流させている命令。ゲームが同じ CutscenePlayer で流したカットの終わりで runner を進めないよう覚える。
        private StoryCommand _playing;
        private bool _playingIsCutscene;
        private bool _playingWasRead;
        private StoryCommand _lastCamera;
        private bool _ownsHold;
        private bool _skippingEvent;

        private bool _requestedTime;
        private bool _timeGivenUp;
        private string _requestedReason;
        private float _leaseLeft;

        private InputAction _skipInput;
        private bool _enabledSkipInput;

        public StoryCutsceneSpec Spec => _spec ??= LoadSpec();

        // 替えると、つないでいる間は時間を止める要求を新しい Spec で出し直す。
        public AssetOverride<TextAsset> Tuning
        {
            get => _tuning;
            set
            {
                _tuning = value;
                Use(LoadSpec());
            }
        }

        // 次の Bind から効く。
        public InputActionReference SkipEventAction
        {
            get => _skipEventAction;
            set => _skipEventAction = value;
        }

        public float TimeScale
        {
            get => _timeScale;
            set
            {
                if (!(value >= CutscenePlayer.DefaultTimeScale) || value > TimeScaleArbitration.NormalScale)
                {
                    throw new ArgumentOutOfRangeException(nameof(value), value, "time scale must be between " + CutscenePlayer.DefaultTimeScale + " and 1");
                }

                _timeScale = value;
            }
        }

        public StoryScriptRunner Runner => _runner;

        public CutscenePlayer Player => _player;

        public bool IsBound => _runner != null;

        // ゲームの操作を止めるかは、ゲームがこれを見て決める。
        public bool LocksInput => _runner != null && !_runner.IsFinished && Spec.LocksInput;

        public bool StopsTime => _requestedTime;

        public static StoryCutsceneSpec ReadSpec(string text, string sourceName)
        {
            // 誤りで物語を止めず、既定の扱いで続けて誤りの場所をログに残す。
            return TuningAssets.ReadOr(text, sourceName, StoryCutsceneJson.Parse, StoryCutsceneSpec.Default, message => Debug.LogError(StoryCutsceneLog.BadTuning(message)));
        }

        public void Use(StoryCutsceneSpec spec)
        {
            _spec = spec ?? throw new ArgumentNullException(nameof(spec));
            if (_runner == null)
            {
                return;
            }

            CancelTime();
            _timeGivenUp = false;
            if (!_runner.IsFinished)
            {
                RequestTime();
            }
        }

        public void Bind(StoryScriptRunner runner, CutscenePlayer player, MessageWindow window, CutsceneCatalog catalog)
        {
            if (runner == null)
            {
                throw new ArgumentNullException(nameof(runner));
            }

            if (player == null)
            {
                throw new ArgumentNullException(nameof(player));
            }

            if (window == null)
            {
                throw new ArgumentNullException(nameof(window));
            }

            if (catalog == null)
            {
                throw new ArgumentNullException(nameof(catalog));
            }

            Unbind();
            _runner = runner;
            _player = player;
            _window = window;
            _catalog = catalog;
            _timeGivenUp = false;
            runner.Suspended += OnSuspended;
            runner.Finished += OnRunnerFinished;
            player.Finished += OnPlayerFinished;

            var spec = Spec;
            Debug.Log(StoryCutsceneLog.Bound(runner.Script.Id, runner.State, runner.Index, spec.LocksInput, spec.TimeScaleReason, spec.EventSkippable), this);
            if (!runner.IsFinished)
            {
                RequestTime();
            }

            EnableSkipInput();
            CatchUp(runner);
        }

        public void Unbind()
        {
            if (_runner == null)
            {
                return;
            }

            var runner = _runner;
            StopCamera();
            CancelTime();
            DisableSkipInput();
            runner.Suspended -= OnSuspended;
            runner.Finished -= OnRunnerFinished;

            // 壊された CutscenePlayer でも C# のイベントは残っているので、Unity の == でなく参照で見て外す。
            if (!ReferenceEquals(_player, null))
            {
                _player.Finished -= OnPlayerFinished;
            }

            _runner = null;
            _player = null;
            _window = null;
            _catalog = null;
            _lastCamera = null;
            _skippingEvent = false;
            Debug.Log(StoryCutsceneLog.Unbound(runner.Script.Id), this);
        }

        // カメラを早送りしてから、直前のカメラの命令の skipTo まで runner を飛ばす。断ったら false を返す。
        public bool SkipEvent()
        {
            var runner = _runner;
            if (runner == null)
            {
                Debug.Log(StoryCutsceneLog.EventSkipRefused(null, "notBound"), this);
                return false;
            }

            var scriptId = runner.Script.Id;
            if (!Spec.EventSkippable)
            {
                Debug.Log(StoryCutsceneLog.EventSkipRefused(scriptId, "notSkippable"), this);
                return false;
            }

            var state = runner.State;
            if (state != StoryRunnerState.Line && state != StoryRunnerState.Waiting && state != StoryRunnerState.Suspended)
            {
                Debug.Log(StoryCutsceneLog.EventSkipRefused(scriptId, "state=" + state), this);
                return false;
            }

            if (_playing != null && _player != null && _player.IsPlaying && !_player.CanSkip)
            {
                Debug.Log(StoryCutsceneLog.EventSkipRefused(scriptId, "cutsceneUnskippable"), this);
                return false;
            }

            var label = SkipToOf(_lastCamera);
            var until = label.Length == 0 ? null : label;
            Debug.Log(StoryCutsceneLog.EventSkipped(scriptId, runner.Index, label), this);
            _skippingEvent = true;
            try
            {
                EndPlaying();
                var refusal = runner.SkipEvent(until);

                // runner は止まる命令で飛ばすのをやめるので、カメラの命令ならその終わりの姿勢に置いて飛ばし続ける。
                while (refusal == StoryRefusal.None
                       && _runner == runner
                       && runner.State == StoryRunnerState.Suspended
                       && IsCamera(runner.Current)
                       && !runner.SkipReachedUntil)
                {
                    PlaceAtEnd(runner.Current, runner.Index, EventSkipReason);
                    refusal = runner.SkipEvent(until);
                }
            }
            finally
            {
                _skippingEvent = false;
            }

            if (_runner != runner)
            {
                return true;
            }

            Debug.Log(StoryCutsceneLog.EventSkipStopped(scriptId, runner.State, runner.Index), this);

            // skipTo のラベルがカメラの命令に付いていれば、飛ばし終えた先として普通に流す。
            if (runner.State == StoryRunnerState.Suspended && IsCamera(runner.Current))
            {
                Run(runner.Current);
            }

            return true;
        }

        // 時間を止めている間も進むよう、実時間の秒数を渡す。Edit Mode では Update が走らないので、テストはこれを直接呼ぶ。
        public void Tick(float realDeltaSeconds)
        {
            if (_runner == null)
            {
                return;
            }

            KeepTimeRequest(Math.Max(0f, realDeltaSeconds));
            FollowSkipMode();
        }

        private void Update()
        {
            if (_runner == null)
            {
                return;
            }

            if (!TimeScaleArbiter.IsPaused && _skipInput != null && _skipInput.WasPressedThisFrame())
            {
                SkipEvent();
            }

            Tick(Time.unscaledDeltaTime);
            DriveMessagesInRealTime(Time.unscaledDeltaTime, Time.deltaTime);
        }

        private void OnDisable()
        {
            // 無効の間は Update が来ず、止めた時間と保持したカメラが戻らないままになるので、ここで外す。
            if (_runner != null)
            {
                Debug.LogWarning(StoryCutsceneLog.Disabled(_runner.Script.Id), this);
                Unbind();
            }
        }

        private void OnSuspended(StoryCommand command)
        {
            // イベントスキップの最中は SkipEvent が止まった命令を見て置き直すので、ここでは流さない。
            if (_skippingEvent || !IsCamera(command))
            {
                return;
            }

            Run(command);
        }

        private void OnRunnerFinished()
        {
            // 先に Finished を受けた購読先が別のスクリプトをつなぎ直していれば、今つないでいるスクリプトは終えていない。
            if (_runner == null || !_runner.IsFinished)
            {
                return;
            }

            Debug.Log(StoryCutsceneLog.Finished(_runner.Script.Id), this);
            StopCamera();
            CancelTime();
        }

        private void OnPlayerFinished(CutsceneSpec spec, CutsceneEndReason reason)
        {
            var command = _playing;
            if (command == null)
            {
                return;
            }

            _playing = null;
            if (!_playingIsCutscene || _skippingEvent)
            {
                return;
            }

            ResumeAfter(command);
        }

        // Bind より前に Start した runner が、カメラの命令で止まっていれば流し、途中の位置にいれば直前のショットに置く。
        private void CatchUp(StoryScriptRunner runner)
        {
            var state = runner.State;
            if (state == StoryRunnerState.NotStarted || state == StoryRunnerState.Finished)
            {
                return;
            }

            PlaceActorsBefore(runner.Script, runner.Index);
            if (state == StoryRunnerState.Suspended && IsCamera(runner.Current))
            {
                Run(runner.Current);
                return;
            }

            var command = StoryCameraResume.Find(runner.Script, runner.Index);
            if (command != null)
            {
                PlaceAtEnd(command, IndexOf(runner.Script, command, runner.Index), ResumeReason);
            }
        }

        // カメラは直前の命令の姿勢に置けば済むが、役者はそれより前のカットで動いた分も残るので、前のカメラの命令を全部たどって置く。
        // StoryCameraResume と同じく、jump をたどると飛び元が一つに決まらないので、命令の並び順でたどる。
        private void PlaceActorsBefore(StoryScript script, int index)
        {
            if (_player == null)
            {
                return;
            }

            // 直前のカメラの命令は、この後の PlaceAtEnd が前のショットを終えた姿勢から置くので、ここでは置かない。
            var resume = StoryCameraResume.Find(script, index);
            for (var i = 0; i < Math.Min(index, script.Commands.Count); i++)
            {
                var command = script.Commands[i];
                if (!IsCamera(command) || command == resume)
                {
                    continue;
                }

                var spec = _catalog.Find(CutsceneIdOf(command));
                var shotId = command.Data is StoryShot shot ? shot.ShotId : null;

                // 無いカットとショットは、カメラを置くときに FindSpec がログに出すので、ここでは黙って飛ばす。
                if (spec == null || !spec.DirectsActors || (shotId != null && spec.FindShot(shotId) == null))
                {
                    continue;
                }

                _player.PlaceActors(spec, shotId);
            }
        }

        private void Run(StoryCommand command)
        {
            var runner = _runner;
            var scriptId = runner.Script.Id;
            var index = runner.Index;
            var isCutscene = command.Type == StoryCutsceneCommands.CutsceneId;
            var cutsceneId = CutsceneIdOf(command);
            var shotId = isCutscene ? null : ((StoryShot)command.Data).ShotId;
            _lastCamera = command;

            var spec = FindSpec(scriptId, index, cutsceneId, shotId);
            if (spec == null)
            {
                ResumeAfter(command);
                return;
            }

            var wasRead = false;
            if (_window != null)
            {
                var readLog = _window.ReadLog;
                wasRead = readLog.IsRead(scriptId, index);
                readLog.MarkRead(scriptId, index);
            }

            var skip = SkipMode();
            var fastForward = FastForwards(skip, wasRead);
            if (isCutscene && skip == MessageSkipMode.ReadOnly && !wasRead)
            {
                Debug.Log(StoryCutsceneLog.SkipStoppedAtUnread(scriptId, index, cutsceneId), this);
                _window.Flow.StopSkipping();
            }

            Debug.Log(StoryCutsceneLog.Playing(scriptId, index, command.Type, cutsceneId, shotId, wasRead, fastForward), this);

            // CutscenePlayer は一度に 1 つしか流せないので、まだブレンドしている前のショットは終わりの姿勢にしてから流す。
            EndPlaying();
            var options = isCutscene
                ? new CutscenePlayOptions(hold: true)
                : new CutscenePlayOptions(shotId, shotId, blendFromCamera: true, hold: true);
            _playing = command;
            _playingIsCutscene = isCutscene;
            _playingWasRead = wasRead;

            // 流し始めてすぐ終わってスクリプトまで終えると、Play から戻る前に StopCamera が走るので、保持の持ち主は先に決めておく。
            var ownedHold = _ownsHold;
            _ownsHold = true;
            bool played;
            try
            {
                played = _player != null && _player.Play(spec, options);
            }
            catch
            {
                if (_playing == command)
                {
                    _playing = null;
                }

                _ownsHold = ownedHold;
                throw;
            }

            if (!played)
            {
                if (_playing == command)
                {
                    _playing = null;
                }

                _ownsHold = ownedHold;
                Debug.LogWarning(StoryCutsceneLog.PlayRefused(scriptId, index, cutsceneId), this);
                ResumeAfter(command);
                return;
            }

            // 早送りで終えると、cutscene の命令は OnPlayerFinished で runner を進める。
            if (fastForward && _playing == command)
            {
                _player.FastForward();
            }

            // shot はカメラが動いている間も台詞と選択肢を進めるよう、流し終えるのを待たずに進める。
            if (!isCutscene)
            {
                ResumeAfter(command);
            }
        }

        private void PlaceAtEnd(StoryCommand command, int index, string because)
        {
            var scriptId = _runner.Script.Id;
            var isCutscene = command.Type == StoryCutsceneCommands.CutsceneId;
            var cutsceneId = CutsceneIdOf(command);
            var shotId = isCutscene ? null : ((StoryShot)command.Data).ShotId;
            _lastCamera = command;

            var spec = FindSpec(scriptId, index, cutsceneId, shotId);
            if (spec == null)
            {
                return;
            }

            if (shotId == null)
            {
                shotId = spec.Shots[spec.Shots.Count - 1].Id;
            }

            EndPlaying();
            if (_player != null && _player.HoldAt(spec, shotId))
            {
                _ownsHold = true;
                Debug.Log(StoryCutsceneLog.Placed(scriptId, index, cutsceneId, shotId, because), this);
            }
        }

        // カタログはスクリプトを確かめたときの物と別にも渡せるので、無いカットやショットはここでも確かめ、カメラを動かさずに進める。
        private CutsceneSpec FindSpec(string scriptId, int index, string cutsceneId, string shotId)
        {
            var spec = _catalog.Find(cutsceneId);
            if (spec == null)
            {
                Debug.LogError(StoryCutsceneLog.UnknownCutscene(scriptId, index, cutsceneId), this);
                return null;
            }

            if (shotId != null && spec.FindShot(shotId) == null)
            {
                Debug.LogError(StoryCutsceneLog.UnknownShot(scriptId, index, cutsceneId, shotId), this);
                return null;
            }

            return spec;
        }

        private void FollowSkipMode()
        {
            if (_playing == null || _player == null || !_player.IsPlaying)
            {
                return;
            }

            var skip = SkipMode();
            if (FastForwards(skip, _playingWasRead))
            {
                Debug.Log(StoryCutsceneLog.FastForwardedBySkip(_runner.Script.Id, _runner.Index, skip), this);
                _player.FastForward();
                return;
            }

            if (skip == MessageSkipMode.ReadOnly && _playingIsCutscene)
            {
                Debug.Log(StoryCutsceneLog.SkipStoppedAtUnread(_runner.Script.Id, _runner.Index, CutsceneIdOf(_playing)), this);
                _window.Flow.StopSkipping();
            }
        }

        // runner を進めずに、流している命令のカメラを終わりの姿勢にする。
        private void EndPlaying()
        {
            if (_playing == null)
            {
                return;
            }

            _playing = null;
            if (_player != null && _player.IsPlaying)
            {
                _player.FastForward();
            }
        }

        private void StopCamera()
        {
            EndPlaying();
            if (!_ownsHold)
            {
                return;
            }

            _ownsHold = false;
            if (_player != null)
            {
                _player.Release();
            }
        }

        // 受け手が先に runner を動かしていれば、止まっている命令が替わっているので進めない。
        private void ResumeAfter(StoryCommand command)
        {
            var runner = _runner;
            if (runner != null && runner.State == StoryRunnerState.Suspended && ReferenceEquals(runner.Current, command))
            {
                runner.Resume();
            }
        }

        private MessageSkipMode SkipMode()
        {
            return _window != null ? _window.Skip : MessageSkipMode.Off;
        }

        private static bool FastForwards(MessageSkipMode skip, bool wasRead)
        {
            return skip == MessageSkipMode.All || (skip == MessageSkipMode.ReadOnly && wasRead);
        }

        private static bool IsCamera(StoryCommand command)
        {
            return command != null
                && (command.Type == StoryCutsceneCommands.CutsceneId || command.Type == StoryCutsceneCommands.ShotId);
        }

        private static string CutsceneIdOf(StoryCommand command)
        {
            return command.Data is StoryCutscene cutscene ? cutscene.CutsceneId : ((StoryShot)command.Data).CutsceneId;
        }

        private static string SkipToOf(StoryCommand command)
        {
            switch (command?.Data)
            {
                case StoryCutscene cutscene:
                    return cutscene.SkipTo;
                case StoryShot shot:
                    return shot.SkipTo;
                default:
                    return string.Empty;
            }
        }

        private static int IndexOf(StoryScript script, StoryCommand command, int from)
        {
            for (var i = Math.Min(from, script.Commands.Count - 1); i >= 0; i--)
            {
                if (ReferenceEquals(script.Commands[i], command))
                {
                    return i;
                }
            }

            return -1;
        }

        private void RequestTime()
        {
            var reason = Spec.TimeScaleReason;
            if (reason.Length == 0 || _timeGivenUp)
            {
                return;
            }

            var refusal = TimeScaleArbiter.Request(reason, ClampedTimeScale(), TimeScaleLeaseSeconds);
            if (refusal == TimeScaleRefusal.None)
            {
                _requestedTime = true;
                _requestedReason = reason;
                _leaseLeft = TimeScaleLeaseSeconds;
                return;
            }

            // 断られたまま毎フレーム出し直すと断りのログで埋まるので、次の Bind か Use まで諦める。
            _timeGivenUp = true;
            Debug.Log(StoryCutsceneLog.TimeScaleRefused(reason, refusal), this);
        }

        private void KeepTimeRequest(float realDeltaSeconds)
        {
            if (_runner.IsFinished)
            {
                return;
            }

            if (!_requestedTime)
            {
                // 終えた runner をゲームがもう一度 Start したら、また止める。
                if (_runner.State != StoryRunnerState.NotStarted)
                {
                    RequestTime();
                }

                return;
            }

            // TimeScaleArbitration はポーズの間は秒数を減らさないので、こちらも数えない。
            if (TimeScaleArbiter.IsPaused)
            {
                return;
            }

            _leaseLeft -= realDeltaSeconds;
            if (_leaseLeft > TimeScaleLeaseSeconds * 0.5f)
            {
                return;
            }

            var refusal = TimeScaleArbiter.Request(_requestedReason, ClampedTimeScale(), TimeScaleLeaseSeconds);
            if (refusal == TimeScaleRefusal.None)
            {
                _leaseLeft = TimeScaleLeaseSeconds;
                return;
            }

            _requestedTime = false;
            _timeGivenUp = true;
            Debug.Log(StoryCutsceneLog.TimeScaleLost(_requestedReason), this);
            _requestedReason = null;
        }

        private void CancelTime()
        {
            if (!_requestedTime)
            {
                return;
            }

            _requestedTime = false;
            TimeScaleArbiter.Cancel(_requestedReason);
            _requestedReason = null;
        }

        private float ClampedTimeScale()
        {
            return _timeScale >= CutscenePlayer.DefaultTimeScale && _timeScale <= TimeScaleArbitration.NormalScale ? _timeScale : CutscenePlayer.DefaultTimeScale;
        }

        // MessageWindow は一時停止の 0 で止まるよう deltaTime で進むため、ストーリーが自分で遅くした時間では台詞もオートも待ちもほぼ止まる。
        // ストーリーの間は台詞を実時間で進めるよう、遅くした分だけを足す。
        private void DriveMessagesInRealTime(float realDeltaSeconds, float scaledDeltaSeconds)
        {
            var runner = _runner;
            if (runner == null || !_requestedTime || TimeScaleArbiter.IsPaused || _window == null || _window.Runner != runner)
            {
                return;
            }

            var extra = realDeltaSeconds - scaledDeltaSeconds;
            if (!(extra > 0f) || float.IsInfinity(extra))
            {
                return;
            }

            _window.Tick(extra);
        }

        private void EnableSkipInput()
        {
            DisableSkipInput();
            if (!Spec.EventSkippable)
            {
                return;
            }

            var action = _skipEventAction != null ? _skipEventAction.action : null;
            if (action == null)
            {
                Debug.Log(StoryCutsceneLog.NoSkipEventAction(), this);
                return;
            }

            _skipInput = action;

            // 入力のアセットは他の部品と共有なので、自分が有効にしたときだけ後で無効に戻す。
            if (!action.enabled)
            {
                action.Enable();
                _enabledSkipInput = true;
            }
        }

        private void DisableSkipInput()
        {
            if (_skipInput != null && _enabledSkipInput)
            {
                _skipInput.Disable();
            }

            _skipInput = null;
            _enabledSkipInput = false;
        }

        private StoryCutsceneSpec LoadSpec()
        {
            var source = TuningAssets.Read(_tuning.Asset, StoryCutsceneJson.ResourcePath);
            return ReadSpec(source.Text, source.Name);
        }
    }
}
