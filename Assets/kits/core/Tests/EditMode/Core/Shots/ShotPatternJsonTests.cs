using System;
using NUnit.Framework;

namespace GameKit.Core.Tests
{
    public sealed class ShotPatternJsonTests
    {
        private const string _source = "shot.json";
        private const string _kind = "weapon JSON";

        private static readonly string[] _expectedItemNames =
        {
            "kind", "count", "spread", "speed", "turnRate", "gravity", "delay", "lifetime", "damage", "downPower", "cooldown", "radius", "burstRadius",
            "verticalTurnRate", "burst", "burstInterval", "yaw", "pitch", "linger", "stun", "knock", "then",
        };

        private static readonly string[] _shotOnly = { "shot" };

        [Test]
        public void ReadsEveryItem()
        {
            var shot = ShotPatternJson.Parse(
                "{ \"kind\": \"pod\", \"count\": 3, \"spread\": 40, \"speed\": 5, \"turnRate\": 120, \"gravity\": 1, \"delay\": 0.2, "
                + "\"lifetime\": 4, \"damage\": 15, \"downPower\": 6, \"cooldown\": 1.5, \"radius\": 0.4, \"burstRadius\": 2.5 }",
                _source);

            Assert.That(shot.Kind, Is.EqualTo(ShotKind.Pod));
            Assert.That(shot.Count, Is.EqualTo(3));
            Assert.That(shot.Spread, Is.EqualTo(40f));
            Assert.That(shot.Speed, Is.EqualTo(5f));
            Assert.That(shot.TurnRate, Is.EqualTo(120f));
            Assert.That(shot.Gravity, Is.EqualTo(1f));
            Assert.That(shot.Delay, Is.EqualTo(0.2f));
            Assert.That(shot.Lifetime, Is.EqualTo(4f));
            Assert.That(shot.Damage, Is.EqualTo(15));
            Assert.That(shot.DownPower, Is.EqualTo(6f));
            Assert.That(shot.Cooldown, Is.EqualTo(1.5f));
            Assert.That(shot.Radius, Is.EqualTo(0.4f));
            Assert.That(shot.BurstRadius, Is.EqualTo(2.5f));
        }

        [Test]
        public void LeftOutItemsUseTheDefaults()
        {
            var shot = ShotPatternJson.Parse("{ \"kind\": \"straight\" }", _source);

            Assert.That(shot.Kind, Is.EqualTo(ShotKind.Straight));
            Assert.That(shot.Count, Is.EqualTo(ShotPatternSpec.DefaultCount));
            Assert.That(shot.Speed, Is.EqualTo(ShotPatternSpec.DefaultSpeed));
            Assert.That(shot.TurnRate, Is.EqualTo(ShotPatternSpec.DefaultTurnRate));
            Assert.That(shot.Lifetime, Is.EqualTo(ShotPatternSpec.DefaultLifetime));
            Assert.That(shot.Damage, Is.EqualTo(ShotPatternSpec.DefaultDamage));
            Assert.That(shot.Cooldown, Is.EqualTo(ShotPatternSpec.DefaultCooldown));
            Assert.That(shot.Radius, Is.EqualTo(ShotPatternSpec.DefaultRadius));
            Assert.That(shot.BurstRadius, Is.EqualTo(ShotPatternSpec.DefaultBurstRadius));
        }

        [Test]
        public void AnInfiniteTurnRateIsWrittenAsInfinite()
        {
            var shot = ShotPatternJson.Parse("{ \"kind\": \"homing\", \"turnRate\": \"infinite\" }", _source);

            Assert.That(ShotPatternJson.InfiniteTurnRate, Is.EqualTo("infinite"));
            Assert.That(shot.TurnsInstantly, Is.True);
            Assert.That(float.IsPositiveInfinity(shot.TurnRate), Is.True);
        }

