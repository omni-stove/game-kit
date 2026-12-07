using System;
using GameKit.Core;
using NUnit.Framework;

namespace Arena.Core.Tests
{
    public sealed class PartsJsonTests
    {
        private const string _source = "parts.json";

        private const string _gun =
            "{ \"slot\": \"gun\", \"id\": \"gun.a\", \"nameKey\": \"key.gun.a\", \"visualId\": \"look.gun.a\", \"shot\": { \"kind\": \"homing\", \"count\": 2, "
            + "\"spread\": 15, \"speed\": 25, \"turnRate\": 120, \"gravity\": 1, \"delay\": 0.2, \"lifetime\": 2.5, \"damage\": 18, \"downPower\": 12, \"cooldown\": 0.6, "
            + "\"radius\": 0.35, \"burstRadius\": 3 } }";

        [Test]
        public void EveryItemOfAPartIsRead()
        {
            var catalog = PartsJson.Parse("{ \"parts\": [ " + _gun + " ] }", _source);

            var part = catalog.Find("gun.a");
            Assert.That(part.Slot, Is.EqualTo(PartSlot.Gun));
            Assert.That(part.NameKey, Is.EqualTo("key.gun.a"));
            Assert.That(part.VisualId, Is.EqualTo("look.gun.a"));
            Assert.That(part.Modifiers, Is.SameAs(StatModifiers.None));
            Assert.That(part.Shot.Kind, Is.EqualTo(ShotKind.Homing));
            Assert.That(part.Shot.Count, Is.EqualTo(2));
            Assert.That(part.Shot.Spread, Is.EqualTo(15f));
            Assert.That(part.Shot.Speed, Is.EqualTo(25f));
            Assert.That(part.Shot.TurnRate, Is.EqualTo(120f));
            Assert.That(part.Shot.Gravity, Is.EqualTo(1f));
            Assert.That(part.Shot.Delay, Is.EqualTo(0.2f));
            Assert.That(part.Shot.Lifetime, Is.EqualTo(2.5f));
            Assert.That(part.Shot.Damage, Is.EqualTo(18));
            Assert.That(part.Shot.DownPower, Is.EqualTo(12f));
            Assert.That(part.Shot.Cooldown, Is.EqualTo(0.6f));
            Assert.That(part.Shot.Radius, Is.EqualTo(0.35f));
            Assert.That(part.Shot.BurstRadius, Is.EqualTo(3f));
        }

        [Test]
        public void FrameAndLegsModifiersAreRead()
        {
            var catalog = PartsJson.Parse(
                "{ \"parts\": [ "
                + "{ \"slot\": \"frame\", \"id\": \"frame.a\", \"modifiers\": { \"maxHealth\": -50, \"weight\": 0.5, \"downResistance\": 0.25 } }, "
                + "{ \"slot\": \"legs\", \"id\": \"legs.a\", \"modifiers\": { \"walkSpeed\": 1.5, \"jumpCount\": 1, \"jumpPower\": -1, "
                + "\"airDashSpeed\": 3, \"airDashCount\": 2, \"landingLagSeconds\": 0.05 } } ] }",
                _source);

            var frame = catalog.Find("frame.a");
            Assert.That(frame.Slot, Is.EqualTo(PartSlot.Frame));
            Assert.That(frame.Shot, Is.Null);
            Assert.That(frame.Modifiers.MaxHealth, Is.EqualTo(-50));
            Assert.That(frame.Modifiers.Weight, Is.EqualTo(0.5f));
            Assert.That(frame.Modifiers.DownResistance, Is.EqualTo(0.25f));

            var legs = catalog.Find("legs.a");
            Assert.That(legs.Slot, Is.EqualTo(PartSlot.Legs));
            Assert.That(legs.Modifiers.WalkSpeed, Is.EqualTo(1.5f));
            Assert.That(legs.Modifiers.JumpCount, Is.EqualTo(1));
            Assert.That(legs.Modifiers.JumpPower, Is.EqualTo(-1f));
            Assert.That(legs.Modifiers.AirDashSpeed, Is.EqualTo(3f));
            Assert.That(legs.Modifiers.AirDashCount, Is.EqualTo(2));
            Assert.That(legs.Modifiers.LandingLagSeconds, Is.EqualTo(0.05f));
            Assert.That(legs.Modifiers.MaxHealth, Is.Zero);
        }

