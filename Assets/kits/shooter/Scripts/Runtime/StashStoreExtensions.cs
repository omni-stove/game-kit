using System;
using GameKit.Core;
using GameKit.Runtime;

namespace Shooter.Runtime
{
    // core の StashStore は山の並びだけを読み書きし、保存が無いときの最初の持ち物 (StashSpec) をどう入れるかを持たないので、Stash の組み立てはここで行う。
    public static class StashStoreExtensions
    {
        public static Stash Load(this StashStore store, StashSpec spec, ItemCatalog catalog)
        {
            if (store == null)
            {
                throw new ArgumentNullException(nameof(store));
            }

            if (spec == null)
            {
                throw new ArgumentNullException(nameof(spec));
            }

            if (catalog == null)
            {
                throw new ArgumentNullException(nameof(catalog));
            }

            return store.TryLoad(spec.Capacity, out var stacks)
                ? Stash.Restore(spec.Capacity, catalog, stacks)
                : Stash.Fresh(spec, catalog);
        }

        public static void Save(this StashStore store, Stash stash)
        {
            if (store == null)
            {
                throw new ArgumentNullException(nameof(store));
            }

            if (stash == null)
            {
                throw new ArgumentNullException(nameof(stash));
            }

            store.Save(stash.Stacks);
        }
    }
}