        [Test]
        public void TheItemNamesAreTheConstructorArguments()
        {
            Assert.That(ShotPatternJson.ItemNames, Is.EqualTo(_expectedItemNames));
        }

        [Test]
        public void ABadValueNamesItsItem()
        {
            Assert.That(Reject("{ }").Item, Is.EqualTo("kind"), "the kind must be written");
            Assert.That(Reject("{ \"kind\": \"laser\" }").Item, Is.EqualTo("kind"));
            Assert.That(Reject("{ \"kind\": \"Straight\" }").Item, Is.EqualTo("kind"));
            Assert.That(Reject("{ \"kind\": \"homing\" }").Item, Is.EqualTo("turnRate"), "a homing shot needs a turn rate");
            Assert.That(Reject("{ \"kind\": \"homing\", \"turnRate\": \"fast\" }").Item, Is.EqualTo("turnRate"));
            Assert.That(Reject("{ \"kind\": \"homing\", \"turnRate\": -5 }").Item, Is.EqualTo("turnRate"));
            Assert.That(Reject("{ \"kind\": \"homing\", \"turnRate\": true }").Item, Is.EqualTo("turnRate"));
            Assert.That(Reject("{ \"kind\": \"homing\", \"turnRate\": 1e39 }").Item, Is.EqualTo("turnRate"), "a number too large for a float is not infinity");
            Assert.That(Reject("{ \"kind\": \"arc\" }").Item, Is.EqualTo("gravity"));
            Assert.That(Reject("{ \"kind\": \"straight\", \"count\": 0 }").Item, Is.EqualTo("count"));
            Assert.That(Reject("{ \"kind\": \"straight\", \"count\": 1.5 }").Item, Is.EqualTo("count"));
            Assert.That(Reject("{ \"kind\": \"straight\", \"spread\": 400 }").Item, Is.EqualTo("spread"));
            Assert.That(Reject("{ \"kind\": \"straight\", \"lifetime\": 0 }").Item, Is.EqualTo("lifetime"));
            Assert.That(Reject("{ \"kind\": \"straight\", \"radius\": null }").Item, Is.EqualTo("radius"));
            Assert.That(Reject("{ \"kind\": \"straight\", \"range\": 10 }").Item, Is.EqualTo("range"));
        }

        [Test]
        public void BrokenJsonIsRefused()
        {
            Assert.Throws<TuningJsonException>(() => ShotPatternJson.Parse("{ \"kind\": ", _source));
            Assert.Throws<TuningJsonException>(() => ShotPatternJson.Parse("[]", _source));
            Assert.Throws<ArgumentNullException>(() => ShotPatternJson.Parse(null, _source));
        }

        [Test]
        public void AShotInsideAnotherDocumentIsReadByItsItemName()
        {
            var fields = Fields("{ \"shot\": { \"kind\": \"homing\", \"turnRate\": \"infinite\", \"damage\": 8 } }");

            var shot = ShotPatternJson.Read(fields, "shot");
            var part = ShotPatternJson.ReadPart(fields, "shot");

            Assert.That(shot.Kind, Is.EqualTo(ShotKind.Homing));
            Assert.That(shot.TurnsInstantly, Is.True);
            Assert.That(shot.Damage, Is.EqualTo(8));
            Assert.That(part.Shot.Damage, Is.EqualTo(8));
        }

        [Test]
        public void ALeftOutShotIsNull()
        {
            var fields = Fields("{ }");

            Assert.That(ShotPatternJson.Read(fields, "shot"), Is.Null);
            Assert.That(ShotPatternJson.ReadPart(fields, "shot"), Is.Null);
            Assert.Throws<ArgumentNullException>(() => ShotPatternJson.Read(null, "shot"));
            Assert.Throws<ArgumentNullException>(() => ShotPatternJson.ReadFields(null));
        }

