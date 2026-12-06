using System;
using System.Collections.Generic;
using GameKit.Core;

namespace Rts.Core
{
    // 1 つの陣営の班の組み分け。声で班の名前を言っても、Ctrl+数字で組んだ数字を押しても、同じ組を指す。
    // 1 つのユニットは 1 つの班にだけ入る。数字の組と同じく、別の班に組み直すと前の班から外れる。
    public sealed class Squads
    {
        private readonly List<SquadSpec> _specs;
        private readonly Dictionary<string, List<int>> _members = new Dictionary<string, List<int>>(StringComparer.Ordinal);
        private readonly Dictionary<int, string> _squadOf = new Dictionary<int, string>();

        public Squads(string factionId, IReadOnlyList<SquadSpec> specs)
        {
            FactionId = factionId ?? throw new ArgumentNullException(nameof(factionId));
            if (specs == null)
            {
                throw new ArgumentNullException(nameof(specs));
            }

            _specs = new List<SquadSpec>(SpecLists.UniqueById(specs, spec => spec.Id, nameof(specs)));
            var numbers = new HashSet<int>();
            foreach (var spec in _specs)
            {
                if (!numbers.Add(spec.Number))
                {
                    throw new ArgumentException("the squad '" + spec.Id + "' uses the number " + spec.Number + ", as another squad does", nameof(specs));
                }

                _members.Add(spec.Id, new List<int>());
            }
        }

        public string FactionId { get; }

        public IReadOnlyList<SquadSpec> Specs => _specs;

        public SquadSpec Find(string squadId)
        {
            return SpecLists.FindById(_specs, spec => spec.Id, squadId);
        }

        // Ctrl+数字の数字から班を引く。その数字の班が無ければ null。
        public SquadSpec FindByNumber(int number)
        {
            foreach (var spec in _specs)
            {
                if (spec.Number == number)
                {
                    return spec;
                }
            }

            return null;
        }

        // 班をこのユニットだけにする。Ctrl+数字と同じ。
        public void Assign(string squadId, IReadOnlyList<int> unitIds)
        {
            var members = MembersOf(squadId);
            if (unitIds == null)
            {
                throw new ArgumentNullException(nameof(unitIds));
            }

            foreach (var id in members)
            {
                _squadOf.Remove(id);
            }

            members.Clear();
            Add(squadId, unitIds);
        }

        // 今の班にユニットを足す。Shift+Ctrl+数字と同じ。
        public void Add(string squadId, IReadOnlyList<int> unitIds)
        {
            var members = MembersOf(squadId);
            if (unitIds == null)
            {
                throw new ArgumentNullException(nameof(unitIds));
            }

            foreach (var id in unitIds)
            {
                if (_squadOf.TryGetValue(id, out var previous))
                {
                    if (previous == squadId)
                    {
                        continue;
                    }

                    _members[previous].Remove(id);
                }

                _squadOf[id] = squadId;
                members.Add(id);
            }
        }

        public void Remove(int unitId)
        {
            if (_squadOf.TryGetValue(unitId, out var squadId))
            {
                _squadOf.Remove(unitId);
                _members[squadId].Remove(unitId);
            }
        }

        // ユニットの入っている班の Id。どの班にも入っていなければ null。
        public string SquadOf(int unitId)
        {
            return _squadOf.TryGetValue(unitId, out var squadId) ? squadId : null;
        }

        // 班に入れた順の Id。消えたユニットも、Prune で外すまで残る。
        public IReadOnlyList<int> IdsOf(string squadId)
        {
            return MembersOf(squadId);
        }

        // 班の、生きていてこの陣営のユニット。組んだ順に並べる。
        public IReadOnlyList<Unit> UnitsOf(Game game, string squadId)
        {
            if (game == null)
            {
                throw new ArgumentNullException(nameof(game));
            }

            var units = new List<Unit>();
            foreach (var id in MembersOf(squadId))
            {
                if (game.TryFindUnit(id, out var unit) && unit.Alive && unit.FactionId == FactionId)
                {
                    units.Add(unit);
                }
            }

            return units;
        }

        // 試合から消えたユニットを班から外す。
        public void Prune(Game game)
        {
            if (game == null)
            {
                throw new ArgumentNullException(nameof(game));
            }

            var gone = new List<int>();
            foreach (var entry in _squadOf)
            {
                if (!game.TryFindUnit(entry.Key, out var unit) || !unit.Alive)
                {
                    gone.Add(entry.Key);
                }
            }

            foreach (var id in gone)
            {
                Remove(id);
            }
        }

        private List<int> MembersOf(string squadId)
        {
            if (squadId == null)
            {
                throw new ArgumentNullException(nameof(squadId));
            }

            if (!_members.TryGetValue(squadId, out var members))
            {
                throw new ArgumentOutOfRangeException(nameof(squadId), squadId, "no squad with this id");
            }

            return members;
        }
    }
}
