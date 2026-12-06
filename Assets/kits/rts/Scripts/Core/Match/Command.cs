using System;
using System.Collections.Generic;
using GameKit.Core;

namespace Rts.Core
{
    // 陣営がユニットの組に出す 1 つの命令。queued なら今の列の後ろに足し (shift を押しながらの指示)、そうでなければ列を入れ替える。
    public sealed class Command
    {
        public Command(string factionId, IReadOnlyList<int> unitIds, Order order, bool queued = false)
        {
            FactionId = SpecLists.Id(factionId, nameof(factionId));
            if (unitIds == null)
            {
                throw new ArgumentNullException(nameof(unitIds));
            }

            if (unitIds.Count == 0)
            {
                throw new ArgumentException(nameof(unitIds) + " must name at least one unit", nameof(unitIds));
            }

            var ids = new int[unitIds.Count];
            for (var i = 0; i < ids.Length; i++)
            {
                ids[i] = unitIds[i];
            }

            UnitIds = Array.AsReadOnly(ids);
            Order = order ?? throw new ArgumentNullException(nameof(order));
            Queued = queued;
        }

        public string FactionId { get; }

        public IReadOnlyList<int> UnitIds { get; }

        public Order Order { get; }

        public bool Queued { get; }
    }
}
