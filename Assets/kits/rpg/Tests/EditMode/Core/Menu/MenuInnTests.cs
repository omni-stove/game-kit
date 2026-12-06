using GameKit.Core;
using NUnit.Framework;

namespace Rpg.Core.Tests
{
    public sealed class MenuInnTests
    {
        private static readonly StatusEffectSpec _poison = new StatusEffectSpec(TestMenu.Poison, 10f, 1f, 1);

        [Test]
        public void StayingAtTheInnFullyRestoresTheParty()
        {
            var menu = TestMenu.Start();
            menu.Game.Party.TryAdd("mage");
            var hero = menu.Game.Party.Find("hero");
            var mage = menu.Game.Party.Find("mage");
            hero.SetHp(3);
            hero.SetMp(1);
            mage.SetHp(0);
            menu.Ailments.Of("hero").Afflict(_poison, null, null);
            menu.OpenInn("village-inn");

            var result = menu.Stay();

            Assert.That(result, Is.EqualTo(InnResult.Done));
            Assert.That(menu.Game.Money, Is.EqualTo(20));
            Assert.That(hero.Hp, Is.EqualTo(20));
            Assert.That(hero.Mp, Is.EqualTo(6));
            Assert.That(mage.Hp, Is.EqualTo(17));
            Assert.That(mage.Mp, Is.EqualTo(10));
            Assert.That(menu.Ailments.HasAny("hero"), Is.False);
        }

        [Test]
        public void TheInnTurnsAwayAPartyThatCannotPay()
        {
            var menu = TestMenu.Start();
            var hero = menu.Game.Party.Find("hero");
            menu.Game.TrySpendMoney(40);
            hero.SetHp(3);
            menu.OpenInn("village-inn");

            Assert.That(menu.Stay(), Is.EqualTo(InnResult.NotEnoughMoney));
            Assert.That(menu.Game.Money, Is.EqualTo(10));
            Assert.That(hero.Hp, Is.EqualTo(3));
        }

        [Test]
        public void StayingNeedsAnOpenInn()
        {
            var menu = TestMenu.StartOpen();

            Assert.That(menu.Stay(), Is.EqualTo(InnResult.NotOpen));
            Assert.That(menu.Game.Money, Is.EqualTo(50));
        }
    }
}
