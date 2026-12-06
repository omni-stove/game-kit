using System;
using System.Collections.Generic;
using GameKit.Core;

namespace Adv.Core
{
    public sealed class StageTypeSet
    {
        private readonly Dictionary<string, IStageType> _types;

        public static StageTypeSet Default { get; } = new StageTypeSet(new IStageType[] { new NovelStageType() });

        public StageTypeSet(IReadOnlyList<IStageType> types)
        {
            if (types == null)
            {
                throw new ArgumentNullException(nameof(types));
            }

            _types = new Dictionary<string, IStageType>(StringComparer.Ordinal);
            foreach (var type in types)
            {
                var checkedType = CheckType(type, nameof(types));
                if (_types.ContainsKey(checkedType.Id))
                {
                    throw new ArgumentException("types contains the id '" + checkedType.Id + "' twice", nameof(types));
                }

                _types.Add(checkedType.Id, checkedType);
            }

            Ids = SortedIds(_types.Keys);
        }

        private StageTypeSet(Dictionary<string, IStageType> types)
        {
            _types = types;
            Ids = SortedIds(types.Keys);
        }

        public IReadOnlyList<string> Ids { get; }

        // 同じ Id を渡すと置き換える。既定のノベルの段階の進め方をゲームが変えられるようにするため。
        public StageTypeSet With(IStageType type)
        {
            var checkedType = CheckType(type, nameof(type));
            var types = new Dictionary<string, IStageType>(_types, StringComparer.Ordinal) { [checkedType.Id] = checkedType };
            return new StageTypeSet(types);
        }

        public bool Has(string id)
        {
            return id != null && _types.ContainsKey(id);
        }

        public IStageType Find(string id)
        {
            return id != null && _types.TryGetValue(id, out var type) ? type : null;
        }

        private static IStageType CheckType(IStageType type, string paramName)
        {
            if (type == null)
            {
                throw new ArgumentNullException(paramName);
            }

            SpecLists.Id(type.Id, paramName);
            if (type.ItemNames == null)
            {
                throw new ArgumentException("the stage type '" + type.Id + "' has no item names", paramName);
            }

            foreach (var name in type.ItemNames)
            {
                if (string.Equals(name, ChapterJson.IdItem, StringComparison.Ordinal)
                    || string.Equals(name, ChapterJson.TypeItem, StringComparison.Ordinal))
                {
                    throw new ArgumentException("the stage type '" + type.Id + "' cannot have its own '" + name + "' item", paramName);
                }
            }

            return type;
        }

        private static System.Collections.ObjectModel.ReadOnlyCollection<string> SortedIds(IEnumerable<string> ids)
        {
            var list = new List<string>(ids);
            list.Sort(StringComparer.Ordinal);
            return list.AsReadOnly();
        }
    }
}
