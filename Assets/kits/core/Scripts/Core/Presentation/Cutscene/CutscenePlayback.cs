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
        private readonly CutsceneSubtitle[] _subtitles;
        private readonly CameraPose? _startPose;
        private readonly List<CutsceneSubtitle> _dueSubtitles = new List<CutsceneSubtitle>();
        private readonly HashSet<string> _missingAnchorIds = new HashSet<string>(StringComparer.Ordinal);
        private readonly HashSet<string> _missingActorIds = new HashSet<string>(StringComparer.Ordinal);
        private readonly ICutsceneActors _actors;
        private readonly List<string> _actorIds = new List<string>();
        private readonly Dictionary<string, CutsceneAnchorPose> _actorStarts = new Dictionary<string, CutsceneAnchorPose>(StringComparer.Ordinal);
        private readonly HashSet<string> _settledActors = new HashSet<string>(StringComparer.Ordinal);
        private readonly List<CutsceneActorMotion> _dueMotions = new List<CutsceneActorMotion>();
        private int _nextSubtitle;
        private int _nextMotion;
        private bool _jumping;

        // startPose を受け取るのは、その時のカメラから切り替えずに最初のショットの Blend で入れるようにするため。
        public CutscenePlayback(
            CutsceneSpec spec,
            CutsceneAnchorLookup anchors,
            float motionScale = 1f,
            string fromShotId = null,
            string toShotId = null,
            CameraPose? startPose = null,
            ICutsceneActors actors = null)
        {
            Spec = spec ?? throw new ArgumentNullException(nameof(spec));
            _anchors = anchors ?? throw new ArgumentNullException(nameof(anchors));
            _actors = actors;

            // AccessibilitySettings.MotionScale と同じ幅にそろえ、動きを強めるのには使わせない。
            MotionScale = SpecGuard.Fraction(motionScale, nameof(motionScale));

            FirstShotIndex = fromShotId == null ? 0 : ShotIndexOf(spec, fromShotId, nameof(fromShotId));
            LastShotIndex = toShotId == null ? spec.Shots.Count - 1 : ShotIndexOf(spec, toShotId, nameof(toShotId));
            if (LastShotIndex < FirstShotIndex)
            {
                throw new ArgumentException(
                    "the shot '" + spec.Shots[LastShotIndex].Id + "' comes before the shot '" + spec.Shots[FirstShotIndex].Id + "' in " + spec.Id,
                    nameof(toShotId));
            }

            var offset = 0f;
            for (var i = 0; i < FirstShotIndex; i++)
            {
                offset += spec.Shots[i].Seconds;
            }

            StartSeconds = offset;
            _shotStarts = new float[LastShotIndex - FirstShotIndex + 1];
            var start = 0f;
            var end = offset;
            for (var i = 0; i < _shotStarts.Length; i++)
            {
                _shotStarts[i] = start;
                start += spec.Shots[FirstShotIndex + i].Seconds;
                end += spec.Shots[FirstShotIndex + i].Seconds;
            }

            DurationSeconds = start;
            _subtitles = SubtitlesBetween(spec, offset, end, LastShotIndex == spec.Shots.Count - 1);
            _startPose = startPose;

            Current = startPose ?? new CameraPose(Vector3.Zero, Quaternion.Identity, spec.Shots[FirstShotIndex].Fov);
            CaptureActors();
            Evaluate();
        }

        public CutsceneSpec Spec { get; }

        public float MotionScale { get; }

        public int FirstShotIndex { get; }

        public int LastShotIndex { get; }

        public float StartSeconds { get; }

        public float DurationSeconds { get; }

        public float ElapsedSeconds { get; private set; }

        public int ShotIndex { get; private set; }

        public CameraShot CurrentShot => Spec.Shots[ShotIndex];

        public string CurrentShotId => CurrentShot.Id;

        // 揺れを姿勢に含めないのは、ShakeTrauma を CameraShakeModel に渡し、ほかの揺れと同じ仕組みで重ねるため。
        public CameraPose Current { get; private set; }

        // 目印を引けて姿勢が一度でも決まったか。false の間の Current は初期値なので、カメラに書かない。
        public bool HasPose { get; private set; }

        public float ShakeTrauma { get; private set; }

        public bool IsBlending { get; private set; }

        public bool IsFinished { get; private set; }

        public bool WasSkipped { get; private set; }

        public bool WasFastForwarded { get; private set; }

        public bool CanSkip => !IsFinished && Spec.Skippable && ElapsedSeconds >= Spec.UnskippableSeconds;

        public IReadOnlyList<CutsceneSubtitle> DueSubtitles => _dueSubtitles;

        // 引けなかった目印の Id。引けない間は姿勢を前のまま止めるので、ログで書き間違いを示すために残す。
        public IReadOnlyCollection<string> MissingAnchorIds => _missingAnchorIds;

        // 引けなかった役者の Id。その役者は動かさない。
        public IReadOnlyCollection<string> MissingActorIds => _missingActorIds;

        public void Advance(float deltaSeconds)
        {
            SpecGuard.NonNegativeFinite(deltaSeconds, nameof(deltaSeconds));

            _dueSubtitles.Clear();
            if (IsFinished)
            {
                return;
            }

            ElapsedSeconds = Math.Min(DurationSeconds, ElapsedSeconds + deltaSeconds);
            if (ElapsedSeconds >= DurationSeconds)
            {
                IsFinished = true;
            }

            // 終わりでは範囲の字幕を残さず出す。頭の時刻と経過の和が、範囲の終わりの時刻と丸めで食い違っても落とさないため。
            var now = StartSeconds + ElapsedSeconds;
            while (_nextSubtitle < _subtitles.Length && (IsFinished || _subtitles[_nextSubtitle].AtSeconds <= now))
            {
                _dueSubtitles.Add(_subtitles[_nextSubtitle]);
                _nextSubtitle++;
            }

            Evaluate();
        }

        public bool Skip()
        {
            if (!CanSkip)
            {
                return false;
            }

            JumpToEnd();
            WasSkipped = true;
            return true;
        }

        // 遊ぶ人の入力ではなくゲームの都合で終えるので、Skippable とスキップできない秒数を見ない。
        public bool FastForward()
        {
            if (IsFinished)
            {
                return false;
            }

            JumpToEnd();
            WasFastForwarded = true;
            return true;
        }

        public static Quaternion LookRotation(Vector3 forward)
        {
            return CameraShotPose.LookRotation(forward);
        }

        // ショットの Blend はショットの尺に収まるので、終わりの姿勢は前のショットに左右されず、そのショットだけで決まる。
        public static bool TryShotEndPose(
            CutsceneSpec spec,
            string shotId,
            CutsceneAnchorLookup anchors,
            out CameraPose pose,
            float motionScale = 1f,
            ICollection<string> missingAnchorIds = null)
        {
            if (spec == null)
            {
                throw new ArgumentNullException(nameof(spec));
            }

            var shot = spec.Shots[ShotIndexOf(spec, shotId, nameof(shotId))];
            return CameraShotPose.TryEvaluate(shot, shot.Seconds, motionScale, anchors, out pose, missingAnchorIds);
        }

        private static int ShotIndexOf(CutsceneSpec spec, string shotId, string paramName)
        {
            if (shotId == null)
            {
                throw new ArgumentNullException(paramName);
            }

            for (var i = 0; i < spec.Shots.Count; i++)
            {
                if (string.Equals(spec.Shots[i].Id, shotId, StringComparison.Ordinal))
                {
                    return i;
                }
            }

            throw new ArgumentException("no shot '" + shotId + "' in " + spec.Id, paramName);
        }

        // ショットの境目の字幕は後ろのショットのものとする。終わりちょうどの字幕は、範囲の終わりがカットの終わりのときだけ含める。
        private static CutsceneSubtitle[] SubtitlesBetween(CutsceneSpec spec, float startSeconds, float endSeconds, bool toTheEnd)
        {
            var found = new List<CutsceneSubtitle>(spec.Subtitles.Count);
            foreach (var subtitle in spec.Subtitles)
            {
                if (subtitle.AtSeconds >= startSeconds && (toTheEnd || subtitle.AtSeconds < endSeconds))
                {
                    found.Add(subtitle);
                }
            }

            return found.ToArray();
        }

        private void JumpToEnd()
        {
            // 飛ばした先の字幕は見せないので、出さずに読み終えたことにする。
            _dueSubtitles.Clear();
            _nextSubtitle = _subtitles.Length;
            ElapsedSeconds = DurationSeconds;
            IsFinished = true;
            _jumping = true;
            try
            {
                Evaluate();
            }
            finally
            {
                _jumping = false;
            }
        }

        // 移動の始まりの姿勢を、カットを始めたときの姿勢で決めておく。動くたびに今の姿勢から引き直すと、移動が先へ進むほど遅くなる。
        private void CaptureActors()
        {
            if (_actors == null)
            {
                return;
            }

            foreach (var actorId in CutsceneActorPoses.ActorIds(Spec))
            {
                if (_actors.TryGetPose(actorId, out var pose))
                {
                    _actorIds.Add(actorId);
                    _actorStarts[actorId] = pose;
                }
                else
                {
                    _missingActorIds.Add(actorId);
                }
            }
        }

        // 目印は役者に付いていることがあるので、カメラの姿勢を決める前に役者を置く。
        private void PlaceActors()
        {
            var now = StartSeconds + ElapsedSeconds;
            foreach (var actorId in _actorIds)
            {
                if (_settledActors.Contains(actorId))
                {
                    continue;
                }

                if (CutsceneActorPoses.TryPoseAt(Spec, actorId, now, _actorStarts[actorId], _anchors, out var pose, _missingAnchorIds, StartSeconds))
                {
                    _actors.Place(actorId, pose);
                }

                // 動き終えた役者を毎フレーム置き直すと、カットの残りの間にゲームが動かした分を書き戻してしまう。
                if (CutsceneActorPoses.IsSettled(Spec, actorId, now))
                {
                    _settledActors.Add(actorId);
                }
            }
        }

        // 1 フレームで同じ役者とレイヤーのモーションを幾つも越えたら、途中のステートへ移ってすぐ移り直さないよう、最後のものだけを流す。
        private void AnimateActors()
        {
            if (_actors == null)
            {
                return;
            }

            var now = StartSeconds + ElapsedSeconds;
            _dueMotions.Clear();
            while (_nextMotion < Spec.Motions.Count && CutsceneActorPoses.IsDue(Spec, Spec.Motions[_nextMotion], now))
            {
                var motion = Spec.Motions[_nextMotion];
                _nextMotion++;
                if (_missingActorIds.Contains(motion.ActorId))
                {
                    continue;
                }

                var index = _dueMotions.FindIndex(m => CutsceneActorPoses.SameTrack(m, motion));
                if (index >= 0)
                {
                    _dueMotions[index] = motion;
                }
                else
                {
                    _dueMotions.Add(motion);
                }
            }

            foreach (var motion in _dueMotions)
            {
                var offset = now - motion.AtSeconds;

                // 飛ばしたときは、移り終えた後の見た目にそろえるため切り替える。
                var blend = !_jumping && offset < motion.FadeSeconds;
                _actors.Animate(motion.ActorId, motion, offset, blend);
            }
        }

        private void Evaluate()
        {
            PlaceActors();
            AnimateActors();
            var index = IndexAt(ElapsedSeconds);
            ShotIndex = FirstShotIndex + index;
            var shot = Spec.Shots[ShotIndex];
            var local = ElapsedSeconds - _shotStarts[index];
            var hasPose = TryPose(shot, local, out var pose);
            var trauma = shot.ShakeTrauma;

            IsBlending = false;
            if (shot.Blend.Kind != CameraBlendKind.Cut && local < shot.Blend.Seconds)
            {
                var weight = shot.Blend.Weight(local / shot.Blend.Seconds);
                if (index > 0)
                {
                    var previous = Spec.Shots[ShotIndex - 1];
                    trauma = previous.ShakeTrauma + ((shot.ShakeTrauma - previous.ShakeTrauma) * weight);
                    IsBlending = true;

                    // 前のショットを動かし続けず終わりの姿勢で止めるのは、前のショットの尺を越えた時刻の姿勢は書かれていないため。
                    if (TryPose(previous, previous.Seconds, out var from))
                    {
                        pose = hasPose ? CameraPose.Lerp(from, pose, weight) : from;
                        hasPose = true;
                    }
                }
                else if (_startPose.HasValue)
                {
                    // 外のカメラの揺れはこの再生が重ねたものではないので、揺れは 0 から移る。
                    trauma = shot.ShakeTrauma * weight;
                    IsBlending = true;
                    pose = hasPose ? CameraPose.Lerp(_startPose.Value, pose, weight) : _startPose.Value;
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
