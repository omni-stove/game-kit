using System.Reflection;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    public sealed partial class GameKitBoundaryTests
    {
        internal static readonly KitArea PoolArea = new KitArea(
            "GameKit.Core",
            new[]
            {
                typeof(PresentationPool<>),
            },
            new[]
            {
                typeof(PresentationPool<>),
            });

        [Test]
        public void PresentationPoolKeepsItsLeaseInside()
        {
            var lease = typeof(PresentationPool<>).GetNestedType("Lease", BindingFlags.NonPublic);

            Assert.That(lease, Is.Not.Null);
            Assert.That(lease.IsNestedPrivate, Is.True);
        }
    }
}
