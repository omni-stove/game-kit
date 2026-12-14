using System;
using System.Collections.Generic;
using GameKit.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace GameKit.Runtime
{
    // 姿勢の計算は CutscenePlayback が持ち、ここはカメラへの書き込み・時間を止める要求・字幕・スキップの入力だけを受け持つ。
    [DisallowMultipleComponent]
    public sealed class CutscenePlayer : MonoBehaviour
    {
        public const string LogTag = CutsceneLog.Tag;

        // TimeScaleArbitration は 0 をポーズと見分けられないので受け付けない。受け付ける中で止まって見える遅さにする。
        public const float DefaultTimeScale = 0.001f;

        // 要求はカットの尺で切れるが、TimeScaleArbiter の Update が先に走ると終わりの直前に時間が動き出すので、少し余らせて終わりに取り下げる。
        private const float _timeScaleMarginSeconds = 0.5f;

        [SerializeField, Tooltip("姿勢を当てるカメラ。空なら Camera.main")]
        private Camera _camera;

        [SerializeField, Tooltip("カットを飛ばす入力。空なら Skip() でしか飛ばせない")]
        private InputActionReference _skipAction;

        [SerializeField, Range(DefaultTimeScale, 1f), Tooltip("カットの Spec が時間を止めるときに TimeScaleArbiter へ求める速さ")]
        private float _timeScale = DefaultTimeScale;

        private readonly CutsceneAnchorSet _anchors = new CutsceneAnchorSet();
        private readonly CutsceneActorSet _actors = new CutsceneActorSet();

        private AccessibilitySettings _accessibility = AccessibilitySettings.Default;
        private CutscenePlayback _playback;
        private Camera _target;
        private bool _cameraLost;
        private SavedCameraPose _saved;
        private Action<string> _reportMissingAnchor;
        private bool _requestedTimeScale;
        private InputAction _skipInput;
        private bool _enabledSkipInput;
        private int _shotIndex;
        private bool _holdAfterEnd;
        private bool _holding;
        private Camera _heldCamera;

        public event Action<CutsceneSpec> Started;

        public event Action<CutsceneSpec, CutsceneEndReason> Finished;

        public bool IsPlaying => _playback != null;

        // カメラを保持を始める前の姿勢にまだ戻していない間 true。保持から続けて流している間も true のまま。
        public bool IsHolding => _holding;

        public CutscenePlayback Playback => _playback;

        public CutsceneSpec CurrentSpec => _playback?.Spec;

        public bool CanSkip => _playback != null && _playback.CanSkip;

        // 再生中や保持中に替えても、今のカットと保持は始めたときのカメラのまま撮る (元の姿勢を戻す先がずれないようにするため)。
        public Camera TargetCamera
        {
            get => _camera;
            set => _camera = value;
        }

        public InputActionReference SkipAction
        {
            get => _skipAction;
            set => _skipAction = value;
        }

        public float TimeScale
        {
            get => _timeScale;
            set
            {
                if (!(value >= DefaultTimeScale) || value > TimeScaleArbitration.NormalScale)
                {
                    throw new ArgumentOutOfRangeException(nameof(value), value, "time scale must be between " + DefaultTimeScale + " and 1");
                }

                _timeScale = value;
            }
        }

        // 設定の保存はゲームが持つので、今の設定はゲームが渡す。次の Play から効く。
        public AccessibilitySettings Accessibility
        {
            get => _accessibility;
            set => _accessibility = value ?? throw new ArgumentNullException(nameof(value));
        }

        public bool Play(CutsceneSpec spec)
        {
            return Play(spec, CutscenePlayOptions.Default);
        }

        // 範囲に無いショットの Id は ArgumentException で断る。
        public bool Play(CutsceneSpec spec, CutscenePlayOptions options)
        {
            if (spec == null)
            {
                throw new ArgumentNullException(nameof(spec));
            }

            if (options == null)
            {
                throw new ArgumentNullException(nameof(options));
            }

            if (!CanStart(spec))
            {
                return false;
            }

            var target = ResolveCamera();
            if (target == null)
            {
                Debug.LogError(CutsceneLog.NoCamera(spec), this);
                return false;
            }

            // 同じ書き間違いでも、カットを流すたびに知らせ直す。
            _anchors.ForgetReported();
            _anchors.Collect();
            _actors.ForgetReported();
            _actors.Collect();
            var startPose = options.BlendFromCamera ? SavedCameraPose.Read(target) : (CameraPose?)null;
            CutscenePlayback playback;
            try
            {
                playback = new CutscenePlayback(spec, _anchors.LookUp, MotionScale(), options.FromShotId, options.ToShotId, startPose, _actors);
            }
            catch
            {
                _anchors.Clear();
                _actors.Clear();
                throw;
            }

            foreach (var actorId in playback.MissingActorIds)
            {
                Debug.LogWarning(CutsceneLog.MissingActor(spec, actorId), this);
            }

            _playback = playback;
            _target = target;
            _cameraLost = false;
            _holdAfterEnd = options.Hold;
            if (!_holding)
            {
                _saved = SavedCameraPose.Save(target);
            }

            _shotIndex = playback.ShotIndex;

            RequestTimeScale(spec, playback.DurationSeconds);
            EnableSkipInput(spec);
            Debug.Log(CutsceneLog.Started(playback, target.name, _requestedTimeScale, options.BlendFromCamera, options.Hold), this);
            ReportMissingAnchors();
            ApplyPose();
            Raise(Started, spec);

            // 頭の字幕を Started の後に出すのは、受け手が字幕の枠を Started で用意できるようにするため。
            if (_playback == playback)
            {
                Step(0f);
            }

            return true;
        }

        public bool Skip()
        {
            if (_playback == null)
            {
                return false;
            }

            if (!_playback.Skip())
            {
                Debug.Log(CutsceneLog.SkipRefused(_playback.Spec, _playback.ElapsedSeconds), this);
                return false;
            }

            // 保持するときは終わりの姿勢で止めるので、戻す前でも終わりの姿勢を書いておく。
            ShowEndPose();
            End(CutsceneEndReason.Skipped);
            return true;
        }

        // ゲームの都合で今のカットをその場で終わりの姿勢にして終える。Skippable やスキップできない秒数を見ず、残りの字幕は出さない。
        public bool FastForward()
        {
            if (_playback == null || !_playback.FastForward())
            {
                return false;
            }

            ShowEndPose();
            End(CutsceneEndReason.FastForwarded);
            return true;
        }

        // 保持していたカメラを、最初に保持を始める前の姿勢に戻す。再生中は、戻した直後にカットが書き直すので断る。
        public bool Release()
        {
            if (_playback != null)
            {
                Debug.LogWarning(CutsceneLog.ReleaseRefused(_playback.Spec), this);
                return false;
            }

            if (!_holding)
            {
                return false;
            }

            var camera = _heldCamera;
            _holding = false;
            _heldCamera = null;
            if (camera == null)
            {
                Debug.LogWarning(CutsceneLog.HeldCameraLost(), this);
                return true;
            }

            _saved.Restore(camera);
            Debug.Log(CutsceneLog.Released(camera.name), this);
            return true;
        }

        // セーブから戻ったときなどに、流さずにそのショットの終わりの姿勢へカメラを置いて保持する。目印を引けなければカメラを動かさず false を返す。
        public bool HoldAt(CutsceneSpec spec, string shotId)
        {
            if (spec == null)
            {
                throw new ArgumentNullException(nameof(spec));
            }

            if (shotId == null)
            {
                throw new ArgumentNullException(nameof(shotId));
            }

            if (spec.FindShot(shotId) == null)
            {
                throw new ArgumentException("no shot '" + shotId + "' in " + spec.Id, nameof(shotId));
            }

            if (!CanStart(spec))
            {
                return false;
            }

            var target = ResolveCamera();
            if (target == null)
            {
                Debug.LogError(CutsceneLog.NoCamera(spec), this);
                return false;
            }

            var missing = new HashSet<string>(StringComparer.Ordinal);
            CameraPose pose;
            bool found;
            _anchors.ForgetReported();
            _anchors.Collect();
            _actors.ForgetReported();
            _actors.Collect();
            try
            {
                // 目印は役者に付いていることがあるので、カメラの姿勢を決める前に役者を置く。
                PlaceCollectedActors(spec, shotId);
                found = CutscenePlayback.TryShotEndPose(spec, shotId, _anchors.LookUp, out pose, MotionScale(), missing);
            }
            finally
            {
                _anchors.Clear();
                _actors.Clear();
            }

            foreach (var anchorId in missing)
            {
                Debug.LogWarning(CutsceneLog.MissingAnchor(spec, anchorId), this);
            }

            if (!found)
            {
                Debug.LogWarning(CutsceneLog.HoldFailed(spec, shotId), this);
                return false;
            }

            if (!_holding)
            {
                _saved = SavedCameraPose.Save(target);
            }

            _holding = true;
            _heldCamera = target;
            SavedCameraPose.Write(target, pose);
            Debug.Log(CutsceneLog.Holding(spec, shotId, target.name), this);
            return true;
        }

        // カメラには触らずに、そのショットの終わり (shotId が null ならカットの終わり) の姿勢へ役者を置き、置いた数を返す。
        // セーブから途中の位置で戻すときに、前のカットで動いた役者を動いた後へ置くのに使う。再生中は再生が役者を置き直すので断る。
        public int PlaceActors(CutsceneSpec spec, string shotId)
        {
            if (spec == null)
            {
                throw new ArgumentNullException(nameof(spec));
            }

            if (shotId != null && spec.FindShot(shotId) == null)
            {
                throw new ArgumentException("no shot '" + shotId + "' in " + spec.Id, nameof(shotId));
            }

            if (IsPlaying)
            {
                Debug.LogWarning(CutsceneLog.AlreadyPlaying(_playback.Spec, spec), this);
                return 0;
            }

            if (!spec.DirectsActors)
            {
                return 0;
            }

            _anchors.ForgetReported();
            _anchors.Collect();
            _actors.ForgetReported();
            _actors.Collect();
            try
            {
                return PlaceCollectedActors(spec, shotId);
            }
            finally
            {
                _anchors.Clear();
                _actors.Clear();
            }
        }

        // 時間を止めている間も進むよう、実時間の秒数を渡す。ポーズ中は進めない。
        public void Tick(float realDeltaSeconds)
        {
            if (_playback == null || TimeScaleArbiter.IsPaused)
            {
                return;
            }

            Step(Math.Max(0f, realDeltaSeconds));
        }

        public bool TryGetAnchorPose(string anchorId, out CutsceneAnchorPose pose)
        {
            if (!_anchors.IsCollected)
            {
                var anchor = CutsceneAnchor.Find(anchorId);
                if (anchor != null)
                {
                    pose = anchor.Pose;
                    return true;
                }

                pose = default;
                return false;
            }

            return _anchors.TryGetPose(anchorId, out pose);
        }

        private void Update()
        {
            if (_playback == null)
            {
                return;
            }

            // スキップ不可の秒数のあいだの押下は断りのログも出さずに捨てる。押しっぱなしの入力で毎フレーム書かないため。
            if (!TimeScaleArbiter.IsPaused && _playback.CanSkip && _skipInput != null && _skipInput.WasPressedThisFrame())
            {
                Skip();
                return;
            }

            Tick(Time.unscaledDeltaTime);
        }

        private void OnDisable()
        {
            // 無効になった後は Update が来ず、止めた時間とカメラが戻らないままになるので、ここで終わらせ、保持も解く。
            if (_playback != null)
            {
                Debug.LogWarning(CutsceneLog.Disabled(_playback.Spec), this);
                End(CutsceneEndReason.Skipped, false);
            }

            if (_holding && _playback == null)
            {
                Release();
            }
        }

        private void Step(float deltaSeconds)
        {
            var playback = _playback;
            playback.Advance(deltaSeconds);
            NoteShotChange(playback);
            ReportMissingAnchors();
            ApplyPose();

            var subtitles = playback.DueSubtitles;
            for (var i = 0; i < subtitles.Count && _playback == playback; i++)
            {
                // 字幕は鳴った位置を持たないので、聞いている本人の音として流す。
                SubtitleFeed.Raise(subtitles[i].TextKey, null, 0f);
            }

            if (_playback == playback && playback.IsFinished)
            {
                End(CutsceneEndReason.Completed);
            }
        }

        private void End(CutsceneEndReason reason, bool allowHold = true)
        {
            var playback = _playback;
            var target = _target;
            var spec = playback.Spec;
            var holds = allowHold && _holdAfterEnd && target != null;

            // 受け手が Finished の中で次のカットを Play できるよう、先に片付ける。
            _playback = null;
            _target = null;
            _anchors.Clear();
            _actors.Clear();
            _holdAfterEnd = false;

            CancelTimeScale(spec);
            DisableSkipInput();
            if (holds)
            {
                _holding = true;
                _heldCamera = target;
            }
            else
            {
                _holding = false;
                _heldCamera = null;
                if (target != null)
                {
                    _saved.Restore(target);
                }
            }

            Debug.Log(CutsceneLog.Finished(spec, reason, playback.ElapsedSeconds), this);
            if (holds)
            {
                Debug.Log(CutsceneLog.Holding(spec, playback.CurrentShotId, target.name), this);
            }

            Raise(Finished, spec, reason);
        }

        // 終えた移動は行き先そのものに置くので、始まりの姿勢は進んでいる途中の移動にしか効かない。今の姿勢をそれに使う。
        // 役者はそのショットの頭の姿勢に居るものとして、ショットの始まりの時刻の姿勢を始まりにする。前のショットは終えた姿勢に置いてから渡すこと。
        private int PlaceCollectedActors(CutsceneSpec spec, string shotId)
        {
            if (!spec.DirectsActors)
            {
                return 0;
            }

            var seconds = CutsceneActorPoses.ShotEndSeconds(spec, shotId);
            var startSeconds = CutsceneActorPoses.ShotStartSeconds(spec, shotId);
            var missingAnchors = new HashSet<string>(StringComparer.Ordinal);
            var missingActors = new HashSet<string>(StringComparer.Ordinal);
            var touched = new HashSet<string>(StringComparer.Ordinal);
            foreach (var actorId in CutsceneActorPoses.ActorIds(spec))
            {
                if (!_actors.TryGetPose(actorId, out var start))
                {
                    missingActors.Add(actorId);
                    Debug.LogWarning(CutsceneLog.MissingActor(spec, actorId), this);
                    continue;
                }

                if (CutsceneActorPoses.TryPoseAt(spec, actorId, seconds, start, _anchors.LookUp, out var pose, missingAnchors, startSeconds))
                {
                    _actors.Place(actorId, pose);
                    touched.Add(actorId);
                }
            }

            foreach (var motion in CutsceneActorPoses.LatestMotions(spec, seconds))
            {
                if (missingActors.Contains(motion.ActorId))
                {
                    continue;
                }

                _actors.Animate(motion.ActorId, motion, seconds - motion.AtSeconds, false);
                touched.Add(motion.ActorId);
            }

            var placed = touched.Count;

            foreach (var anchorId in missingAnchors)
            {
                Debug.LogWarning(CutsceneLog.MissingAnchor(spec, anchorId), this);
            }

            if (placed > 0)
            {
                Debug.Log(CutsceneLog.ActorsPlaced(spec, shotId, placed), this);
            }

            return placed;
        }

        private void ShowEndPose()
        {
            NoteShotChange(_playback);
            ReportMissingAnchors();
            ApplyPose();
        }

        private void NoteShotChange(CutscenePlayback playback)
        {
            if (playback.ShotIndex == _shotIndex)
            {
                return;
            }

            var from = playback.Spec.Shots[_shotIndex].Id;
            _shotIndex = playback.ShotIndex;
            Debug.Log(CutsceneLog.ShotChanged(playback.Spec, from, playback.CurrentShotId, playback.ElapsedSeconds), this);
        }

        // 無効の最中 (OnDisable の Finished) や非アクティブでは Update が来ず、始めたカットが終わらず、保持も OnDisable で解けないため断る。
        // isActiveAndEnabled は Edit Mode で OnEnable が走らないため常に false になる。
        private bool CanStart(CutsceneSpec spec)
        {
            if (!enabled || !gameObject.activeInHierarchy)
            {
                Debug.LogWarning(CutsceneLog.PlayerInactive(spec), this);
                return false;
            }

            if (IsPlaying)
            {
                Debug.LogWarning(CutsceneLog.AlreadyPlaying(_playback.Spec, spec), this);
                return false;
            }

            return true;
        }

        private Camera ResolveCamera()
        {
            if (_holding)
            {
                if (_heldCamera != null)
                {
                    return _heldCamera;
                }

                // 保持していたカメラが壊されたら戻す先も無いので、保持を解いて撮るカメラを選び直す。
                Debug.LogWarning(CutsceneLog.HeldCameraLost(), this);
                _holding = false;
                _heldCamera = null;
            }

            return _camera != null ? _camera : Camera.main;
        }

        private float MotionScale()
        {
            return _accessibility.ReduceMotion ? _accessibility.ReducedMotionScale : 1f;
        }

        private void ApplyPose()
        {
            if (_target == null)
            {
                if (!_cameraLost)
                {
                    _cameraLost = true;
                    Debug.LogWarning(CutsceneLog.CameraLost(_playback.Spec), this);
                }

                return;
            }

            // 姿勢がまだ一度も取れていない間の Current は原点の初期値なので、書かずにカメラを元の姿勢に残す。
            if (!_playback.HasPose)
            {
                return;
            }

            SavedCameraPose.Write(_target, _playback.Current);
        }

        private void ReportMissingAnchors()
        {
            // 毎フレーム呼ぶので、デリゲートを作り直さないよう 1 つを持ち続ける。
            _anchors.ReportMissing(_playback.MissingAnchorIds, _reportMissingAnchor ??= ReportMissingAnchor);
        }

        private void ReportMissingAnchor(string anchorId)
        {
            Debug.LogWarning(CutsceneLog.MissingAnchor(_playback.Spec, anchorId), this);
        }

        private void RequestTimeScale(CutsceneSpec spec, float seconds)
        {
            _requestedTimeScale = false;
            if (!spec.StopsTime)
            {
                return;
            }

            var scale = _timeScale >= DefaultTimeScale && _timeScale <= TimeScaleArbitration.NormalScale ? _timeScale : DefaultTimeScale;
            var refusal = TimeScaleArbiter.Request(spec.TimeScaleReason, scale, seconds + _timeScaleMarginSeconds);
            if (refusal == TimeScaleRefusal.None)
            {
                _requestedTimeScale = true;
                return;
            }

            Debug.Log(CutsceneLog.TimeScaleRefused(spec, refusal), this);
        }

        private void CancelTimeScale(CutsceneSpec spec)
        {
            if (!_requestedTimeScale)
            {
                return;
            }

            _requestedTimeScale = false;

            // 余らせた秒数より長くポーズを挟まずに尺が切れていれば、もう要求は無いので false が返るだけになる。
            TimeScaleArbiter.Cancel(spec.TimeScaleReason);
        }

        private void EnableSkipInput(CutsceneSpec spec)
        {
            DisableSkipInput();
            if (!spec.Skippable)
            {
                return;
            }

            var action = _skipAction != null ? _skipAction.action : null;
            if (action == null)
            {
                Debug.Log(CutsceneLog.NoSkipAction(spec), this);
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

        // 受け手が例外を投げても、時間とカメラを戻した後の状態を壊さないよう、ログに出して残りの受け手を呼ぶ。
        private void Raise(Action<CutsceneSpec> handlers, CutsceneSpec spec)
        {
            if (handlers == null)
            {
                return;
            }

            foreach (var handler in handlers.GetInvocationList())
            {
                try
                {
                    ((Action<CutsceneSpec>)handler)(spec);
                }
                catch (Exception e)
                {
                    Debug.LogException(e, this);
                }
            }
        }

        private void Raise(Action<CutsceneSpec, CutsceneEndReason> handlers, CutsceneSpec spec, CutsceneEndReason reason)
        {
            if (handlers == null)
            {
                return;
            }

            foreach (var handler in handlers.GetInvocationList())
            {
                try
                {
                    ((Action<CutsceneSpec, CutsceneEndReason>)handler)(spec, reason);
                }
                catch (Exception e)
                {
                    Debug.LogException(e, this);
                }
            }
        }
    }
}
