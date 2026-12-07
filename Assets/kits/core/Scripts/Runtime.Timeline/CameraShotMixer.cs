using System;
using System.Collections.Generic;
using GameKit.Core;
using UnityEngine;
using UnityEngine.Playables;

namespace GameKit.Runtime.Timeline
{
    // 1 つのクリップの姿勢は CutscenePlayback と同じ CameraShotPose で求め、ここは重みで混ぜてカメラに当てるだけを受け持つ。
    public sealed class CameraShotMixer : PlayableBehaviour
    {
        private const float _fullWeight = 1f - 1e-4f;

        private readonly HashSet<string> _missingAnchorIds = new HashSet<string>(StringComparer.Ordinal);
        private readonly CutsceneAnchorSet _anchors = new CutsceneAnchorSet();
        private readonly Action<string> _reportMissingAnchor;

        private float _motionScale = 1f;
        private Camera _target;
        private SavedCameraPose _saved;

        public CameraShotMixer()
        {
            _reportMissingAnchor = ReportMissingAnchor;
        }

        // 動きの量と揺れに掛ける倍率。CameraShotTrack が AccessibilitySettings.MotionScale を入れる。
        public float MotionScale
        {
            get => _motionScale;
            set => _motionScale = SpecGuard.Fraction(value, nameof(value));
        }

        // ログで Timeline の持ち主を示すための名前。
        public string OwnerName { get; set; } = string.Empty;

        // 揺れを除いた、直前の ProcessFrame で混ぜた姿勢。
        public CameraPose Current { get; private set; }

        // 直前の ProcessFrame で姿勢を決めてカメラに書いたか。false ならカメラは前の姿勢のまま。
        public bool HasPose { get; private set; }

        // 重なったクリップの trauma を重みで混ぜ、MotionScale を掛けたもの。
        public float ShakeTrauma { get; private set; }

        public IReadOnlyCollection<string> MissingAnchorIds => _missingAnchorIds;

        public override void OnGraphStart(Playable playable)
        {
            // 再生の頭で集め直し、止めている間に足した目印も引けるようにする。
            _anchors.Clear();
        }

        public override void OnPlayableDestroy(Playable playable)
        {
            // Edit Mode では Timeline が GatherProperties で預かった値に戻すので、二重に戻さないよう Play Mode だけで戻す。
            if (Application.isPlaying && _saved.IsSaved && _target != null)
            {
                _saved.Restore(_target);
            }

            _saved = default;
            _target = null;
            _anchors.Clear();
        }

        public override void ProcessFrame(Playable playable, FrameData info, object playerData)
        {
            var camera = playerData as Camera;
            if (camera == null)
            {
                HasPose = false;
                return;
            }

            if (!_saved.IsSaved || _target != camera)
            {
                _target = camera;
                _saved = SavedCameraPose.Save(camera);
            }

            // Edit Mode では目印を動かしたり足したりしながらスクラブするので、毎回シーンから集め直す。
            if (!_anchors.IsCollected || !Application.isPlaying)
            {
                _anchors.Collect();
            }

            Evaluate(playable);
            _anchors.ReportMissing(_missingAnchorIds, _reportMissingAnchor);
            if (!HasPose)
            {
                return;
            }

            SavedCameraPose.Write(camera, Current);
        }

        private void Evaluate(Playable playable)
        {
            var activeWeight = 0f;
            var posedWeight = 0f;
            var traumaWeight = 0f;
            var trauma = 0f;
            var mixed = default(CameraPose);
            var posed = false;

            var count = playable.GetInputCount();
            for (var i = 0; i < count; i++)
            {
                var weight = playable.GetInputWeight(i);
                if (!(weight > 0f))
                {
                    continue;
                }

                var input = playable.GetInput(i);
                if (!input.IsValid() || input.GetPlayableType() != typeof(CameraShotBehaviour))
                {
                    continue;
                }

                var behaviour = ((ScriptPlayable<CameraShotBehaviour>)input).GetBehaviour();
                if (behaviour == null)
                {
                    continue;
                }

                activeWeight += weight;
                if (!behaviour.TryGetShot(input, out var shot, out var localSeconds))
                {
                    continue;
                }

                traumaWeight += weight;
                trauma += shot.ShakeTrauma * weight;

                // 引けないクリップは混ぜずに、その重みを引けたクリップに回す。JSON 版が引けないショットを前のショットの姿勢で埋めるのとそろえる。
                if (!CameraShotPose.TryEvaluate(shot, localSeconds, _motionScale, _anchors.LookUp, out var pose, _missingAnchorIds))
                {
                    continue;
                }

                posedWeight += weight;
                mixed = posed ? CameraPose.Lerp(mixed, pose, weight / posedWeight) : pose;
                posed = true;
            }

            ShakeTrauma = (traumaWeight > 1f ? trauma / traumaWeight : trauma) * _motionScale;
            HasPose = posed;
            if (!HasPose)
            {
                return;
            }

            // クリップの重みの和が 1 に満たないのは Timeline の頭や間の緩急なので、再生を始める前のカメラの姿勢から移る。
            // 1 と比べないのは、重なりの曲線 2 本の和が丸めで 1 をわずかに割り、重なりの間ずっと元の姿勢が混ざるのを避けるため。
            if (activeWeight < _fullWeight && _saved.IsSaved)
            {
                mixed = CameraPose.Lerp(_saved.Pose, mixed, activeWeight);
            }

            Current = mixed;
        }

        private void ReportMissingAnchor(string anchorId)
        {
            Debug.LogWarning(CameraShotTimelineLog.MissingAnchor(anchorId, OwnerName));
        }
    }
}
