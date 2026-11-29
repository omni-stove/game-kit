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
            IReadOnlyList<CutsceneSubtitle> subtitles = null)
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

        public CameraShot FindShot(string id)
        {
            return SpecLists.FindById(Shots, s => s.Id, id);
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
