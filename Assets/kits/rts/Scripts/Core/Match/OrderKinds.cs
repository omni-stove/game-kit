using System;
using System.Collections.Generic;

namespace Rts.Core
{
    // 命令の種類を Id で引く登録簿。試合を始める前に種類を全部登録し、試合の途中では足さない。
    public sealed class OrderKinds
    {
        private readonly Dictionary<string, IOrderKind> _kinds = new Dictionary<string, IOrderKind>(StringComparer.Ordinal);
        private readonly List<string> _ids = new List<string>();

        public IReadOnlyList<string> Ids => _ids;

        public OrderKinds Register(IOrderKind kind)
        {
            if (kind == null)
            {
                throw new ArgumentNullException(nameof(kind));
            }

            if (string.IsNullOrWhiteSpace(kind.Id))
            {
                throw new ArgumentException("the order kind id must not be empty", nameof(kind));
            }

            // 同じ Id を後から上書きさせないのは、どちらの種類が動くかが登録の順で黙って変わるのを避けるため。
            if (!_kinds.TryAdd(kind.Id, kind))
            {
                throw new ArgumentException("the order kind '" + kind.Id + "' is already registered", nameof(kind));
            }

            _ids.Add(kind.Id);
            return this;
        }

        public bool Contains(string id)
        {
            return id != null && _kinds.ContainsKey(id);
        }

        public IOrderKind Find(string id)
        {
            if (id == null)
            {
                throw new ArgumentNullException(nameof(id));
            }

            if (!_kinds.TryGetValue(id, out var kind))
            {
                throw new ArgumentOutOfRangeException(nameof(id), id, "no order kind is registered with this id");
            }

            return kind;
        }
    }
}
