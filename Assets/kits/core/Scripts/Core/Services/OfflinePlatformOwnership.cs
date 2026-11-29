using System;

namespace GameKit.Core
{
    // プラットフォームの無いビルドで、所有権を調整値の JSON の一覧で答える。
    public sealed class OfflinePlatformOwnership : IPlatformOwnership
    {
        public OfflinePlatformOwnership(PlatformOwnershipSpec spec = null)
        {
            Spec = spec ?? PlatformOwnershipSpec.Default;
        }

        public PlatformOwnershipSpec Spec { get; }

        public void Check(string productId, Action<bool, string> done)
        {
            if (done == null)
            {
                throw new ArgumentNullException(nameof(done));
            }

            var id = SpecLists.Id(productId, nameof(productId));
            done(Spec.Owns(id), null);
        }
    }
}
