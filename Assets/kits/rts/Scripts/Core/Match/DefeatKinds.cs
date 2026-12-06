using System;
using System.Collections.Generic;

namespace Rts.Core
{
    // rules の defeat に書ける負けの条件の種類を Id で引く登録簿。ゲームは Register で種類を足し、rules に書いて使う。
    public sealed class DefeatKinds
    {
        public const string BasesLostId = "basesLost";
        public const string EverythingLostId = "everythingLost";
        public const string TypesLostId = "typesLost";

        private readonly Dictionary<string, Func<DefeatSpec, IDefeatCondition>> _kinds =
            new Dictionary<string, Func<DefeatSpec, IDefeatCondition>>(StringComparer.Ordinal);

        private readonly List<string> _ids = new List<string>();

        public IReadOnlyList<string> Ids => _ids;

        // キットが持つ種類を登録した登録簿。呼ぶたびに新しく作るのは、ゲームが足した種類を他のゲームや試合と分け合わないため。
        public static DefeatKinds Standard()
        {
            return new DefeatKinds()
                .Register(BasesLostId, spec => NoIds(spec, new LostAll((game, building) => building.Spec.IsBase, null)))
                .Register(EverythingLostId, spec => NoIds(spec, new LostAll((game, building) => true, (game, unit) => true)))
                .Register(TypesLostId, TypesLost);
        }

        // create は DefeatSpec の ids が種類に合わなければ ArgumentException を投げる。RulesJson はそれを rules の場所を添えて知らせる。
        public DefeatKinds Register(string id, Func<DefeatSpec, IDefeatCondition> create)
        {
            if (string.IsNullOrWhiteSpace(id))
            {
                throw new ArgumentException("the defeat kind id must not be empty", nameof(id));
            }

            if (create == null)
            {
                throw new ArgumentNullException(nameof(create));
            }

            var trimmed = id.Trim();
            if (!_kinds.TryAdd(trimmed, create))
            {
                throw new ArgumentException("the defeat kind '" + trimmed + "' is already registered", nameof(id));
            }

            _ids.Add(trimmed);
            return this;
        }

        public bool Contains(string id)
        {
            return id != null && _kinds.ContainsKey(id);
        }

        public IDefeatCondition Create(DefeatSpec spec)
        {
            if (spec == null)
            {
                throw new ArgumentNullException(nameof(spec));
            }

            if (!_kinds.TryGetValue(spec.Kind, out var create))
            {
                throw new ArgumentException("'" + spec.Kind + "' is not a registered defeat kind (known: " + string.Join(", ", _ids) + ")", nameof(spec));
            }

            return create(spec) ?? throw new InvalidOperationException("the defeat kind '" + spec.Kind + "' created no condition");
        }

        private static IDefeatCondition TypesLost(DefeatSpec spec)
        {
            if (spec.Ids.Count == 0)
            {
                throw new ArgumentException("the defeat kind '" + TypesLostId + "' needs ids naming the unit or building types to keep", nameof(spec));
            }

            var ids = new HashSet<string>(spec.Ids, StringComparer.Ordinal);
            return new LostAll((game, building) => ids.Contains(building.TypeId), (game, unit) => ids.Contains(unit.TypeId));
        }

        private static IDefeatCondition NoIds(DefeatSpec spec, IDefeatCondition condition)
        {
            if (spec.Ids.Count > 0)
            {
                throw new ArgumentException("the defeat kind '" + spec.Kind + "' takes no ids", nameof(spec));
            }

            return condition;
        }

        // 数える建物・ユニットが 1 つも残っていなければ負け。数えないほうは null にする。
        private sealed class LostAll : IDefeatCondition
        {
            private readonly Func<Game, Building, bool> _countsBuilding;
            private readonly Func<Game, Unit, bool> _countsUnit;

            public LostAll(Func<Game, Building, bool> countsBuilding, Func<Game, Unit, bool> countsUnit)
            {
                _countsBuilding = countsBuilding;
                _countsUnit = countsUnit;
            }

            public bool IsDefeated(Game game, string factionId)
            {
                if (_countsBuilding != null)
                {
                    foreach (var building in game.Buildings)
                    {
                        if (building.Alive && building.FactionId == factionId && _countsBuilding(game, building))
                        {
                            return false;
                        }
                    }
                }

                if (_countsUnit != null)
                {
                    foreach (var unit in game.Units)
                    {
                        if (unit.Alive && unit.FactionId == factionId && _countsUnit(game, unit))
                        {
                            return false;
                        }
                    }
                }

                return true;
            }
        }
    }
}
