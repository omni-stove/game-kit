using System;
using System.Collections.Generic;

namespace GameKit.Core
{
    public sealed class CutsceneSpec
    {
        public const bool DefaultSkippable = true;

        // 始まった直後の押しっぱなしの入力でうっかり飛ばさないよう、頭の少しの間は飛ばさせない。
        public const float DefaultUnskippableSeconds = 1f;

        public const bool DefaultLocksInput = true;

        public const string DefaultTimeScaleReason = "cutscene";

        public CutsceneSpec(
            string id,
            IReadOnlyList<CameraShot> shots,
            bool skippable = DefaultSkippable,
            float unskippableSeconds = DefaultUnskippableSeconds,
            bool locksInput = DefaultLocksInput,
            string timeScaleReason = DefaultTimeScaleReason,
            IReadOnlyList<CutsceneSubtitle> subtitles = null,
            IReadOnlyList<CutsceneActorMove> moves = null,
            IReadOnlyList<CutsceneActorMotion> motions = null)
        {
            Id = SpecLists.Id(id, nameof(id));
            if (shots == null)
            {
                throw new ArgumentNullException(nameof(shots));
            }

            // ショットが無いと撮る姿勢が決まらないので、空のカットは読み込みで断る。
            if (shots.Count == 0)
            {
                throw new ArgumentException(nameof(shots) + " must contain at least one shot", nameof(shots));
            }

            Shots = SpecLists.UniqueById(shots, s => s.Id, nameof(shots));
            Skippable = skippable;
            UnskippableSeconds = SpecGuard.NonNegativeFinite(unskippableSeconds, nameof(unskippableSeconds));
            LocksInput = locksInput;
            TimeScaleReason = SpecGuard.ReferenceId(timeScaleReason);

            var total = 0f;
            foreach (var shot in Shots)
            {
                total += shot.Seconds;
            }

            TotalSeconds = total;
            Subtitles = SortedSubtitles(subtitles ?? Array.Empty<CutsceneSubtitle>(), total);
            Moves = SortedMoves(moves ?? Array.Empty<CutsceneActorMove>(), total);
            Motions = SortedMotions(motions ?? Array.Empty<CutsceneActorMotion>(), total);
        }

        public string Id { get; }

        public IReadOnlyList<CameraShot> Shots { get; }

        public bool Skippable { get; }

        // カットの頭からこの秒数までは、Skippable でも飛ばさせない。
        public float UnskippableSeconds { get; }

        public bool LocksInput { get; }

        // TimeScaleArbitration に渡す理由。空なら時間を止めない。
        public string TimeScaleReason { get; }

        public bool StopsTime => TimeScaleReason.Length > 0;

        // 出す時刻の早い順。
        public IReadOnlyList<CutsceneSubtitle> Subtitles { get; }

        public float TotalSeconds { get; }

        // 動き始めの早い順。
        public IReadOnlyList<CutsceneActorMove> Moves { get; }

        // 移り始めの早い順。
        public IReadOnlyList<CutsceneActorMotion> Motions { get; }

        public bool DirectsActors => Moves.Count > 0 || Motions.Count > 0;

        public CameraShot FindShot(string id)
        {
            return SpecLists.FindById(Shots, s => s.Id, id);
        }

