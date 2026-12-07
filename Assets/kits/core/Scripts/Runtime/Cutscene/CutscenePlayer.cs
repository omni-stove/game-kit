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

        private readonly HashSet<string> _reportedMissingAnchors = new HashSet<string>(StringComparer.Ordinal);
        private readonly List<CutsceneAnchor> _duplicateAnchors = new List<CutsceneAnchor>();

        private AccessibilitySettings _accessibility = AccessibilitySettings.Default;
        private CutscenePlayback _playback;
        private Dictionary<string, CutsceneAnchor> _anchors;
        private Camera _target;
        private bool _cameraLost;
        private Vector3 _savedLocalPosition;
        private Quaternion _savedLocalRotation;
        private float _savedFov;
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

            _anchors = CollectAnchors();
            var startPose = options.BlendFromCamera ? PoseOf(target) : (CameraPose?)null;
            CutscenePlayback playback;
            try
            {
                playback = new CutscenePlayback(spec, LookUpAnchor, MotionScale(), options.FromShotId, options.ToShotId, startPose);
            }
            catch
            {
                _anchors = null;
                throw;
            }

            _playback = playback;
            _target = target;
            _cameraLost = false;
            _holdAfterEnd = options.Hold;
            if (!_holding)
            {
                SaveCameraPose(target);
            }

            _shotIndex = playback.ShotIndex;
            _reportedMissingAnchors.Clear();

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

            RestoreCameraPose(camera);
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
            _anchors = CollectAnchors();
            try
            {
                found = CutscenePlayback.TryShotEndPose(spec, shotId, LookUpAnchor, out pose, MotionScale(), missing);
            }
            finally
            {
                _anchors = null;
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
                SaveCameraPose(target);
            }

            _holding = true;
            _heldCamera = target;
            WritePose(target, pose);
            Debug.Log(CutsceneLog.Holding(spec, shotId, target.name), this);
            return true;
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
            if (_anchors == null)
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

            return LookUpAnchor(anchorId, out pose);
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
            _anchors = null;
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
                    RestoreCameraPose(target);
                }
            }

            Debug.Log(CutsceneLog.Finished(spec, reason, playback.ElapsedSeconds), this);
            if (holds)
            {
                Debug.Log(CutsceneLog.Holding(spec, playback.CurrentShotId, target.name), this);
            }

            Raise(Finished, spec, reason);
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

        private void SaveCameraPose(Camera target)
        {
            var targetTransform = target.transform;
            _savedLocalPosition = targetTransform.localPosition;
            _savedLocalRotation = targetTransform.localRotation;
            _savedFov = target.fieldOfView;
        }

        private void RestoreCameraPose(Camera target)
        {
            var targetTransform = target.transform;
            targetTransform.localPosition = _savedLocalPosition;
            targetTransform.localRotation = _savedLocalRotation;
            target.fieldOfView = _savedFov;
        }

        private static CameraPose PoseOf(Camera camera)
        {
            var t = camera.transform;
            var position = t.position;
            var rotation = t.rotation;
            return new CameraPose(
                new System.Numerics.Vector3(position.x, position.y, position.z),
                new System.Numerics.Quaternion(rotation.x, rotation.y, rotation.z, rotation.w),
                camera.fieldOfView);
        }

        private static void WritePose(Camera camera, CameraPose pose)
        {
            camera.transform.SetPositionAndRotation(
                new Vector3(pose.Position.X, pose.Position.Y, pose.Position.Z),
                new Quaternion(pose.Rotation.X, pose.Rotation.Y, pose.Rotation.Z, pose.Rotation.W));
            camera.fieldOfView = pose.Fov;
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

            WritePose(_target, _playback.Current);
        }

        private void ReportMissingAnchors()
        {
            var missing = _playback.MissingAnchorIds;
            if (missing.Count == _reportedMissingAnchors.Count)
            {
                return;
            }

            foreach (var anchorId in missing)
            {
                if (_reportedMissingAnchors.Add(anchorId))
                {
                    Debug.LogWarning(CutsceneLog.MissingAnchor(_playback.Spec, anchorId), this);
                }
            }
        }

        private Dictionary<string, CutsceneAnchor> CollectAnchors()
        {
            _duplicateAnchors.Clear();
            var anchors = CutsceneAnchor.CollectById(_duplicateAnchors);
            foreach (var duplicate in _duplicateAnchors)
            {
                Debug.LogWarning(CutsceneLog.DuplicateAnchor(duplicate.AnchorId, anchors[duplicate.AnchorId].name, duplicate.name), duplicate);
            }

            _duplicateAnchors.Clear();
            return anchors;
        }

        private bool LookUpAnchor(string anchorId, out CutsceneAnchorPose pose)
        {
            // 再生中に壊されたり隠されたりした目印は、引けなかったものとして前の姿勢で止める。
            if (_anchors != null
                && anchorId != null
                && _anchors.TryGetValue(anchorId, out var anchor)
                && anchor != null
                && anchor.gameObject.activeInHierarchy)
            {
                pose = anchor.Pose;
                return true;
            }

            pose = default;
            return false;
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