        [Test]
        public void ShotItemsLeftOutKeepTheirDefaults()
        {
            var catalog = PartsJson.Parse("{ \"parts\": [ { \"slot\": \"pod\", \"id\": \"pod.a\", \"shot\": { \"kind\": \"placed\" } } ] }", _source);

            var shot = catalog.Find("pod.a").Shot;
            Assert.That(shot.Kind, Is.EqualTo(ShotKind.Placed));
            Assert.That(shot.Count, Is.EqualTo(ShotPatternSpec.DefaultCount));
            Assert.That(shot.Spread, Is.EqualTo(ShotPatternSpec.DefaultSpread));
            Assert.That(shot.Speed, Is.EqualTo(ShotPatternSpec.DefaultSpeed));
            Assert.That(shot.Lifetime, Is.EqualTo(ShotPatternSpec.DefaultLifetime));
            Assert.That(shot.Damage, Is.EqualTo(ShotPatternSpec.DefaultDamage));
            Assert.That(shot.DownPower, Is.EqualTo(ShotPatternSpec.DefaultDownPower));
            Assert.That(shot.Cooldown, Is.EqualTo(ShotPatternSpec.DefaultCooldown));
            Assert.That(shot.Radius, Is.EqualTo(ShotPatternSpec.DefaultRadius));
            Assert.That(shot.BurstRadius, Is.EqualTo(ShotPatternSpec.DefaultBurstRadius));
        }

        [Test]
        public void PartsLeftOutAreTheDefaultsAndAnEmptyListIsNoParts()
        {
            Assert.That(PartsJson.Parse("{}", _source), Is.SameAs(PartCatalog.Default));
            Assert.That(PartsJson.Parse("{ \"parts\": [] }", _source).Parts, Is.Empty);
        }

        [Test]
        public void PartsAreFoundByIdAndBySlot()
        {
            var catalog = PartCatalog.Default;

            Assert.That(catalog.Contains(PartCatalog.GlideLegsId), Is.True);
            Assert.That(catalog.Contains("legs.none"), Is.False);
            Assert.That(catalog.Contains(null), Is.False);
            Assert.That(catalog.Find(PartCatalog.GlideLegsId).Slot, Is.EqualTo(PartSlot.Legs));
            Assert.That(catalog.InSlot(PartSlot.Frame), Has.Count.EqualTo(2));
            Assert.That(catalog.InSlot(PartSlot.Legs), Has.Count.EqualTo(2));
            Assert.That(catalog.InSlot(PartSlot.Gun), Has.Count.EqualTo(1));
            Assert.That(catalog.InSlot(PartSlot.Bomb), Has.Count.EqualTo(1));
            Assert.That(catalog.InSlot(PartSlot.Pod), Has.Count.EqualTo(1));
            Assert.Throws<ArgumentOutOfRangeException>(() => catalog.Find("legs.none"));
            Assert.Throws<ArgumentNullException>(() => catalog.Find(null));
        }

