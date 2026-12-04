using System;
using System.Collections.Generic;
using System.Globalization;
using System.Numerics;
using System.Text;

namespace GameKit.Core
{
    public sealed class FastTravelPoints
    {
        public const int SaveVersion = 1;

        public const string VersionItem = "version";
        public const string DiscoveredItem = "discovered";

        private readonly HashSet<string> _discovered = new HashSet<string>(StringComparer.Ordinal);

        public FastTravelPoints(FastTravelSpec spec = null)
        {
            Spec = spec ?? FastTravelSpec.Default;
            AddStartPoints();
        }

        public FastTravelSpec Spec { get; }

        public int DiscoveredCount => _discovered.Count;

        // 表の並びで返し、地図の一覧の順をセーブや見つけた順で変えない。
        public IReadOnlyList<FastTravelPoint> Discovered
        {
            get
            {
                var list = new List<FastTravelPoint>(_discovered.Count);
                foreach (var point in Spec.Points)
                {
                    if (_discovered.Contains(point.Id))
                    {
                        list.Add(point);
                    }
                }

                return list;
            }
        }

        public bool IsDiscovered(string id)
        {
            return id != null && _discovered.Contains(id);
        }

        public bool Discover(string id)
        {
            var point = Spec.Find(id) ?? throw new ArgumentException("id '" + id + "' is not a fast travel point", nameof(id));
            return _discovered.Add(point.Id);
        }

        public IReadOnlyList<FastTravelPoint> DiscoverNear(Vector3 position)
        {
            MinimapContact.RequireFinite(position, nameof(position));
            var radiusSquared = Spec.DiscoverRadius * Spec.DiscoverRadius;
            var found = new List<FastTravelPoint>();
            foreach (var point in Spec.Points)
            {
                if (Vector3.DistanceSquared(point.Position, position) <= radiusSquared && _discovered.Add(point.Id))
                {
                    found.Add(point);
                }
            }

            return found;
        }

        // 止める理由は呼び出し側の状態 (戦闘中・乗り物の上など) なので Id で受け取り、最初に当たったものを返して UI に理由を出させる。
        public FastTravelRefusal Check(string destinationId, IReadOnlyList<string> blockerIds, out FastTravelPoint destination, out string blockerId)
        {
            destination = null;
            blockerId = null;
            var point = Spec.Find(destinationId);
            if (point == null)
            {
                return FastTravelRefusal.UnknownDestination;
            }

            if (!_discovered.Contains(point.Id))
            {
                return FastTravelRefusal.Undiscovered;
            }

            if (blockerIds != null)
            {
                foreach (var id in blockerIds)
                {
                    if (!string.IsNullOrWhiteSpace(id))
                    {
                        blockerId = id.Trim();
                        return FastTravelRefusal.Blocked;
                    }
                }
            }

            destination = point;
            return FastTravelRefusal.None;
        }

        public FastTravelRefusal Check(string destinationId, IReadOnlyList<string> blockerIds = null)
        {
            return Check(destinationId, blockerIds, out _, out _);
        }

        public string ToJson()
        {
            var builder = new StringBuilder();
            builder.Append("{\"").Append(VersionItem).Append("\":").Append(SaveVersion.ToString(CultureInfo.InvariantCulture))
                .Append(",\"").Append(DiscoveredItem).Append("\":[");
            var first = true;
            foreach (var point in Spec.Points)
            {
                if (!_discovered.Contains(point.Id))
                {
                    continue;
                }

                if (!first)
                {
                    builder.Append(',');
                }

                SaveJson.AppendString(builder, point.Id);
                first = false;
            }

            builder.Append("]}");
            return builder.ToString();
        }

        // 読めないときは今の状態を残し、壊れたセーブで見つけた移動先を消さない。
        public bool TryRestore(string text, out string problem)
        {
            if (string.IsNullOrWhiteSpace(text))
            {
                problem = "the saved fast travel points are empty";
                return false;
            }

            object parsed;
            try
            {
                parsed = SaveJson.Parse(text);
            }
            catch (FormatException e)
            {
                problem = "the saved fast travel points are not valid JSON: " + e.Message;
                return false;
            }

            if (!(parsed is Dictionary<string, object> root))
            {
                problem = "the saved fast travel points are not a JSON object";
                return false;
            }

            if (!root.TryGetValue(VersionItem, out var version) || !(version is long number) || number != SaveVersion)
            {
                problem = "the saved fast travel points have an unknown version";
                return false;
            }

            if (!root.TryGetValue(DiscoveredItem, out var discoveredValue) || !(discoveredValue is List<object> list))
            {
                problem = "the saved fast travel points have no discovered list";
                return false;
            }

            var ids = new List<string>(list.Count);
            for (var i = 0; i < list.Count; i++)
            {
                if (!(list[i] is string id) || string.IsNullOrWhiteSpace(id))
                {
                    problem = "entry " + i.ToString(CultureInfo.InvariantCulture) + " of the saved discovered list is not an id";
                    return false;
                }

                ids.Add(id.Trim());
            }

            _discovered.Clear();
            AddStartPoints();
            foreach (var id in ids)
            {
                // 保存した後に表から外した移動先へは飛べないので、表に無い Id は持ち越さない。
                if (Spec.Find(id) != null)
                {
                    _discovered.Add(id);
                }
            }

            problem = null;
            return true;
        }

        // 初めから開いている移動先は、後から表に足したものも古いセーブで使えるよう、戻すときにも開き直す。
        private void AddStartPoints()
        {
            foreach (var point in Spec.Points)
            {
                if (point.DiscoveredAtStart)
                {
                    _discovered.Add(point.Id);
                }
            }
        }
    }
}
