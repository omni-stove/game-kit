using System;
using System.Collections.Generic;

namespace GameKit.Core
{
    public sealed class PlatformOwnershipSpec
    {
        // 何を持たせるかはゲームの DLC が決めるので、キットは何も持たない一覧を既定にする。
        public static IReadOnlyList<string> DefaultOwned { get; } = Array.Empty<string>();

        public static PlatformOwnershipSpec Default { get; } = new PlatformOwnershipSpec();

        public PlatformOwnershipSpec(IReadOnlyList<string> owned = null)
        {
            Owned = owned == null ? DefaultOwned : Ids(owned);
        }

        public IReadOnlyList<string> Owned { get; }

        public bool Owns(string productId)
        {
            return SpecLists.FindById(Owned, id => id, productId) != null;
        }

        private static string[] Ids(IReadOnlyList<string> owned)
        {
            var trimmed = new string[owned.Count];
            for (var i = 0; i < trimmed.Length; i++)
            {
                trimmed[i] = SpecLists.Id(owned[i], nameof(owned));
            }

            return SpecLists.UniqueById(trimmed, id => id, nameof(owned));
        }
    }
}
