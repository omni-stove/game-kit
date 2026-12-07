using System;
using GameKit.Core;
using GameKit.Runtime;
using Shooter.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Shooter.Runtime
{
    // DeathCamView が借りる間、シューターの視点の部品 (ViewRig・FirstPersonLook・AimDownSights) を止め、壁の判定は ViewRig に任せる。
    public sealed class ShooterCameraRig : ICameraBorrowRig
    {
        private readonly Component _owner;
        private readonly StandInCameraRig _standIn;

        private ViewRig _rig;
        private FirstPersonLook _look;
        private AimDownSights _ads;

        private ViewMode _savedMode;
        private bool _rigWasEnabled;
        private bool _adsWasEnabled;
        private bool _lookWasSuspended;
        private bool _suspended;

        public ShooterCameraRig(Component owner)
        {
            _owner = owner != null ? owner : throw new ArgumentNullException(nameof(owner));
            _standIn = new StandInCameraRig(owner);
        }

        public Camera Camera
        {
            get
            {
                Resolve();
                return _rig != null && _rig.Camera != null ? _rig.Camera : FirstPersonLook.FindChildCamera(_owner.transform);
            }
        }

        // 伏せの狭め (FirstPersonLook.PitchLimit) は生きている間の姿勢の制限なので、伏せたまま倒れても狭めず欄の限界を使う。
        public float MaxPitch
        {
            get
            {
                Resolve();
                return _look != null ? _look.MaxPitch : LookAngles.DefaultMaxPitch;
            }
        }

        public Vector3 ShoulderOffset
        {
            get
            {
                Resolve();
                return _rig != null ? _rig.ThirdPersonOffset : ViewRig.DefaultThirdPersonOffset;
            }
        }

        public Vector3 EyePosition => PlayerDeathCamera.EyeOf(_owner.gameObject);

        public static ICameraBorrowRig Of(Component owner)
        {
            return owner != null ? new ShooterCameraRig(owner) : null;
        }

        public void Suspend(bool keepFirstPerson)
        {
            if (_suspended)
            {
                return;
            }

            Resolve();
            _suspended = true;
            if (_rig != null)
            {
                // カメラは DeathCamView が置くので、ViewRig の LateUpdate に目からのオフセットへ戻させない
                _rigWasEnabled = _rig.enabled;
                _savedMode = _rig.Mode;
                _rig.enabled = false;
                _rig.Mode = keepFirstPerson ? ViewMode.FirstPerson : ViewMode.ThirdPerson;
                _rig.ApplyBodyVisibility(true);
            }

            if (_ads != null)
            {
                _adsWasEnabled = _ads.enabled;
                _ads.enabled = false;
            }

            if (_look != null)
            {
                // 無効にするとカーソルのロックが外れてしまうので、入力だけ止める
                _lookWasSuspended = _look.InputSuspended;
                _look.InputSuspended = true;
            }
        }

        public void Resume(bool reenableView)
        {
            if (!_suspended)
            {
                return;
            }

            _suspended = false;
            if (_rig != null)
            {
                _rig.Mode = _savedMode;
                _rig.enabled = _rigWasEnabled && reenableView;
                _rig.ApplyBodyVisibility(_rig.enabled);
                if (_rig.enabled && _rig.IsInitialized)
                {
                    _rig.UpdateCameraPosition();
                }
            }

            if (_ads != null)
            {
                _ads.enabled = _adsWasEnabled && reenableView;
            }

            if (_look != null)
            {
                _look.InputSuspended = _lookWasSuspended;
            }
        }

        public Vector3 ResolveBoomPosition(Vector3 origin, Vector3 offset, Transform ignoreRoot)
        {
            Resolve();
            return _rig != null ? _rig.ResolveBoomPosition(origin, offset, ignoreRoot) : _standIn.ResolveBoomPosition(origin, offset, ignoreRoot);
        }

        public Vector3 ResolveFreeMove(Vector3 from, Vector3 delta)
        {
            Resolve();
            return _rig != null ? _rig.ResolveFreeMove(from, delta) : _standIn.ResolveFreeMove(from, delta);
        }

        // 視点を止めている間も同じ感度で回せるよう、FirstPersonLook の感度で読む。
        public Vector2 ReadLookDegrees(InputAction action, float deltaSeconds)
        {
            Resolve();
            if (_look == null)
            {
                return _standIn.ReadLookDegrees(action, deltaSeconds);
            }

            return action != null ? _look.ReadLookDegrees(action, deltaSeconds) : _look.ReadLookDegrees(deltaSeconds);
        }

        // 持ち主の Awake より前 (Edit Mode のテストや、AddComponent の直後) に作られても、使う時点で部品を拾い直す
        private void Resolve()
        {
            if (_owner == null)
            {
                return;
            }

            if (_rig == null)
            {
                _rig = _owner.GetComponent<ViewRig>();
            }

            if (_look == null)
            {
                _look = _owner.GetComponent<FirstPersonLook>();
            }

            if (_ads == null)
            {
                _ads = _owner.GetComponent<AimDownSights>();
            }
        }
    }
}
