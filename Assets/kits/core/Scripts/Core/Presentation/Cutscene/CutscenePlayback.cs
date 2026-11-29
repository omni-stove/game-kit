using System;
using System.Collections.Generic;
using System.Numerics;

namespace GameKit.Core
{
    // 時刻からカメラの姿勢を計算するだけで、カメラにも入力にも時間の速さにも触らない。書き込みは Runtime の側が行う。
    public sealed class CutscenePlayback
    {
        private readonly CutsceneAnchorLookup _anchors;
        private readonly float[] _shotStarts;
        private readonly List<CutsceneSubtitle> _dueSubtitles = new List<CutsceneSubtitle>();
        private readonly HashSet<string> _missingAnchorIds = new HashSet<string>(StringComparer.Ordinal);
        private int _nextSubtitle;

        public CutscenePlayback(CutsceneSpec spec, CutsceneAnchorLookup anchors, float motionScale = 1f)
        {
            Spec = spec ?? throw new ArgumentNullException(nameof(spec));
            _anchors = anchors ?? throw new ArgumentNullException(nameof(anchors));

            // AccessibilitySettings.MotionScale と同じ幅にそろえ、動きを強めるのには使わせない。
            MotionScale = SpecGuard.Fraction(motionScale, nameof(motionScale));

            _shotStarts = new float[spec.Shots.Count];
            var start = 0f;
            for (var i = 0; i < _shotStarts.Length; i++)
            {
                _shotStarts[i] = start;
                start += spec.Shots[i].Seconds;
            }

            Current = new CameraPose(Vector3.Zero, Quaternion.Identity, spec.Shots[0].Fov);
            Evaluate();
        }

        public CutsceneSpec Spec { get; }

        public float MotionScale { get; }

        public float ElapsedSeconds { get; private set; }

        public int ShotIndex { get; private set; }

        public CameraShot CurrentShot => Spec.Shots[ShotIndex];

        public string CurrentShotId => CurrentShot.Id;

        // 揺れを除いた姿勢。揺れは ShakeTrauma を CameraShakeModel に渡して重ねる。
        public CameraPose Current { get; private set; }

        // 目印を引けて姿勢が一度でも決まったか。false の間の Current は初期値なので、カメラに書かない。
        public bool HasPose { get; private set; }

        // 今のショットの trauma に MotionScale を掛けたもの。ブレンドの間は前のショットの値から移る。
        public float ShakeTrauma { get; private set; }

        public bool IsBlending { get; private set; }

        public bool IsFinished { get; private set; }

        public bool WasSkipped { get; private set; }

        public bool CanSkip => !IsFinished && Spec.Skippable && ElapsedSeconds >= Spec.UnskippableSeconds;

        // 直前の Advance で出す時刻になった字幕。
        public IReadOnlyList<CutsceneSubtitle> DueSubtitles => _dueSubtitles;

        // 引けなかった目印の Id。引けない間は姿勢を前のまま止めるので、ログで書き間違いを示すために残す。
        public IReadOnlyCollection<string> MissingAnchorIds => _missingAnchorIds;

        public void Advance(float deltaSeconds)
        {
            SpecGuard.NonNegativeFinite(deltaSeconds, nameof(deltaSeconds));

            _dueSubtitles.Clear();
            if (IsFinished)
            {
                return;
            }

            ElapsedSeconds = Math.Min(Spec.TotalSeconds, ElapsedSeconds + deltaSeconds);
            while (_nextSubtitle < Spec.Subtitles.Count && Spec.Subtitles[_nextSubtitle].AtSeconds <= ElapsedSeconds)
            {
                _dueSubtitles.Add(Spec.Subtitles[_nextSubtitle]);
                _nextSubtitle++;
            }

            if (ElapsedSeconds >= Spec.TotalSeconds)
            {
                IsFinished = true;
            }

            Evaluate();
        }

        public bool Skip()
        {
            if (!CanSkip)
            {
                return false;
            }

            // 飛ばした先の字幕は見せないので、出さずに読み終えたことにする。
            _dueSubtitles.Clear();
            _nextSubtitle = Spec.Subtitles.Count;
            ElapsedSeconds = Spec.TotalSeconds;
            IsFinished = true;
            WasSkipped = true;
            Evaluate();
            return true;
        }

        public static Quaternion LookRotation(Vector3 forward)
        {
            return CameraShotPose.LookRotation(forward);
        }

        private void Evaluate()
        {
            ShotIndex = IndexAt(ElapsedSeconds);
            var shot = Spec.Shots[ShotIndex];
            var local = ElapsedSeconds - _shotStarts[ShotIndex];
            var hasPose = TryPose(shot, local, out var pose);
            var trauma = shot.ShakeTrauma;

            IsBlending = false;
            if (ShotIndex > 0 && shot.Blend.Kind != CameraBlendKind.Cut && local < shot.Blend.Seconds)
            {
                var previous = Spec.Shots[ShotIndex - 1];
                var weight = shot.Blend.Weight(local / shot.Blend.Seconds);
                trauma = previous.ShakeTrauma + ((shot.ShakeTrauma - previous.ShakeTrauma) * weight);
                IsBlending = true;

                // 前のショットは終わりの姿勢で止め、そこから移る。
                if (TryPose(previous, previous.Seconds, out var from))
                {
                    pose = hasPose ? CameraPose.Lerp(from, pose, weight) : from;
                    hasPose = true;
                }
            }

            ShakeTrauma = trauma * MotionScale;
            if (hasPose)
            {
                Current = pose;
                HasPose = true;
            }
        }

        private int IndexAt(float elapsed)
        {
            for (var i = 0; i < _shotStarts.Length - 1; i++)
            {
                if (elapsed < _shotStarts[i + 1])
                {
                    return i;
                }
            }

            return _shotStarts.Length - 1;
        }

        private bool TryPose(CameraShot shot, float local, out CameraPose pose)
        {
            return CameraShotPose.TryEvaluate(shot, local, MotionScale, _anchors, out pose, _missingAnchorIds);
        }
    }
}