        private static CutsceneActorMove[] SortedMoves(IReadOnlyList<CutsceneActorMove> moves, float totalSeconds)
        {
            var copy = new CutsceneActorMove[moves.Count];
            for (var i = 0; i < copy.Length; i++)
            {
                var move = moves[i] ?? throw new ArgumentException(nameof(moves) + " must not contain null", nameof(moves));

                // カットを飛ばしたときは終わりの時刻の姿勢に置くので、終わりより後まで続く移動は流したときと飛ばしたときで行き先が変わってしまう。
                if (move.EndSeconds > totalSeconds)
                {
                    throw new ArgumentOutOfRangeException(
                        nameof(moves), move.EndSeconds, "the move of '" + move.ActorId + "' to '" + move.ToAnchorId + "' ends after the cutscene ends");
                }

                copy[i] = move;
            }

            // 同じ時刻の並びを書いた順に保つよう、挿入で並べる。
            for (var i = 1; i < copy.Length; i++)
            {
                var item = copy[i];
                var j = i - 1;
                while (j >= 0 && copy[j].AtSeconds > item.AtSeconds)
                {
                    copy[j + 1] = copy[j];
                    j--;
                }

                copy[j + 1] = item;
            }

            // 同じ役者の移動が重なると、どちらの行き先に向かうかが決まらないので断る。
            for (var i = 0; i < copy.Length; i++)
            {
                for (var j = i + 1; j < copy.Length; j++)
                {
                    if (string.Equals(copy[i].ActorId, copy[j].ActorId, StringComparison.Ordinal) && copy[j].AtSeconds < copy[i].EndSeconds)
                    {
                        throw new ArgumentException(
                            "the moves of '" + copy[i].ActorId + "' to '" + copy[i].ToAnchorId + "' and to '" + copy[j].ToAnchorId + "' overlap",
                            nameof(moves));
                    }
                }
            }

            return copy;
        }

        private static CutsceneActorMotion[] SortedMotions(IReadOnlyList<CutsceneActorMotion> motions, float totalSeconds)
        {
            var copy = new CutsceneActorMotion[motions.Count];
            for (var i = 0; i < copy.Length; i++)
            {
                var motion = motions[i] ?? throw new ArgumentException(nameof(motions) + " must not contain null", nameof(motions));

                // カットが終わってから移るモーションは流れずに捨てられるので、書き間違いとして断る。
                if (motion.AtSeconds > totalSeconds)
                {
                    throw new ArgumentOutOfRangeException(
                        nameof(motions), motion.AtSeconds, "the motion '" + motion.State + "' of '" + motion.ActorId + "' starts after the cutscene ends");
                }

                copy[i] = motion;
            }

            for (var i = 1; i < copy.Length; i++)
            {
                var item = copy[i];
                var j = i - 1;
                while (j >= 0 && copy[j].AtSeconds > item.AtSeconds)
                {
                    copy[j + 1] = copy[j];
                    j--;
                }

                copy[j + 1] = item;
            }

            // 同じ役者の同じレイヤーに同じ時刻で 2 つあると、どちらのステートで残るかが決まらないので断る。
            for (var i = 1; i < copy.Length; i++)
            {
                for (var j = i - 1; j >= 0 && copy[j].AtSeconds == copy[i].AtSeconds; j--)
                {
                    if (string.Equals(copy[j].ActorId, copy[i].ActorId, StringComparison.Ordinal) && copy[j].Layer == copy[i].Layer)
                    {
                        throw new ArgumentException(
                            "the motions '" + copy[j].State + "' and '" + copy[i].State + "' of '" + copy[i].ActorId + "' start at the same time on layer " + copy[i].Layer,
                            nameof(motions));
                    }
                }
            }

            return copy;
        }

        private static CutsceneSubtitle[] SortedSubtitles(IReadOnlyList<CutsceneSubtitle> subtitles, float totalSeconds)
        {
            var copy = new CutsceneSubtitle[subtitles.Count];
            for (var i = 0; i < copy.Length; i++)
            {
                var subtitle = subtitles[i] ?? throw new ArgumentException(nameof(subtitles) + " must not contain null", nameof(subtitles));

                // カットが終わってから出す字幕は出ずに捨てられるので、書き間違いとして断る。
                if (subtitle.AtSeconds > totalSeconds)
                {
                    throw new ArgumentOutOfRangeException(
                        nameof(subtitles), subtitle.AtSeconds, "the subtitle '" + subtitle.TextKey + "' starts after the cutscene ends");
                }

                copy[i] = subtitle;
            }

            // Array.Sort は同じ時刻の並びを保たないので、書いた順を残すよう挿入で並べる。
            for (var i = 1; i < copy.Length; i++)
            {
                var item = copy[i];
                var j = i - 1;
                while (j >= 0 && copy[j].AtSeconds > item.AtSeconds)
                {
                    copy[j + 1] = copy[j];
                    j--;
                }

                copy[j + 1] = item;
            }

            return copy;
        }
    }
}