        [TestCase("{ \"parts\": [ { \"slot\": \"frame\", \"id\": \"a\" }, { \"slot\": \"legs\", \"id\": \"a\" } ] }", "parts[1].id")]
        [TestCase("{ \"parts\": [ { \"slot\": \"arm\", \"id\": \"a\" } ] }", "parts[0].slot")]
        [TestCase("{ \"parts\": [ { \"slot\": \"Frame\", \"id\": \"a\" } ] }", "parts[0].slot")]
        [TestCase("{ \"parts\": [ { \"id\": \"a\" } ] }", "parts[0].slot")]
        [TestCase("{ \"parts\": [ { \"slot\": \"frame\" } ] }", "parts[0].id")]
        [TestCase("{ \"parts\": [ { \"slot\": \"frame\", \"id\": \" \" } ] }", "parts[0].id")]
        [TestCase("{ \"parts\": [ { \"slot\": \"frame\", \"id\": \"a\", \"modifiers\": { \"walkSpeed\": 1 } } ] }", "parts[0].modifiers.walkSpeed")]
        [TestCase("{ \"parts\": [ { \"slot\": \"legs\", \"id\": \"a\", \"modifiers\": { \"maxHealth\": 1 } } ] }", "parts[0].modifiers.maxHealth")]
        [TestCase("{ \"parts\": [ { \"slot\": \"legs\", \"id\": \"a\", \"modifiers\": { \"jumpCount\": 0.5 } } ] }", "parts[0].modifiers.jumpCount")]
        [TestCase("{ \"parts\": [ { \"slot\": \"gun\", \"id\": \"a\", \"modifiers\": { \"maxHealth\": 1 }, \"shot\": { \"kind\": \"straight\" } } ] }", "parts[0].modifiers")]
        [TestCase("{ \"parts\": [ { \"slot\": \"frame\", \"id\": \"a\", \"shot\": { \"kind\": \"straight\" } } ] }", "parts[0].shot")]
        [TestCase("{ \"parts\": [ { \"slot\": \"gun\", \"id\": \"a\" } ] }", "parts[0].shot")]
        [TestCase("{ \"parts\": [ { \"slot\": \"gun\", \"id\": \"a\", \"shot\": {} } ] }", "parts[0].shot.kind")]
        [TestCase("{ \"parts\": [ { \"slot\": \"gun\", \"id\": \"a\", \"shot\": { \"kind\": \"laser\" } } ] }", "parts[0].shot.kind")]
        [TestCase("{ \"parts\": [ { \"slot\": \"gun\", \"id\": \"a\", \"shot\": { \"kind\": \"straight\", \"count\": 0 } } ] }", "parts[0].shot.count")]
        [TestCase("{ \"parts\": [ { \"slot\": \"gun\", \"id\": \"a\", \"shot\": { \"kind\": \"straight\", \"spread\": 360.5 } } ] }", "parts[0].shot.spread")]
        [TestCase("{ \"parts\": [ { \"slot\": \"gun\", \"id\": \"a\", \"shot\": { \"kind\": \"straight\", \"speed\": 0 } } ] }", "parts[0].shot.speed")]
        [TestCase("{ \"parts\": [ { \"slot\": \"gun\", \"id\": \"a\", \"shot\": { \"kind\": \"homing\" } } ] }", "parts[0].shot.turnRate")]
        [TestCase("{ \"parts\": [ { \"slot\": \"bomb\", \"id\": \"a\", \"shot\": { \"kind\": \"arc\" } } ] }", "parts[0].shot.gravity")]
        [TestCase("{ \"parts\": [ { \"slot\": \"bomb\", \"id\": \"a\", \"shot\": { \"kind\": \"placed\", \"lifetime\": 0 } } ] }", "parts[0].shot.lifetime")]
        [TestCase("{ \"parts\": [ { \"slot\": \"bomb\", \"id\": \"a\", \"shot\": { \"kind\": \"placed\", \"damage\": -1 } } ] }", "parts[0].shot.damage")]
        [TestCase("{ \"parts\": [ { \"slot\": \"bomb\", \"id\": \"a\", \"shot\": { \"kind\": \"placed\", \"delay\": -0.1 } } ] }", "parts[0].shot.delay")]
        [TestCase("{ \"parts\": [ { \"slot\": \"pod\", \"id\": \"a\", \"shot\": { \"kind\": \"pod\", \"downPower\": -1 } } ] }", "parts[0].shot.downPower")]
        [TestCase("{ \"parts\": [ { \"slot\": \"pod\", \"id\": \"a\", \"shot\": { \"kind\": \"pod\", \"cooldown\": -1 } } ] }", "parts[0].shot.cooldown")]
        [TestCase("{ \"parts\": [ { \"slot\": \"gun\", \"id\": \"a\", \"shot\": { \"kind\": \"straight\", \"radius\": 0 } } ] }", "parts[0].shot.radius")]
        [TestCase("{ \"parts\": [ { \"slot\": \"pod\", \"id\": \"a\", \"shot\": { \"kind\": \"pod\", \"burstRadius\": -1 } } ] }", "parts[0].shot.burstRadius")]
        [TestCase("{ \"parts\": [ { \"slot\": \"pod\", \"id\": \"a\", \"shot\": { \"kind\": \"pod\", \"range\": 1 } } ] }", "parts[0].shot.range")]
        [TestCase("{ \"parts\": [ { \"slot\": \"pod\", \"id\": \"a\", \"name\": \"Pod\" } ] }", "parts[0].name")]
        [TestCase("{ \"parts\": {} }", "parts")]
        [TestCase("{ \"robots\": [] }", "robots")]
        public void PartsThatDoNotFitNameTheItem(string json, string item)
        {
            var e = Assert.Throws<TuningJsonException>(() => PartsJson.Parse(json, _source));

            Assert.That(e.Item, Is.EqualTo(item));
            Assert.That(e.SourceName, Is.EqualTo(_source));
        }

