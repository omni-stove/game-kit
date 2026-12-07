using GameKit.Core;
using GameKit.Runtime;
using NUnit.Framework;
using Shooter.Runtime;

namespace Shooter.Tests.EditMode
{
    // core の入力・動く床の部品の既定の値が、shooter のプレイヤーとキー設定にそのまま合うことを見る。
    public sealed class ShooterCorePartsTests
    {
        [Test]
        public void TheCallZoneDefaultsCoverTheShooterPlayer()
        {
            Assert.That(PlatformCallZone.DefaultPlayerTag, Is.EqualTo(GameBootstrap.PlayerTag));
            Assert.That(PlatformCallZone.DefaultSize.y, Is.GreaterThanOrEqualTo(GameBootstrap.DefaultPlayerHeight));
        }

        [Test]
        public void ThePayloadCartRidesLikeTheCorePlatform()
        {
            Assert.That(typeof(IRideablePlatform).IsAssignableFrom(typeof(PayloadCart)), Is.True);
            Assert.That(typeof(IRideablePlatform).IsAssignableFrom(typeof(MovingPlatform)), Is.True);
        }

        [TestCase(InputDeviceKind.KeyboardMouse)]
        [TestCase(InputDeviceKind.Gamepad)]
        [TestCase(InputDeviceKind.Touch)]
        public void TheKeySettingsUseTheControlSchemesOfTheKeyLabels(InputDeviceKind device)
        {
            Assert.That(PlayerBindings.GroupOf(device), Is.EqualTo(InputKeyLabels.GroupOf(device)));
        }
    }
}
