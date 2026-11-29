using System;
using System.Collections.Generic;
using System.Numerics;

namespace GameKit.Core
{
    // 時刻からカメラの姿勢を計算するだけで、カメラにも入力にも時間の速さにも触らない。書き込みは Runtime の側が行う。
    public sealed class CutscenePlayback
    {
        // 見る先が撮る位置とほぼ重なると向きが決まらないので、その間は目印の向きを使う。
        private const float _minLookDistanceSquared = 1e-8f;

        private const float _degreesToRadians = (float)(Math.PI / 180.0);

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

        // System.Numerics の Matrix4x4.CreateLookAt は右手系のビュー行列なので、+Z を前、+Y を上とする向きを自分で組む。
        public static Quaternion LookRotation(Vector3 forward)
        {
            if (!(forward.LengthSquared() > _minLookDistanceSquared) || float.IsInfinity(forward.LengthSquared()))
            {
                throw new ArgumentOutOfRangeException(nameof(forward), forward, nameof(forward) + " must be a finite non-zero direction");
            }

            var z = Vector3.Normalize(forward);
            var x = Vector3.Cross(Vector3.UnitY, z);

            // 真上か真下を見ると上の軸と前が重なって横が決まらないので、世界の +X を横にする。
            x = x.LengthSquared() > _minLookDistanceSquared ? Vector3.Normalize(x) : Vector3.UnitX;
            var y = Vector3.Cross(z, x);
            var basis = new Matrix4x4(
                x.X, x.Y, x.Z, 0f,
                y.X, y.Y, y.Z, 0f,
                z.X, z.Y, z.Z, 0f,
                0f, 0f, 0f, 1f);
            return Quaternion.Normalize(Quaternion.CreateFromRotationMatrix(basis));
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
            pose = default;
            if (!TryAnchor(shot.FromAnchorId, out var from))
            {
                return false;
            }

            var target = Vector3.Zero;
            if (shot.LooksAtAnchor)
            {
                if (!TryAnchor(shot.LookAtAnchorId, out var lookAt))
                {
                    return false;
                }

                target = lookAt.Position;
            }

            var progress = Math.Max(0f, Math.Min(1f, local / shot.Seconds));
            var amount = shot.Motion.Amount * progress * MotionScale;
            var position = from.Position;
            switch (shot.Motion.Kind)
            {
                case CameraShotMotionKind.Dolly:
                    position += Vector3.Transform(Vector3.UnitZ, Facing(shot, from, position, target)) * amount;
                    break;
                case CameraShotMotionKind.Orbit:
                    position = target + Vector3.Transform(position - target, Yaw(amount));
                    break;
            }

            var rotation = Facing(shot, from, position, target);
            if (shot.Motion.Kind == CameraShotMotionKind.Pan)
            {
                // 目印の傾きに沿わず世界の上の軸で回し、見回すときに水平線が傾かないようにする。
                rotation = Quaternion.Concatenate(rotation, Yaw(amount));
            }

            pose = new CameraPose(position, Quaternion.Normalize(rotation), shot.Fov);
            return true;
        }

        private bool TryAnchor(string id, out CutsceneAnchorPose pose)
        {
            if (_anchors(id, out pose))
            {
                return true;
            }

            _missingAnchorIds.Add(id);
            return false;
        }

        private static Quaternion Facing(CameraShot shot, CutsceneAnchorPose from, Vector3 position, Vector3 target)
        {
            if (shot.LooksAtAnchor)
            {
                var direction = target - position;
                if (direction.LengthSquared() > _minLookDistanceSquared)
                {
                    return LookRotation(direction);
                }
            }

            return Quaternion.Normalize(from.Rotation);
        }

        private static Quaternion Yaw(float degrees)
        {
            return Quaternion.CreateFromAxisAngle(Vector3.UnitY, degrees * _degreesToRadians);
        }
    }
}
