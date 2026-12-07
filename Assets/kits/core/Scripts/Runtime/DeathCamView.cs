using System;
using System.Collections.Generic;
using System.Globalization;
using GameKit.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace GameKit.Runtime
{
    // 倒れた後の死亡カメラ・観戦・リプレイ・フォトモードが持ち主のカメラを借りて置く。持ち主の視点の部品は ICameraBorrowRig を通して止める。
    public sealed class DeathCamView
    {
        public const string LogTag = "[DeathCam]";

        public const string MoveActionName = "Move";
        public const string LookActionName = "Look";
        public const string NextActionName = "Next";
        public const string PreviousActionName = "Previous";

        // 同じカメラを二つの持ち主 (死亡カメラとフォトモード) が続けて借りると、後の方が先の方の置いた位置と止めた部品を
        // 「元」として覚えてしまい戻せなくなる。カメラごとに今の借り手を覚え、後から借りる方が先の方を戻させる。
        // ドメインの再読み込みを切っているので、Play の開始時に ResetOnPlay で空にする
        private static readonly Dictionary<Camera, DeathCamView> _borrowers = new Dictionary<Camera, DeathCamView>();

        // ゲームの組み立てが ConfigureRig で渡す。組み立てが入れ直すまで同じでよいので Play の開始では戻さない。
        private static Func<Component, ICameraBorrowRig> _rigFactory;

        private readonly Component _owner;
        private readonly string _missingCameraHint;
        private readonly bool _readsInput;

        private ICameraBorrowRig _rig;

        // 映している間だけ使う。倒れた時点の目と体の向き、戻すための元の状態
        private Camera _camera;
        private Vector3 _deathEye;
        private float _fallbackYaw;
        private float _deathPitch;
        private Vector3 _savedCameraLocalPosition;
        private Quaternion _savedCameraLocalRotation;
        private bool _engaged;

        private readonly LookAngles _freeAngles = new LookAngles();
        private Vector3 _freePosition;
        private bool _freeActive;
        private float _freeRoll;
        private Vector3 _freeLimitCenter;
        private float? _freeLimitRadius;

        // 映している間だけ読む入力。プロジェクト全体のアクションは他の部品と共有なので、自分が有効にしたものだけ戻す
        // シーンに置いたまま再コンパイルすると、Unity が private の値も保存し直し、null の InputAction を空のアクションとして戻してしまう (再生でシーンを読み直さないので、そのまま使われる)。
        [NonSerialized]
        private InputAction _moveAction;
        [NonSerialized]
        private InputAction _lookAction;
        [NonSerialized]
        private InputAction _nextAction;
        [NonSerialized]
        private InputAction _previousAction;
        private bool _enabledMoveAction;
        private bool _enabledLookAction;
        private bool _enabledNextAction;
        private bool _enabledPreviousAction;

        public DeathCamView(Component owner, string missingCameraHint)
            : this(owner, missingCameraHint, true)
        {
        }

        // readsInput を false にするのは、ポーズ画面が止めている共有の Move・Next・Previous を有効にすると、
        // ポーズを閉じて戻したものを Restore で止め直してしまう持ち主 (フォトモード) のため
        public DeathCamView(Component owner, string missingCameraHint, bool readsInput)
        {
            _owner = owner != null ? owner : throw new ArgumentNullException(nameof(owner));
            _missingCameraHint = missingCameraHint ?? string.Empty;
            _readsInput = readsInput;
            _rig = CreateRig(owner);
        }

        public event Action Preempted;

        public Component Owner => _owner;

        public ICameraBorrowRig Rig => _rig;

        public bool IsEngaged => _engaged;

        public float PitchLimit => _rig.MaxPitch;

        public Camera Camera => _camera;

        public Vector3 DeathEye => _deathEye;

        public Vector3 OwnerEye => _rig.EyePosition;

        public bool IsFreeCamera => _engaged && _freeActive;

        public float FreeRoll
        {
            get => _freeRoll;
            set => _freeRoll = float.IsNaN(value) || float.IsInfinity(value) ? 0f : value;
        }

        public float? FreeLimitRadius => _freeLimitRadius;

        public Vector3 FreeLimitCenter => _freeLimitCenter;

        public static Func<Component, ICameraBorrowRig> RigFactory => _rigFactory;

        // 持ち主の視点の部品はゲームごとに違うので、ゲームの組み立てが持ち主から ICameraBorrowRig を作る関数を渡す。
        // null を渡すと、持ち主に付いた ICameraBorrowRig を使い、無ければ StandInCameraRig にする。
        public static void ConfigureRig(Func<Component, ICameraBorrowRig> factory)
        {
            _rigFactory = factory;
        }

        public static bool IsBorrowed(Camera camera)
        {
            return camera != null && _borrowers.TryGetValue(camera, out var borrower) && borrower._engaged;
        }

        public static string FormatPosition(Vector3 position)
        {
            return "(" + position.x.ToString("F1", CultureInfo.InvariantCulture)
                + ", " + position.y.ToString("F1", CultureInfo.InvariantCulture)
                + ", " + position.z.ToString("F1", CultureInfo.InvariantCulture) + ")";
        }

        public void LimitFree(Vector3 center, float radius)
        {
            if (!(radius >= 0f) || float.IsInfinity(radius))
            {
                throw new ArgumentOutOfRangeException(nameof(radius), radius, "radius must be finite and not negative");
            }

            _freeLimitCenter = center;
            _freeLimitRadius = radius;
        }

        public void ClearFreeLimit()
        {
            _freeLimitRadius = null;
        }

        // 死亡カメラは倒れたら必ず映すので先の借り手を戻させて借りるが、フォトモードのような後回しでよい持ち主は、
        // 先に借りている方を邪魔しないようこちらで借りるのをやめる
        public bool TryBegin(Vector3 deathEye, float fallbackYaw)
        {
            if (_engaged)
            {
                return true;
            }

            var camera = _rig.Camera;
            if (camera != null && _borrowers.TryGetValue(camera, out var other) && other != this && other._engaged)
            {
                Debug.Log(LogTag + " " + _owner.name + "'s camera is already in use by " + other._owner.name + "; not borrowing it", _owner);
                return false;
            }

            Begin(deathEye, fallbackYaw);
            return true;
        }

        public void Begin(Vector3 deathEye, float fallbackYaw)
        {
            Begin(deathEye, fallbackYaw, false);
        }

        // keepFirstPerson で一人称のままにできるのは、倒れた主観 (FrameFallen) で床の近くに下ろしたカメラを三人称の位置へ動かさず、自分の目のまま倒すため。
        public void Begin(Vector3 deathEye, float fallbackYaw, bool keepFirstPerson)
        {
            if (_engaged)
            {
                return;
            }

            _engaged = true;
            _deathEye = deathEye;
            _fallbackYaw = fallbackYaw;
            _freeActive = false;

            _camera = _rig.Camera;
            if (_camera == null)
            {
                Debug.LogWarning(LogTag + " " + _owner.name + " has no camera; " + _missingCameraHint, _owner);
            }
            else
            {
                // 先の借り手を戻させてから、元の位置と部品の状態を覚える
                if (_borrowers.TryGetValue(_camera, out var previous) && previous != this && previous._engaged)
                {
                    previous.Preempt();
                }

                _borrowers[_camera] = this;
                _savedCameraLocalPosition = _camera.transform.localPosition;
                _savedCameraLocalRotation = _camera.transform.localRotation;
            }

            _deathPitch = _camera != null ? Mathf.DeltaAngle(0f, _camera.transform.eulerAngles.x) : 0f;
            _rig.Suspend(keepFirstPerson);
            AcquireActions();
        }

        public void Restore(bool reenableView)
        {
            if (!_engaged)
            {
                return;
            }

            _engaged = false;
            if (_camera != null)
            {
                _camera.transform.localPosition = _savedCameraLocalPosition;
                _camera.transform.localRotation = _savedCameraLocalRotation;
            }

            _rig.Resume(reenableView);
            ReleaseActions();

            // 消えたカメラも Unity の == では null になるので、参照で比べて表から外す
            if ((object)_camera != null && _borrowers.TryGetValue(_camera, out var borrower) && borrower == this)
            {
                _borrowers.Remove(_camera);
            }

            _camera = null;
            _freeActive = false;
            _freeRoll = 0f;
            _freeLimitRadius = null;
        }

        public void Frame(Vector3? target, float height, float backDistance)
        {
            if (!_engaged || _camera == null)
            {
                return;
            }

            _freeActive = false;
            var look = target ?? _deathEye;
            var offset = DeathCamFraming.BoomOffset(
                _deathEye.ToNumerics(), look.ToNumerics(), _fallbackYaw, height, backDistance).ToUnity();
            var position = _rig.ResolveBoomPosition(_deathEye, offset, null);
            DeathCamFraming.LookAt(
                position.ToNumerics(), look.ToNumerics(), _fallbackYaw, PitchLimit, out var yaw, out var pitch);
            _camera.transform.SetPositionAndRotation(position, Quaternion.Euler(pitch, yaw, 0f));
        }

        public void FrameFallen(FallenView fallen, float groundY, float elapsed)
        {
            if (fallen == null)
            {
                throw new ArgumentNullException(nameof(fallen));
            }

            if (!_engaged || _camera == null)
            {
                return;
            }

            _freeActive = false;
            var eye = fallen.Eye(_deathEye.ToNumerics(), groundY, elapsed).ToUnity();
            var position = _rig.ResolveBoomPosition(_deathEye, eye - _deathEye, null);
            var rotation = Quaternion.Euler(fallen.Pitch(_deathPitch, elapsed), _fallbackYaw, fallen.Roll(elapsed));
            _camera.transform.SetPositionAndRotation(position, rotation);
        }

        public void FrameAlly(Vector3 allyEye, float allyYaw, Transform allyRoot)
        {
            if (!_engaged || _camera == null)
            {
                return;
            }

            _freeActive = false;
            var desired = DeathCamFraming.ShoulderPosition(allyEye.ToNumerics(), allyYaw, _rig.ShoulderOffset.ToNumerics()).ToUnity();
            var position = _rig.ResolveBoomPosition(allyEye, desired - allyEye, allyRoot);
            _camera.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, allyYaw, 0f));
        }

        public void FrameEye(Vector3 eye, float yaw)
        {
            if (!_engaged || _camera == null)
            {
                return;
            }

            _freeActive = false;
            _camera.transform.SetPositionAndRotation(eye, Quaternion.Euler(0f, yaw, 0f));
        }

        public void MoveFree(Vector2 move, Vector2 lookDegrees, float speed, float deltaSeconds)
        {
            if (!_engaged || _camera == null)
            {
                return;
            }

            if (!_freeActive)
            {
                _freeActive = true;
                var cameraTransform = _camera.transform;
                _freePosition = cameraTransform.position;
                var angles = cameraTransform.eulerAngles;
                _freeAngles.Set(angles.y, angles.x);
                Debug.Log(LogTag + " free camera on " + _owner.name + " from " + FormatPosition(_freePosition), _owner);
            }

            _freeAngles.Rotate(lookDegrees.x, lookDegrees.y);
            var delta = DeathCamFraming.FreeMoveDelta(
                move.ToNumerics(), _freeAngles.Yaw, _freeAngles.Pitch, Mathf.Max(0f, speed), Mathf.Max(0f, deltaSeconds)).ToUnity();
            if (_freeLimitRadius.HasValue)
            {
                // 壁の判定より前に縮めておくと、範囲の外へ向かう分で壁沿いに滑ることがない
                delta = ClampToFreeLimit(_freePosition + delta) - _freePosition;
            }

            _freePosition = _rig.ResolveFreeMove(_freePosition, delta);
            if (_freeLimitRadius.HasValue)
            {
                // 壁に沿って滑った分や、範囲の外から始めた分で出ないよう、置く前にもう一度収める
                _freePosition = ClampToFreeLimit(_freePosition);
            }

            _camera.transform.SetPositionAndRotation(_freePosition, Quaternion.Euler(_freeAngles.Pitch, _freeAngles.Yaw, _freeRoll));
        }

        public int ReadSpectateStep()
        {
            var step = 0;
            if (_nextAction != null && _nextAction.WasPressedThisFrame())
            {
                step++;
            }

            if (_previousAction != null && _previousAction.WasPressedThisFrame())
            {
                step--;
            }

            return step;
        }

        public Vector2 ReadMove()
        {
            return _moveAction != null ? _moveAction.ReadValue<Vector2>() : Vector2.zero;
        }

        public Vector2 ReadLookDegrees(float deltaSeconds)
        {
            return _rig.ReadLookDegrees(_lookAction, deltaSeconds);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetOnPlay()
        {
            _borrowers.Clear();
        }

        private static ICameraBorrowRig CreateRig(Component owner)
        {
            var rig = _rigFactory?.Invoke(owner);
            if (rig != null)
            {
                return rig;
            }

            return owner.TryGetComponent<ICameraBorrowRig>(out var attached) ? attached : new StandInCameraRig(owner);
        }

        private Vector3 ClampToFreeLimit(Vector3 position)
        {
            return PhotoModeSpec.ClampWithin(position.ToNumerics(), _freeLimitCenter.ToNumerics(), _freeLimitRadius.Value).ToUnity();
        }

        private void Preempt()
        {
            Debug.Log(LogTag + " another view took over " + _owner.name + "'s camera", _owner);
            if (Preempted != null)
            {
                foreach (var handler in Preempted.GetInvocationList())
                {
                    try
                    {
                        ((Action)handler)();
                    }
                    catch (Exception e)
                    {
                        Debug.LogException(e, _owner);
                    }
                }
            }

            Restore(true);
        }

        private void AcquireActions()
        {
            // 画面なし (batchmode) や Edit Mode のテストでは入力が無い
            if (!_readsInput || !Application.isPlaying || Application.isBatchMode)
            {
                return;
            }

            var actions = InputSystem.actions;
            if (actions == null)
            {
                Debug.LogWarning(LogTag + " project-wide input actions are not set; " + _owner.name + " cannot move the death camera", _owner);
                return;
            }

            var map = PlayerBindings.MapName;
            _moveAction = AcquireAction(actions, map + "/" + MoveActionName, ref _enabledMoveAction);
            _lookAction = AcquireAction(actions, map + "/" + LookActionName, ref _enabledLookAction);
            _nextAction = AcquireAction(actions, map + "/" + NextActionName, ref _enabledNextAction);
            _previousAction = AcquireAction(actions, map + "/" + PreviousActionName, ref _enabledPreviousAction);
        }

        private InputAction AcquireAction(InputActionAsset actions, string path, ref bool enabledHere)
        {
            var action = actions.FindAction(path);
            if (action == null)
            {
                Debug.LogWarning(LogTag + " input action '" + path + "' was not found; " + _owner.name + " ignores it while dead", _owner);
                return null;
            }

            if (!action.enabled)
            {
                action.Enable();
                enabledHere = true;
            }

            return action;
        }

        private void ReleaseActions()
        {
            ReleaseAction(ref _moveAction, ref _enabledMoveAction);
            ReleaseAction(ref _lookAction, ref _enabledLookAction);
            ReleaseAction(ref _nextAction, ref _enabledNextAction);
            ReleaseAction(ref _previousAction, ref _enabledPreviousAction);
        }

        private static void ReleaseAction(ref InputAction action, ref bool enabledHere)
        {
            if (enabledHere && action != null)
            {
                action.Disable();
            }

            enabledHere = false;
            action = null;
        }
    }
}
