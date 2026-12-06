using System;
using System.Collections.Generic;

namespace Rts.Core
{
    // 試合に出ている陣営の 1 つと、その手持ちの資源。
    public sealed class FactionState
    {
        private readonly Dictionary<string, int> _stock = new Dictionary<string, int>(StringComparer.Ordinal);

        internal FactionState(FactionSpec spec, IReadOnlyDictionary<string, int> startingStock)
        {
            Spec = spec;
            foreach (var entry in startingStock)
            {
                _stock[entry.Key] = entry.Value;
            }
        }

        public FactionSpec Spec { get; }

        public string Id => Spec.Id;

        public bool Defeated => DefeatedTick != null;

        public int? DefeatedTick { get; internal set; }

        public int StockOf(string resourceId)
        {
            return resourceId != null && _stock.TryGetValue(resourceId, out var amount) ? amount : 0;
        }

        internal void SetStock(string resourceId, int amount)
        {
            _stock[resourceId] = amount;
        }
    }
}
