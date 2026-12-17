using System;
using System.Collections.Generic;
using System.Numerics;

namespace GameKit.Core
{
    public static class CutsceneActorPoses
    {
        // カットが動かす役者の Id を、移動を先、モーションを後にして、初めて出てくる順に返す。
        public static IReadOnlyList<string> ActorIds(CutsceneSpec spec)
        {
            if (spec == null)
            {
                throw new ArgumentNullException(nameof(spec));
            }

            var ids = new List<string>();
            foreach (var move in spec.Moves)
            {
                if (!ids.Contains(move.ActorId))
                {
                    ids.Add(move.ActorId);
                }
            }

            foreach (var motion in spec.Motions)
            {
                if (!ids.Contains(motion.ActorId))
                {
                    ids.Add(motion.ActorId);
                }
            }

            return ids;
        }

        // seconds の時点で移り始めているモーションか。ショットの境目ちょうどのモーションは後ろのショットのものとし、カットの終わりちょうどのものだけ含める。
        public static bool IsDue(CutsceneSpec spec, CutsceneActorMotion motion, float seconds)
        {
            if (spec == null)
            {
                throw new ArgumentNullException(nameof(spec));
            }

            if (motion == null)
            {
                throw new ArgumentNullException(nameof(motion));
            }

            return motion.AtSeconds < seconds || (motion.AtSeconds <= seconds && seconds >= spec.TotalSeconds);
        }

        // seconds の時点で、役者とレイヤーごとに最後に移り始めたモーション。飛ばした先で、そこまでのモーションを全部流さずに済ませる。
        public static IReadOnlyList<CutsceneActorMotion> LatestMotions(CutsceneSpec spec, float seconds)
        {
            if (spec == null)
            {
                throw new ArgumentNullException(nameof(spec));
            }

            var latest = new List<CutsceneActorMotion>();
            foreach (var motion in spec.Motions)
            {
                if (!IsDue(spec, motion, seconds))
                {
                    break;
                }

                var index = latest.FindIndex(m => SameTrack(m, motion));
                if (index >= 0)
                {
                    latest[index] = motion;
                }
                else
                {
                    latest.Add(motion);
                }
            }

            return latest;
        }

        public static bool SameTrack(CutsceneActorMotion a, CutsceneActorMotion b)
        {
            if (a == null)
            {
                throw new ArgumentNullException(nameof(a));
            }

            if (b == null)
            {
                throw new ArgumentNullException(nameof(b));
            }

            return a.Layer == b.Layer && string.Equals(a.ActorId, b.ActorId, StringComparison.Ordinal);
        }

        // カットの頭から seconds のときの役者の姿勢。前の移動を終えた姿勢から次の移動を始めるので、どの時刻へ飛んでも同じ姿勢になる。
        // まだ一つも動き始めていなければ、役者に触らないよう false を返す。目印を引けなかった移動はその手前の姿勢で止め、missingAnchorIds に足す。
        public static bool TryPoseAt(
            CutsceneSpec spec,
            string actorId,
            float seconds,
            CutsceneAnchorPose start,
            CutsceneAnchorLookup anchors,
            out CutsceneAnchorPose pose,
            ICollection<string> missingAnchorIds = null,
            float startSeconds = 0f)
        {
            if (spec == null)
            {
                throw new ArgumentNullException(nameof(spec));
            }

            if (anchors == null)
            {
                throw new ArgumentNullException(nameof(anchors));
            }

            pose = start;
            var moved = false;
            foreach (var move in spec.Moves)
            {
                if (!string.Equals(move.ActorId, actorId, StringComparison.Ordinal))
                {
                    continue;
                }

                if (seconds < move.AtSeconds)
                {
                    break;
                }

                var isFirst = !moved;
                moved = true;
                if (!anchors(move.ToAnchorId, out var target))
                {
                    missingAnchorIds?.Add(move.ToAnchorId);
                    break;
                }

                // 終わりちょうどの時刻で丸めにより 1 に届かず、移動先から僅かにずれたまま残らないよう、終わりを越えたら割らずに 1 にする。
                // start は startSeconds の時刻の姿勢なので、その時刻に進んでいる途中の最初の移動は、そこから行き先まで残りの分だけ補間する。
                // 直線の補間は途中から引き直しても同じ道筋になるので、始まりの姿勢を逆算せずに済む。
                var from = isFirst && move.AtSeconds < startSeconds && startSeconds < move.EndSeconds ? startSeconds : move.AtSeconds;
                var progress = seconds >= move.EndSeconds ? 1f : (seconds - from) / (move.EndSeconds - from);
                pose = Lerp(pose, target, progress);
                if (progress < 1f)
                {
                    break;
                }
            }

            return moved;
        }

        // 時刻が最後の移動の終わりを越えていれば、それ以上姿勢が変わらない。
        public static bool IsSettled(CutsceneSpec spec, string actorId, float seconds)
        {
            if (spec == null)
            {
                throw new ArgumentNullException(nameof(spec));
            }

            for (var i = spec.Moves.Count - 1; i >= 0; i--)
            {
                var move = spec.Moves[i];
                if (string.Equals(move.ActorId, actorId, StringComparison.Ordinal))
                {
                    return seconds >= move.EndSeconds;
                }
            }

            return true;
        }

        // ショットの終わりの時刻。shotId が null ならカットの終わり。
        public static float ShotEndSeconds(CutsceneSpec spec, string shotId)
        {
            if (spec == null)
            {
                throw new ArgumentNullException(nameof(spec));
            }

            if (shotId == null)
            {
                return spec.TotalSeconds;
            }

            var end = 0f;
            foreach (var shot in spec.Shots)
            {
                end += shot.Seconds;
                if (string.Equals(shot.Id, shotId, StringComparison.Ordinal))
                {
                    return end;
                }
            }

            throw new ArgumentException("no shot '" + shotId + "' in " + spec.Id, nameof(shotId));
        }

        // ショットの始まりの時刻。shotId が null ならカットの頭。
        public static float ShotStartSeconds(CutsceneSpec spec, string shotId)
        {
            if (shotId == null)
            {
                return 0f;
            }

            var end = ShotEndSeconds(spec, shotId);
            return end - spec.FindShot(shotId).Seconds;
        }

        private static CutsceneAnchorPose Lerp(CutsceneAnchorPose from, CutsceneAnchorPose to, float t)
        {
            if (t >= 1f)
            {
                return to;
            }

            return new CutsceneAnchorPose(
                Vector3.Lerp(from.Position, to.Position, t),
                Quaternion.Slerp(from.Rotation, to.Rotation, t));
        }
    }
}
