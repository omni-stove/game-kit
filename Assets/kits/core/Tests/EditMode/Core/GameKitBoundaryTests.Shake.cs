using NUnit.Framework;

namespace GameKit.Core.Tests
{
    public sealed partial class GameKitBoundaryTests
    {
        internal static readonly KitArea ShakeArea = new KitArea(
            "GameKit.Core",
            new[]
            {
                typeof(CameraShakeModel),
                typeof(CameraShakeSample),
                typeof(CameraShakeTrauma),
            },
            new[]
            {
                typeof(CameraShakeModel),
                typeof(CameraShakeSample),
                typeof(CameraShakeTrauma),
            });

        [Test]
        public void CameraShakeModelKeepsTheShooterKitDefaults()
        {
            Assert.That(CameraShakeModel.DefaultDecayPerSecond, Is.EqualTo(1.25f));
            Assert.That(CameraShakeModel.DefaultFrequency, Is.EqualTo(15f));
            Assert.That(CameraShakeModel.NoisePeriod, Is.EqualTo(4096));
        }
    }
}
