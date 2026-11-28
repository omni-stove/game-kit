using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace GameKit.Core
{
    // 目的の数を Id で持ち、目標の数を持たないのは、クエストの表を差し替えて目標が変わっても保存を読めるようにするため。
    public sealed class QuestProgress : IEquatable<QuestProgress>
    {
        private readonly string[] _objectiveIds;
        private readonly int[] _counts;

        public QuestProgress(string questId, QuestStatus status, IReadOnlyDictionary<string, int> counts = null)
        {
            QuestId = SpecLists.Id(questId, nameof(questId));
            if (status == QuestStatus.NotAccepted)
            {
                throw new ArgumentOutOfRangeException(nameof(status), status, "a quest that is not accepted has no progress");
            }

            Status = SpecGuard.Defined(status, nameof(status));

            var ids = new List<string>();
            var byId = new Dictionary<string, int>(StringComparer.Ordinal);
            if (counts != null)
            {
                foreach (var pair in counts)
                {
                    var id = SpecLists.Id(pair.Key, nameof(counts));
                    if (byId.ContainsKey(id))
                    {
                        throw new ArgumentException("counts contains the objective '" + id + "' twice", nameof(counts));
                    }

                    byId.Add(id, SpecGuard.NonNegative(pair.Value, nameof(counts)));
                    ids.Add(id);
                }
            }

            // 辞書の並びは決まらないので、保存と比べ合わせが毎回同じになるよう Id の順に並べる。
            ids.Sort(StringComparer.Ordinal);
            _objectiveIds = ids.ToArray();
            _counts = new int[_objectiveIds.Length];
            for (var i = 0; i < _counts.Length; i++)
            {
                _counts[i] = byId[_objectiveIds[i]];
            }
        }

        public string QuestId { get; }

        public QuestStatus Status { get; }

        public IReadOnlyList<string> ObjectiveIds => _objectiveIds;

        public int CountOf(string objectiveId)
        {
            var index = objectiveId == null ? -1 : Array.IndexOf(_objectiveIds, objectiveId);
            return index < 0 ? 0 : _counts[index];
        }

        public IReadOnlyDictionary<string, int> Counts
        {
            get
            {
                var map = new Dictionary<string, int>(StringComparer.Ordinal);
                for (var i = 0; i < _objectiveIds.Length; i++)
                {
                    map.Add(_objectiveIds[i], _counts[i]);
                }

                return map;
            }
        }

        public bool Equals(QuestProgress other)
        {
            if (other is null)
            {
                return false;
            }

            if (!string.Equals(QuestId, other.QuestId, StringComparison.Ordinal) || Status != other.Status
                || _objectiveIds.Length != other._objectiveIds.Length)
            {
                return false;
            }

            for (var i = 0; i < _objectiveIds.Length; i++)
            {
                if (!string.Equals(_objectiveIds[i], other._objectiveIds[i], StringComparison.Ordinal) || _counts[i] != other._counts[i])
                {
                    return false;
                }
            }

            return true;
        }

        public override bool Equals(object obj)
        {
            return obj is QuestProgress other && Equals(other);
        }

        public override int GetHashCode()
        {
            var hash = HashCode.Combine(StringComparer.Ordinal.GetHashCode(QuestId), Status);
            for (var i = 0; i < _objectiveIds.Length; i++)
            {
                hash = HashCode.Combine(hash, StringComparer.Ordinal.GetHashCode(_objectiveIds[i]), _counts[i]);
            }

            return hash;
        }

        public override string ToString()
        {
            var builder = new StringBuilder();
            builder.Append(QuestId).Append(' ').Append(Status.ToString());
            for (var i = 0; i < _objectiveIds.Length; i++)
            {
                builder.Append(' ').Append(_objectiveIds[i]).Append('=').Append(_counts[i].ToString(CultureInfo.InvariantCulture));
            }

            return builder.ToString();
        }
    }
}
