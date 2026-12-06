using GameKit.Runtime;
using NUnit.Framework;
using Shooter.Runtime;

namespace Shooter.Tests.EditMode
{
    public sealed class CoreStoresTests
    {
        [TestCase("Shooter.Runtime.ReplayLibrary")]
        [TestCase("Shooter.Runtime.IReplayLibrary")]
        [TestCase("Shooter.Runtime.BlockListStore")]
        [TestCase("Shooter.Runtime.BlockListLog")]
        [TestCase("Shooter.Runtime.StashStore")]
        [TestCase("Shooter.Runtime.PlayerNameStore")]
        [TestCase("Shooter.Runtime.PlayerNameLog")]
        [TestCase("Shooter.Runtime.GameSignal`1")]
        public void TheShooterKitUsesTheCoreTypeInsteadOfItsOwn(string shooterTypeName)
        {
            Assert.That(typeof(GameSignals).Assembly.GetType(shooterTypeName), Is.Null);
        }

        [Test]
        public void TheReplaySignalCarriesTheCoreLibrary()
        {
            Assert.That(GameSignals.Replays, Is.InstanceOf<GameSignal<IReplayLibrary>>());
        }
    }
}
