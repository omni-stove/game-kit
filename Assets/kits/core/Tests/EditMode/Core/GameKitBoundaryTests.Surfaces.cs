using GameKit.Core.Surfaces;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    public sealed partial class GameKitBoundaryTests
    {
        // shooter の Shooter.Core に同じ名前の型が残っている間、GameKit.Core と Shooter.Core を両方 using するファイルで名前がぶつからないよう、下の名前空間に置く。
        internal static readonly KitArea SurfacesArea = new KitArea(
            "GameKit.Core.Surfaces",
            new[]
            {
                typeof(SurfaceMaterialId),
                typeof(FootstepCadence),
                typeof(FootstepCadenceSpec),
                typeof(FootstepCadenceJson),
                typeof(FootstepCue),
                typeof(FootstepCueKind),
            },
            new[]
            {
                typeof(SurfaceMaterialId),
                typeof(FootstepCadenceJson),
            });

        [Test]
        public void TheSurfacesKeepTheirShooterKitDefaults()
        {
            Assert.That(SurfaceMaterialId.DefaultId, Is.EqualTo("default"));
            Assert.That(FootstepCadenceSpec.DefaultStillSpeed, Is.EqualTo(0.1f));
            Assert.That(FootstepCadenceSpec.DefaultWalkStride, Is.EqualTo(2.2f));
            Assert.That(FootstepCadenceSpec.DefaultSprintStride, Is.EqualTo(2.6f));
            Assert.That(FootstepCadenceSpec.DefaultCrouchStride, Is.EqualTo(1.5f));
        }
    }
}
