using System;
using System.Collections.Generic;

namespace GameKit.Core
{
    public sealed class TurnOrder
    {
        private readonly List<Participant> _participants = new List<Participant>();
        private readonly List<Entry> _upcoming = new List<Entry>();
        // System.Random を使わないのは、種から出る並びが .NET の実装ごとに同じだと約束されていないため。
        private ulong _random;
        private int _joined;
        private bool _inRound;

        public TurnOrder(TurnOrderSpec spec, int seed)
        {
            Spec = spec ?? throw new ArgumentNullException(nameof(spec));
            _random = (uint)seed;
        }

        public TurnOrderSpec Spec { get; }

        public int Round { get; private set; }

        public string Current { get; private set; }

        public bool InRound => _inRound;

        public IReadOnlyList<string> Participants
        {
            get
            {
                var ids = new List<string>(_participants.Count);
                foreach (var participant in _participants)
                {
                    ids.Add(participant.Id);
                }

                return ids;
            }
        }

        public IReadOnlyList<string> Upcoming
        {
            get
            {
                var ids = new List<string>(_upcoming.Count);
                foreach (var entry in _upcoming)
                {
                    ids.Add(entry.Participant.Id);
                }

                return ids;
            }
        }

        public bool Contains(string participantId)
        {
            return IndexOf(participantId) >= 0;
        }

        public void Join(string participantId, StatSheet stats)
        {
            var id = SpecLists.Id(participantId, nameof(participantId));
            if (stats == null)
            {
                throw new ArgumentNullException(nameof(stats));
            }

            // 順番を決めるときに初めて気づくと戦闘の途中で止まるので、加えるときに断る。
            if (stats.Spec.Find(Spec.SpeedStatId) == null)
            {
                throw new ArgumentException("participant " + id + " has no stat '" + Spec.SpeedStatId + "'", nameof(stats));
            }

            if (IndexOf(id) >= 0)
            {
                throw new ArgumentException("participant " + id + " has already joined", nameof(participantId));
            }

            var participant = new Participant(id, stats, _joined++);
            _participants.Add(participant);
            if (!_inRound || !Spec.JoinersActThisRound)
            {
                return;
            }

            var entry = Rank(participant);
            var at = _upcoming.Count;
            for (var i = 0; i < _upcoming.Count; i++)
            {
                if (Compare(entry, _upcoming[i]) < 0)
                {
                    at = i;
                    break;
                }
            }

            _upcoming.Insert(at, entry);
        }

        public bool Remove(string participantId)
        {
            var index = IndexOf(participantId);
            if (index < 0)
            {
                return false;
            }

            var participant = _participants[index];
            _participants.RemoveAt(index);
            _upcoming.RemoveAll(entry => ReferenceEquals(entry.Participant, participant));
            if (string.Equals(Current, participant.Id, StringComparison.Ordinal))
            {
                Current = null;
            }

            return true;
        }

        // 素早さが変わるたびに並べ直すと、先に見せた順番と実際の順がずれるので、ラウンドの初めに一度だけ読む。
        public void StartRound()
        {
            Round++;
            Current = null;
            _upcoming.Clear();
            foreach (var participant in _participants)
            {
                _upcoming.Add(Rank(participant));
            }

            _upcoming.Sort(Compare);
            _inRound = true;
        }

        public bool TryNext(out string participantId)
        {
            if (_upcoming.Count == 0)
            {
                _inRound = false;
                Current = null;
                participantId = null;
                return false;
            }

            participantId = _upcoming[0].Participant.Id;
            _upcoming.RemoveAt(0);
            Current = participantId;
            return true;
        }

        private Entry Rank(Participant participant)
        {
            double speed = participant.Stats.Value(Spec.SpeedStatId);
            if (Spec.TieBreak == TurnOrderTieBreak.Listed)
            {
                return new Entry(participant, speed, participant.Order);
            }

            var roll = Spec.RandomSpread > 0f ? HashRandom.Unit(HashRandom.Next(ref _random)) * Spec.RandomSpread : 0d;
            return new Entry(participant, speed + roll, (int)(HashRandom.Next(ref _random) >> 33));
        }

        private static int Compare(Entry a, Entry b)
        {
            var bySpeed = b.Speed.CompareTo(a.Speed);
            if (bySpeed != 0)
            {
                return bySpeed;
            }

            var byTie = a.TieKey.CompareTo(b.TieKey);
            return byTie != 0 ? byTie : a.Participant.Order.CompareTo(b.Participant.Order);
        }

        private int IndexOf(string participantId)
        {
            var id = SpecGuard.ReferenceId(participantId);
            for (var i = 0; i < _participants.Count; i++)
            {
                if (string.Equals(_participants[i].Id, id, StringComparison.Ordinal))
                {
                    return i;
                }
            }

            return -1;
        }

        private sealed class Participant
        {
            public Participant(string id, StatSheet stats, int order)
            {
                Id = id;
                Stats = stats;
                Order = order;
            }

            public string Id { get; }

            public StatSheet Stats { get; }

            public int Order { get; }
        }

        private readonly struct Entry
        {
            public Entry(Participant participant, double speed, int tieKey)
            {
                Participant = participant;
                Speed = speed;
                TieKey = tieKey;
            }

            public Participant Participant { get; }

            public double Speed { get; }

            public int TieKey { get; }
        }
    }
}
