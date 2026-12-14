using System;
using System.Collections.Generic;

namespace GameKit.Net
{
    // スナップショット 1 つ分の行を Record か Hide で渡し、最後に RemoveUnseen を呼ぶ。渡されなかった Id はそこで消える。
    // どの端末でも同じ順に巡れるよう、Id は昇順に並べる。
    public sealed class RemoteTrackSet<TPose>
    {
        private readonly Func<TPose, TPose, float, TPose> _lerp;
        private readonly SortedDictionary<int, RemoteTrack<TPose>> _tracks = new SortedDictionary<int, RemoteTrack<TPose>>();
        private readonly HashSet<int> _hidden = new HashSet<int>();
        private readonly HashSet<int> _seen = new HashSet<int>();
        private readonly List<int> _gone = new List<int>();

        public RemoteTrackSet(Func<TPose, TPose, float, TPose> lerp, int capacity = RemoteTrack<TPose>.DefaultCapacity)
        {
            // 最初の Id が届くまで作らないトラックと同じ決まりを、作る時点で確かめておく
            if (capacity < 2)
            {
                throw new ArgumentOutOfRangeException(nameof(capacity), capacity, "capacity must be at least 2");
            }

            _lerp = lerp ?? throw new ArgumentNullException(nameof(lerp));
            Capacity = capacity;
        }

        public int Capacity { get; }

        public int Count => _tracks.Count;

        public IEnumerable<int> Ids => _tracks.Keys;

        public bool Contains(int id)
        {
            return _tracks.ContainsKey(id);
        }

        public bool IsHidden(int id)
        {
            return _hidden.Contains(id);
        }

        // 初めての Id なら true。
        public bool Record(int id, int tick, TPose pose)
        {
            var added = Seen(id, out var track);
            _hidden.Remove(id);
            track.Record(tick, pose);
            return added;
        }

        // 隠れた行の姿勢は空なので記録に入れない。記録を捨てるのは、見え直したとき隠れる前の位置から滑って見えないよう、その tick から記録し直すため。
        // 初めての Id なら true。
        public bool Hide(int id)
        {
            var added = Seen(id, out var track);
            _hidden.Add(id);
            track.Clear();
            return added;
        }

        // 前に呼んでから Record も Hide もされなかった Id を消し、removed があれば昇順に足す。
        public void RemoveUnseen(ICollection<int> removed = null)
        {
            _gone.Clear();
            foreach (var id in _tracks.Keys)
            {
                if (!_seen.Contains(id))
                {
                    _gone.Add(id);
                }
            }

            foreach (var id in _gone)
            {
                _tracks.Remove(id);
                _hidden.Remove(id);
                removed?.Add(id);
            }

            _seen.Clear();
        }

        // 隠れている Id は記録が無いので false。
        public bool TrySample(int id, double tick, out TPose pose)
        {
            pose = default;
            return !_hidden.Contains(id)
                && _tracks.TryGetValue(id, out var track)
                && track.TrySample(tick, out pose);
        }

        // 置き直された人が前の位置から滑って見えないよう、その Id の記録だけを捨てる。Id は残す。
        public void Forget(int id)
        {
            if (_tracks.TryGetValue(id, out var track))
            {
                track.Clear();
            }
        }

        public void Clear()
        {
            _tracks.Clear();
            _hidden.Clear();
            _seen.Clear();
        }

        private bool Seen(int id, out RemoteTrack<TPose> track)
        {
            _seen.Add(id);
            if (_tracks.TryGetValue(id, out track))
            {
                return false;
            }

            track = new RemoteTrack<TPose>(_lerp, Capacity);
            _tracks.Add(id, track);
            return true;
        }
    }
}
