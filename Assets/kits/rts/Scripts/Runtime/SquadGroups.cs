using System;
using System.Collections.Generic;
using Rts.Core;

namespace Rts.Runtime
{
    // マウスの数字の組 (Selection) と声の班 (Squads) を、同じ数字どうしでそろえる。
    // Selection に知らせの口を足さずに組み直しを見つけるため、前に見た組の中身を覚えて比べる。
    public sealed class SquadGroups
    {
        private readonly Dictionary<int, int[]> _seen = new Dictionary<int, int[]>();
        private readonly List<int> _scratch = new List<int>();

        public SquadGroups(Squads squads, Selection selection)
        {
            Squads = squads ?? throw new ArgumentNullException(nameof(squads));
            Selection = selection ?? throw new ArgumentNullException(nameof(selection));
            foreach (var spec in squads.Specs)
            {
                _seen[spec.Number] = Copy(selection.GroupOf(spec.Number));
            }
        }

        public Squads Squads { get; }

        public Selection Selection { get; }

        // 陣営の生きているユニットを、Id の順に出てきた種類ごとに、班の並びの順で 1 つずつの班に入れ、同じ数字の組にも覚えさせる。
        // 試合の始めから声で動かせるようにするため。班より種類が多ければ、残りの種類はどの班にも入れない。入れた班の数を返す。
        public int FillByType(Game game, string factionId)
        {
            _ = game ?? throw new ArgumentNullException(nameof(game));
            var byType = new List<List<int>>();
            var indexOf = new Dictionary<string, int>(StringComparer.Ordinal);
            var units = new List<Unit>(game.Units);
            units.Sort((a, b) => a.Id.CompareTo(b.Id));
            foreach (var unit in units)
            {
                if (!unit.Alive || unit.FactionId != factionId)
                {
                    continue;
                }

                if (!indexOf.TryGetValue(unit.TypeId, out var index))
                {
                    index = byType.Count;
                    indexOf.Add(unit.TypeId, index);
                    byType.Add(new List<int>());
                }

                byType[index].Add(unit.Id);
            }

            var filled = Math.Min(byType.Count, Squads.Specs.Count);
            var selected = new List<int>(Selection.Units);
            var selectedBuilding = Selection.BuildingId;
            for (var i = 0; i < filled; i++)
            {
                var spec = Squads.Specs[i];
                Squads.Assign(spec.Id, byType[i]);
                Selection.SelectUnits(byType[i], false);
                Selection.Assign(spec.Number);
                _seen[spec.Number] = byType[i].ToArray();
            }

            // 組に覚えさせるために選び直したので、前の選択に戻す。
            if (selectedBuilding != 0)
            {
                Selection.SelectBuilding(selectedBuilding);
            }
            else if (selected.Count > 0)
            {
                Selection.SelectUnits(selected, false);
            }
            else
            {
                Selection.Clear();
            }

            return filled;
        }

        // 作ったユニットを、同じ種類の生きているユニットがいる並びの最初の班に足し、いなければ並びの最初の空の班に入れる。
        // 同じ数字の組にも足す。どの班にも入らない、すでに班にいる、陣営のユニットでなければ null を返す。
        public string Enlist(Game game, int unitId)
        {
            _ = game ?? throw new ArgumentNullException(nameof(game));
            if (!game.TryFindUnit(unitId, out var unit) || !unit.Alive || unit.FactionId != Squads.FactionId || Squads.SquadOf(unitId) != null)
            {
                return null;
            }

            SquadSpec chosen = null;
            SquadSpec empty = null;
            foreach (var spec in Squads.Specs)
            {
                var members = Squads.UnitsOf(game, spec.Id);
                if (members.Count == 0)
                {
                    empty ??= spec;
                    continue;
                }

                foreach (var member in members)
                {
                    if (member.TypeId == unit.TypeId)
                    {
                        chosen = spec;
                        break;
                    }
                }

                if (chosen != null)
                {
                    break;
                }
            }

            chosen ??= empty;
            if (chosen == null)
            {
                return null;
            }

            Squads.Add(chosen.Id, new[] { unitId });

            var group = new List<int>(Selection.GroupOf(chosen.Number));
            if (!group.Contains(unitId))
            {
                group.Add(unitId);
            }

            var selected = new List<int>(Selection.Units);
            var selectedBuilding = Selection.BuildingId;
            Selection.SelectUnits(group, false);
            Selection.Assign(chosen.Number);
            _seen[chosen.Number] = group.ToArray();
            if (selectedBuilding != 0)
            {
                Selection.SelectBuilding(selectedBuilding);
            }
            else if (selected.Count > 0)
            {
                Selection.SelectUnits(selected, false);
            }
            else
            {
                Selection.Clear();
            }

            return chosen.Id;
        }