        [Test]
        public void AnErrorInsideAnotherDocumentNamesThePathToTheItem()
        {
            var fields = Fields("{ \"shot\": { \"kind\": \"arc\", \"gravity\": -1 } }");

            var error = Assert.Throws<ServerDataJsonException>(() => ShotPatternJson.Read(fields, "shot"));

            Assert.That(error.Item, Is.EqualTo("shot.gravity"));
        }

        [Test]
        public void ReadsTheFiringItemsAndEachStage()
        {
            var shot = ShotPatternJson.Parse(
                "{ \"kind\": \"homing\", \"turnRate\": 0, \"verticalTurnRate\": 240, \"burst\": 3, \"burstInterval\": 0.1, \"yaw\": -70, \"pitch\": 45, "
                + "\"linger\": 0.5, \"stun\": 0.3, \"knock\": -20, "
                + "\"then\": { \"kind\": \"homing\", \"speed\": 0.2, \"turnRate\": \"infinite\", \"lifetime\": 0.1, \"damage\": 23, "
                + "\"then\": { \"kind\": \"straight\", \"speed\": 48, \"lifetime\": 2, \"radius\": 0.5, \"downPower\": 30 } } }",
                _source);

            Assert.That(shot.VerticalTurnRate, Is.EqualTo(240f));
            Assert.That(shot.Burst, Is.EqualTo(3));
            Assert.That(shot.BurstInterval, Is.EqualTo(0.1f));
            Assert.That(shot.Yaw, Is.EqualTo(-70f));
            Assert.That(shot.Pitch, Is.EqualTo(45f));
            Assert.That(shot.Linger, Is.EqualTo(0.5f));
            Assert.That(shot.Stun, Is.EqualTo(0.3f));
            Assert.That(shot.Knock, Is.EqualTo(-20f));
            Assert.That(shot.Then.Kind, Is.EqualTo(ShotKind.Homing));
            Assert.That(shot.Then.TurnsInstantly, Is.True);
            Assert.That(shot.Then.VerticalTurnRate, Is.Null);
            Assert.That(shot.Then.Speed, Is.EqualTo(0.2f));
            Assert.That(shot.Then.Damage, Is.EqualTo(23));
            Assert.That(shot.Then.Then.Kind, Is.EqualTo(ShotKind.Straight));
            Assert.That(shot.Then.Then.Radius, Is.EqualTo(0.5f));
            Assert.That(shot.Then.Then.DownPower, Is.EqualTo(30f));
            Assert.That(shot.Then.Then.Then, Is.Null);
        }

        [Test]
        public void AStageRefusesTheItemsThatOnlyTheFirstShotUses()
        {
            Assert.That(Reject("{ \"kind\": \"straight\", \"then\": { \"kind\": \"straight\", \"count\": 3 } }").Item, Is.EqualTo("then.count"));
            Assert.That(Reject("{ \"kind\": \"straight\", \"then\": { \"kind\": \"straight\", \"burst\": 2 } }").Item, Is.EqualTo("then.burst"));
            Assert.That(Reject("{ \"kind\": \"straight\", \"then\": { \"speed\": 3 } }").Item, Is.EqualTo("then.kind"), "a stage writes its kind too");
            Assert.That(Reject("{ \"kind\": \"straight\", \"then\": { \"kind\": \"homing\" } }").Item, Is.EqualTo("then.turnRate"));
            Assert.That(Reject("{ \"kind\": \"arc\", \"gravity\": 9, \"then\": { \"kind\": \"straight\" } }").Item, Is.EqualTo("then"));
        }

        private static ServerDataJson.Fields Fields(string text)
        {
            var source = ServerDataJson.SourceOf(_source, _kind);
            return new ServerDataJson.Fields(source, _kind, ServerDataJson.ParseDocument(text, source, _kind), string.Empty, _shotOnly);
        }

        private static TuningJsonException Reject(string text)
        {
            return Assert.Throws<TuningJsonException>(() => ShotPatternJson.Parse(text, _source));
        }
    }
}
