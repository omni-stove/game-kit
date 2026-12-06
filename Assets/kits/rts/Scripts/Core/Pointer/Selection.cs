using System;
using System.Collections.Generic;

namespace Rts.Core
{
    // 選んでいるユニットか建物 1 つと、数字の組。ユニットと建物を一緒に選ばせないのは、右クリックの意味 (動かすか集合地点か) を 1 つに決めるため。
    // 組は Id で持ち、呼び出すときに倒れたユニットを外す。
    public sealed class Selection
    {
        private readonly List<int> _units = new List<int>();
        private readonly Dictionary<int, List<int>> _groups = new Dictionary<int, List<int>>();

        public event Action Changed;

        // 選んだ順。
        public IReadOnlyList<int> Units => _units;

        // 選んだ建物。選んでいなければ 0。
        public int BuildingId { get; private set; }

        public bool IsEmpty => _units.Count == 0 && BuildingId == 0;

        public bool Contains(int unitId)
        {
            return _units.Contains(unitId);
        }

        public void Clear()
        {
            if (IsEmpty)
            {
                return;
            }

            _units.Clear();
            BuildingId = 0;
            Changed?.Invoke();
        }

        // additive なら今の選択に足し、そうでなければ入れ替える。
        public void SelectUnits(IEnumerable<int> unitIds, bool additive)
        {
            _ = unitIds ?? throw new ArgumentNullException(nameof(unitIds));
            if (!additive)
            {
                _units.Clear();
            }

            BuildingId = 0;
            foreach (var id in unitIds)
            {
                if (id != 0 && !_units.Contains(id))
                {
                    _units.Add(id);
                }
            }

            Changed?.Invoke();
        }

        // 選んでいれば外し、選んでいなければ足す (shift を押しながらのクリック)。
        public void ToggleUnit(int unitId)
        {
            if (unitId == 0)
            {
                throw new ArgumentOutOfRangeException(nameof(unitId), unitId, "unitId must name a unit");
            }

            BuildingId = 0;
            if (!_units.Remove(unitId))
            {
                _units.Add(unitId);
            }

            Changed?.Invoke();
        }

        public void SelectBuilding(int buildingId)
        {
            if (buildingId == 0)
            {
                throw new ArgumentOutOfRangeException(nameof(buildingId), buildingId, "buildingId must name a building");
            }

            _units.Clear();
            BuildingId = buildingId;
            Changed?.Invoke();
        }

        // 倒れた物を選択から外す。外したら true。
        public bool Prune(Game game)
        {
            _ = game ?? throw new ArgumentNullException(nameof(game));
            var removed = _units.RemoveAll(id => !IsAliveUnit(game, id)) > 0;
            if (BuildingId != 0 && !(game.TryFindBuilding(BuildingId, out var building) && building.Alive))
            {
                BuildingId = 0;
                removed = true;
            }

            if (removed)
            {
                Changed?.Invoke();
            }

            return removed;
        }

        // 今選んでいるユニットを組 group に覚える。ユニットを選んでいなければ組を空にする。
        public void Assign(int group)
        {
            _groups[group] = new List<int>(_units);
        }

        public IReadOnlyList<int> GroupOf(int group)
        {
            return _groups.TryGetValue(group, out var ids) ? ids.AsReadOnly() : (IReadOnlyList<int>)Array.Empty<int>();
        }

        // 組を選ぶ。倒れたユニットは組から外し、生きているユニットが残っていなければ選択を変えずに false を返す。
        public bool Recall(int group, Game game, bool additive)
        {
            _ = game ?? throw new ArgumentNullException(nameof(game));
            if (!_groups.TryGetValue(group, out var ids))
            {
                return false;
            }

            ids.RemoveAll(id => !IsAliveUnit(game, id));
            if (ids.Count == 0)
            {
                return false;
            }

            SelectUnits(ids, additive);
            return true;
        }

        private static bool IsAliveUnit(Game game, int id)
        {
            return game.TryFindUnit(id, out var unit) && unit.Alive;
        }
    }
}
