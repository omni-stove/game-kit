using System;
using System.Collections.Generic;
using GameKit.Core;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Timeline;

namespace GameKit.Runtime.Timeline
{
    // CameraShot と同じ欄を持つ。ブレンドの秒数と種類は持たず、クリップどうしの重なりと Timeline の曲線で決める。
    [Serializable]
    public sealed class CameraShotClip : PlayableAsset, ITimelineClipAsset
    {
        // CameraShot は Id を求めるが、クリップは Timeline の上の位置で見分けるので、どのクリップも同じ Id にする。
        public const string ShotId = "timeline";

        public const float MinFov = 1f;

        public const float MaxFov = 179f;

        [SerializeField, Tooltip("撮る位置にする CutsceneAnchor の Id")]
        private string _fromAnchorId = string.Empty;

        [SerializeField, Tooltip("見る先にする CutsceneAnchor の Id。空なら撮る位置の目印の向きのまま撮る")]
        private string _lookAtAnchorId = string.Empty;

        [SerializeField, Range(MinFov, MaxFov), Tooltip("縦の画角 (度)")]
        private float _fov = CameraShot.DefaultFov;

        [SerializeField, Tooltip("クリップのあいだの動き。Orbit は見る先が要る")]
        private CameraShotMotionKind _motion = CameraShotMotionKind.Hold;

        [SerializeField, Tooltip("クリップ全体で動く量 (Dolly は距離、Pan と Orbit は度)。Hold では使わない")]
        private float _motionAmount = CameraShotMotion.DefaultAmount;

        [SerializeField, Range(0f, 1f), Tooltip("CameraShakeModel に渡す揺れの強さ (trauma)")]
        private float _shakeTrauma = CameraShot.DefaultShakeTrauma;

        [NonSerialized]
        private double _motionSeconds;

        [NonSerialized]
        private double _clipIn;

        [NonSerialized]
        private double _timeScale = 1d;

        [NonSerialized]
        private int _revision;

        public ClipCaps clipCaps => ClipCaps.Blending;

        public string FromAnchorId
        {
            get => _fromAnchorId;
            set => Change(ref _fromAnchorId, value ?? string.Empty);
        }

        public string LookAtAnchorId
        {
            get => _lookAtAnchorId;
            set => Change(ref _lookAtAnchorId, value ?? string.Empty);
        }

        public float Fov
        {
            get => _fov;
            set => Change(ref _fov, value);
        }

        public CameraShotMotionKind Motion
        {
            get => _motion;
            set => Change(ref _motion, value);
        }

        public float MotionAmount
        {
            get => _motionAmount;
            set => Change(ref _motionAmount, value);
        }

        public float ShakeTrauma
        {
            get => _shakeTrauma;
            set => Change(ref _shakeTrauma, value);
        }

        // 欄か Timeline の上の長さが変わるたびに増える。CameraShotBehaviour が作った CameraShot を作り直す目安にする。
        public int Revision => _revision;

        // 動きが進み切るまでの秒数 (Timeline の秒)。CameraShotTrack が、クリップの長さから次のクリップへ移る重なりを除いて入れる。0 なら未設定。
        public double MotionSeconds => _motionSeconds;

        public double ClipIn => _clipIn;

        public double TimeScale => _timeScale;

        // 重なりの間は動きを止めて終わりの姿勢から移るのは、JSON の CutscenePlayback が前のショットを終わりの姿勢で止めてブレンドするのとそろえるため。
        public void SetTiming(double motionSeconds, double clipIn, double timeScale)
        {
            if (double.IsNaN(motionSeconds) || double.IsInfinity(motionSeconds) || motionSeconds < 0d)
            {
                throw new ArgumentOutOfRangeException(nameof(motionSeconds), motionSeconds, nameof(motionSeconds) + " must be finite and not negative");
            }

            if (double.IsNaN(clipIn) || double.IsInfinity(clipIn))
            {
                throw new ArgumentOutOfRangeException(nameof(clipIn), clipIn, nameof(clipIn) + " must be finite");
            }

            if (!(timeScale > 0d) || double.IsInfinity(timeScale))
            {
                throw new ArgumentOutOfRangeException(nameof(timeScale), timeScale, nameof(timeScale) + " must be finite and positive");
            }

            if (motionSeconds == _motionSeconds && clipIn == _clipIn && timeScale == _timeScale)
            {
                return;
            }

            _motionSeconds = motionSeconds;
            _clipIn = clipIn;
            _timeScale = timeScale;
            _revision++;
        }

        // 欄の組み合わせが CameraShot に断られたら null を返し、理由を error に入れる。
        public CameraShot CreateShot(float seconds, out string error)
        {
            error = null;
            try
            {
                // Hold で量を断るのは JSON に書き残した量の書き間違いを示すためで、Inspector では種類を戻しても量の欄が残るだけなので使わない。
                var amount = _motion == CameraShotMotionKind.Hold ? 0f : _motionAmount;
                return new CameraShot(
                    ShotId,
                    _fromAnchorId,
                    seconds,
                    _lookAtAnchorId,
                    _fov,
                    new CameraShotMotion(_motion, amount),
                    CameraBlend.Cut,
                    _shakeTrauma);
            }
            catch (ArgumentException e)
            {
                error = e.Message;
                return null;
            }
        }

        public override Playable CreatePlayable(PlayableGraph graph, GameObject owner)
        {
            var playable = ScriptPlayable<CameraShotBehaviour>.Create(graph);
            playable.GetBehaviour().Clip = this;
            return playable;
        }

        private void OnValidate()
        {
            _revision++;
        }

        private void Change<T>(ref T field, T value)
        {
            if (EqualityComparer<T>.Default.Equals(field, value))
            {
                return;
            }

            field = value;
            _revision++;
        }
    }
}