        // Ctrl+数字で組み直した組を、同じ数字の班に写す。写した班があれば true。
        public bool Sync(Game game)
        {
            _ = game ?? throw new ArgumentNullException(nameof(game));
            var changed = false;
            foreach (var spec in Squads.Specs)
            {
                // Recall も倒れたユニットを組から外して中身を変えるので、生きているユニットだけで比べ、組み直しと見分ける。
                _scratch.Clear();
                foreach (var id in Selection.GroupOf(spec.Number))
                {
                    if (game.TryFindUnit(id, out var unit) && unit.Alive && unit.FactionId == Squads.FactionId)
                    {
                        _scratch.Add(id);
                    }
                }

                // 組の中のユニットが倒れただけで中身が変わった扱いにすると、組み直していないのに別の班へ移したユニットを奪い返してしまう。
                // 前に見た中身からも倒れたユニットを除いて比べる。
                if (_seen.TryGetValue(spec.Number, out var seen))
                {
                    var seenAlive = new List<int>(seen.Length);
                    foreach (var id in seen)
                    {
                        if (game.TryFindUnit(id, out var unit) && unit.Alive && unit.FactionId == Squads.FactionId)
                        {
                            seenAlive.Add(id);
                        }
                    }

                    if (Same(seenAlive.ToArray(), _scratch))
                    {
                        continue;
                    }
                }

                var moved = _scratch.ToArray();
                _seen[spec.Number] = moved;
                Squads.Assign(spec.Id, moved);
                StripFromOthers(spec.Number, moved);
                changed = true;
            }

            return changed;
        }

        // Squads.Assign は他の班からユニットを抜くが、Selection のほかの数字の組には残る。
        // 残すと、その組を前と同じ中身で組み直しても「変わっていない」と見え、班がそろわなくなるので、組からも外してそろえる。
        private void StripFromOthers(int number, int[] moved)
        {
            var selected = new List<int>(Selection.Units);
            var selectedBuilding = Selection.BuildingId;
            foreach (var other in Squads.Specs)
            {
                if (other.Number == number)
                {
                    continue;
                }

                var group = Selection.GroupOf(other.Number);
                var kept = new List<int>(group.Count);
                foreach (var id in group)
                {
                    if (Array.IndexOf(moved, id) < 0)
                    {
                        kept.Add(id);
                    }
                }

                if (kept.Count == group.Count)
                {
                    continue;
                }

                Selection.SelectUnits(kept, false);
                Selection.Assign(other.Number);
                _seen[other.Number] = kept.ToArray();
            }

            if (selectedBuilding != 0)
            {
                Selection.SelectBuilding(selectedBuilding);
            }
            else if (selected.Count > 0)
            {
                Selection.SelectUnits(selected, false);
            }
            else
            {
                Selection.Clear();
            }
        }

        // 選んでいるユニットが、ある班の生きているユニットとちょうど同じなら、その班の Id。
        public string SelectedSquad(Game game)
        {
            _ = game ?? throw new ArgumentNullException(nameof(game));
            if (Selection.BuildingId != 0 || Selection.Units.Count == 0)
            {
                return null;
            }

            foreach (var spec in Squads.Specs)
            {
                var units = Squads.UnitsOf(game, spec.Id);
                if (units.Count != Selection.Units.Count)
                {
                    continue;
                }

                var all = true;
                foreach (var unit in units)
                {
                    all &= Selection.Contains(unit.Id);
                }

                if (all)
                {
                    return spec.Id;
                }
            }

            return null;
        }

        private static int[] Copy(IReadOnlyList<int> ids)
        {
            var copy = new int[ids.Count];
            for (var i = 0; i < copy.Length; i++)
            {
                copy[i] = ids[i];
            }

            return copy;
        }

        private static bool Same(int[] seen, IReadOnlyList<int> group)
        {
            if (seen.Length != group.Count)
            {
                return false;
            }

            for (var i = 0; i < seen.Length; i++)
            {
                if (seen[i] != group[i])
                {
                    return false;
                }
            }

            return true;
        }
    }
}