        [Test]
        public void APartIdUsedTwiceIsNamedAsAPart()
        {
            var e = Assert.Throws<TuningJsonException>(
                () => PartsJson.Parse("{ \"parts\": [ { \"slot\": \"frame\", \"id\": \"a\" }, { \"slot\": \"legs\", \"id\": \"a\" } ] }", _source));

            Assert.That(e.Message, Does.Contain("id 'a' is used by more than one part"));
        }

        [Test]
        public void TheCatalogKeepsTheOrderAndRefusesNullsAndRepeatedIds()
        {
            var frame = new PartSpec(PartSlot.Frame, "frame.a");
            var legs = new PartSpec(PartSlot.Legs, "legs.a");

            Assert.That(new PartCatalog(new[] { legs, frame }).Parts, Is.EqualTo(new[] { legs, frame }));
            Assert.That(new PartCatalog(Array.Empty<PartSpec>()).Parts, Is.Empty);
            Assert.That(new PartCatalog(new[] { frame }).TryFind(null, out var none), Is.False);
            Assert.That(none, Is.Null);
            Assert.Throws<ArgumentNullException>(() => new PartCatalog(null));
            Assert.Throws<ArgumentException>(() => new PartCatalog(new[] { frame, null }));
            Assert.Throws<ArgumentException>(() => new PartCatalog(new[] { frame, new PartSpec(PartSlot.Legs, "frame.a") }));
        }

        [TestCase("{ \"parts\": [ { \"slot\": \"gun\", \"id\": \"a\", \"shot\": { \"kind\": \"placed\", \"speed\": 0, \"damage\": 0, \"spread\": 360 } } ] }")]
        [TestCase("{ \"parts\": [ { \"slot\": \"pod\", \"id\": \"a\", \"shot\": { \"kind\": \"pod\", \"speed\": 0 } } ] }")]
        [TestCase("{ \"parts\": [ { \"slot\": \"frame\", \"id\": \"a\", \"modifiers\": {} } ] }")]
        [TestCase("{ \"parts\": [ { \"slot\": \"gun\", \"id\": \"a\", \"modifiers\": {}, \"shot\": { \"kind\": \"straight\" } } ] }")]
        public void TheEdgesAreAccepted(string json)
        {
            Assert.DoesNotThrow(() => PartsJson.Parse(json, _source));
        }
    }
}
