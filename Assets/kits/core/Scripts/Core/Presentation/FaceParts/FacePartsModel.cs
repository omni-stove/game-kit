using System;
using System.Collections.Generic;

namespace GameKit.Core
{
    // コマの行き来を止めるため、パーツごとに今のコマの欄を覚える。
    public sealed class FacePartsModel
    {
        private readonly int[] _entries;
        private readonly FacePartPose[] _poses;

        public FacePartsModel(FacePartsSpec spec)
        {
            Spec = spec ?? throw new ArgumentNullException(nameof(spec));
            _entries = new int[spec.Parts.Count];
            _poses = new FacePartPose[spec.Parts.Count];
            Reset();
        }

        public FacePartsSpec Spec { get; }

        public FaceViewAngles View { get; private set; }

        public IReadOnlyList<FacePartPose> Poses => _poses;

        public void Step(FaceViewAngles view)
        {
            View = view;
            for (var i = 0; i < _poses.Length; i++)
            {
                var part = Spec.Parts[i];
                var sideYaw = part.SideYaw(view.Yaw);
                if (!part.CellEntryHolds(_entries[i], sideYaw, Spec.CellHysteresis))
                {
                    _entries[i] = part.CellEntryAt(sideYaw);
                }

                var cell = _entries[i] < 0 ? 0 : part.Cells[_entries[i]].Cell;
                _poses[i] = new FacePartPose(part.Id, part.OffsetAt(view), cell);
            }
        }

        // カットで視点が飛んだときなど、前のコマに引きずられずに今の角度のコマを選び直す。
        public void Reset()
        {
            Step(FaceViewAngles.Front);

            // 正面で選んだ欄を残すと、次の角度でもその欄に留まろうとするので、欄は空に戻す。
            for (var i = 0; i < _entries.Length; i++)
            {
                _entries[i] = -1;
            }
        }

        public bool TryFind(string id, out FacePartPose pose)
        {
            if (id != null)
            {
                foreach (var candidate in _poses)
                {
                    if (string.Equals(candidate.Id, id, StringComparison.Ordinal))
                    {
                        pose = candidate;
                        return true;
                    }
                }
            }

            pose = default;
            return false;
        }
    }
}
