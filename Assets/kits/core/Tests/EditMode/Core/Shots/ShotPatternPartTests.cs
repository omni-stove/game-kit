using System;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    public sealed class ShotPatternPartTests
    {
        private const string _gunId = "5e6f7a8b-9c0d-4e1f-8a2b-3c4d5e6f7a8b";
        private const string _armorId = "6f7a8b9c-0d1e-4f2a-9b3c-4d5e6f7a8b9c";
        private static readonly string[] _shotOnly = { "shot" };

        [Test]
        public void AWeaponItemCarriesItsShotInItsParts()
        {
            var shot = new ShotPatternSpec(ShotKind.Homing, turnRate: float.PositiveInfinity);
            var gun = new ItemSpec(_gunId, parts: new IItemPart[] { new ShotPatternPart(shot) });

            Assert.That(gun.PartOf<ShotPatternPart>().Shot, Is.SameAs(shot));
            Assert.That(ShotPatternPart.ShotOf(gun), Is.SameAs(shot));
        }

        [Test]
        public void AnItemWithoutTheShotPartHasNoShot()
        {
            var armor = new ItemSpec(_armorId);

            Assert.That(armor.PartOf<ShotPatternPart>(), Is.Null);
            Assert.That(ShotPatternPart.ShotOf(armor), Is.Null);
        }

        [Test]
        public void AnItemReadsItsShotFromJson()
        {
            var source = ServerDataJson.SourceOf("gun.json", "weapon JSON");
            var node = ServerDataJson.ParseDocument("{ \"shot\": { \"kind\": \"straight\", \"count\": 2, \"spread\": 10 } }", source, "weapon JSON");
            var fields = new ServerDataJson.Fields(source, "weapon JSON", node, string.Empty, _shotOnly);

            var gun = new ItemSpec(_gunId, parts: new IItemPart[] { ShotPatternJson.ReadPart(fields, "shot") });

            Assert.That(ShotPatternPart.ShotOf(gun).Count, Is.EqualTo(2));
            Assert.That(ShotPatternPart.ShotOf(gun).Spread, Is.EqualTo(10f));
        }

        [Test]
        public void AnItemHoldsOnlyOneShot()
        {
            var parts = new IItemPart[]
            {
                new ShotPatternPart(new ShotPatternSpec(ShotKind.Straight)),
                new ShotPatternPart(new ShotPatternSpec(ShotKind.Placed)),
            };

            Assert.Throws<ArgumentException>(() => new ItemSpec(_gunId, parts: parts));
        }

        [Test]
        public void BadArgumentsAreRefused()
        {
            var part = new ShotPatternPart(new ShotPatternSpec(ShotKind.Straight));

            Assert.Throws<ArgumentNullException>(() => new ShotPatternPart(null));
            Assert.Throws<ArgumentNullException>(() => ShotPatternPart.ShotOf(null));
            Assert.Throws<ArgumentNullException>(() => part.Check(null));
        }
    }
}
