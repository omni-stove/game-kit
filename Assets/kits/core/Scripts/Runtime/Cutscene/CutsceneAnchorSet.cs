using System;
using System.Collections.Generic;
using GameKit.Core;
using UnityEngine;

namespace GameKit.Runtime
{
    // シーンの CutsceneAnchor を Id で集めて引き、同じ Id の重なりと引けなかった Id を知らせる。
    // JSON のカット (CutscenePlayer) と Timeline のカット (CameraShotMixer) で、目印の引き方と知らせ方がずれないよう両方がこれを使う。
    public sealed class CutsceneAnchorSet
    {
        private readonly List<CutsceneAnchor> _duplicates = new List<CutsceneAnchor>();
        private readonly HashSet<string> _reportedDuplicates = new HashSet<string>(StringComparer.Ordinal);
        private readonly HashSet<string> _reportedMissing = new HashSet<string>(StringComparer.Ordinal);
        private Dictionary<string, CutsceneAnchor> _anchors;

        public CutsceneAnchorSet()
        {
            LookUp = TryGetPose;
        }

        // CutscenePlayback と CameraShotPose に渡す引き方。毎回デリゲートを作らないよう 1 つを持ち続ける。
        public CutsceneAnchorLookup LookUp { get; }

        public bool IsCollected => _anchors != null;

        public int Count => _anchors != null ? _anchors.Count : 0;

        // 同じ Id の重なりは、ForgetReported を呼ぶまで Id ごとに 1 度だけ知らせる。Edit Mode の Timeline は毎フレーム集め直すため。
        public void Collect()
        {
            _duplicates.Clear();
            var anchors = CutsceneAnchor.CollectById(_duplicates);
            foreach (var duplicate in _duplicates)
            {
                if (_reportedDuplicates.Add(duplicate.AnchorId))
                {
                    Debug.LogWarning(CutsceneLog.DuplicateAnchor(duplicate.AnchorId, anchors[duplicate.AnchorId].name, duplicate.name), duplicate);
                }
            }

            _duplicates.Clear();
            _anchors = anchors;
        }

        public void Clear()
        {
            _anchors = null;
        }

        public void ForgetReported()
        {
            _reportedDuplicates.Clear();
            _reportedMissing.Clear();
        }

        public bool TryGetPose(string anchorId, out CutsceneAnchorPose pose)
        {
            // 再生中に壊されたり隠されたりした目印は、引けなかったものとして扱う。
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

        // 引けなかった Id のうち、まだ知らせていないものだけを report に渡す。文言は JSON 版と Timeline 版で違うので呼ぶ側が決める。
        public void ReportMissing(IReadOnlyCollection<string> missing, Action<string> report)
        {
            if (missing == null)
            {
                throw new ArgumentNullException(nameof(missing));
            }

            if (report == null)
            {
                throw new ArgumentNullException(nameof(report));
            }

            if (missing.Count == _reportedMissing.Count)
            {
                return;
            }

            foreach (var anchorId in missing)
            {
                if (_reportedMissing.Add(anchorId))
                {
                    report(anchorId);
                }
            }
        }
    }
}
